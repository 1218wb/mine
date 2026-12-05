using Basis.CDB;
using Basis.Data.Models;
using Engine.Database;
using Engine.Framework;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	public class LoginQuery : Engine.Database.Driver.Query
	{
		public string i_AccountKey;
		public Const.AccountTypes i_AccountType;
		public string i_AccountId;
		public Const.CreateAccountOps i_CreateAccountOp;
		public long i_FbUserId;
		public string i_DeviceId;
		public string i_SocialNickname;
		public int i_Country;
		public int i_Lang;

		public Player o_Player;
		public int o_Error = 0;
		public LoginSelectInfo o_LoginSelectInfo; // o_Error가 LoginSelect인 경우 채워짐.
		public int o_AccountModified; // 새로생성:1, 게스트->소셜 전환:2

		public override void Execute()
		{
			string deviceId = null;

			DateTime curTime = ServerClock.Time;
			string curTimeS = curTime.ToString("yyyy-MM-dd HH:mm:ss");

			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			if(!findPlayerByAccountKey(command, i_AccountKey, out o_Player, out deviceId))
				o_Error = (int)Protocol.ErrorCode.PlayerNotFound;

			if (o_Error == 0)
				updateWithLoginTime(command, o_Player.Id, curTimeS);

			if (o_Error == 0 && (i_AccountType == Const.AccountTypes.Facebook || i_AccountType == Const.AccountTypes.Google))
			{
				// 다른 Device에서 로그인 함. Device테이블에 등록.
				if(!string.IsNullOrEmpty(i_DeviceId) && deviceId != i_DeviceId)
				{
					updateWithDeviceId(command, o_Player.Id);

					if (!insertOrUpdateDeviceTable(command))
						return;
				}
			}

			if (o_Error == 0)
				return;

			// 계정 생성 프로세스 시작!
			o_Error = 0;
			bool doCreateAccount = true;

			if(i_AccountType == Const.AccountTypes.Guest)
			{
				// 현Device로 FB계정이 있는가. 있으면 이 Device에서는 게스트 로그인을 허용하지 않는다.
				command.SetSql("SELECT id, accountKey from devices where id=@deviceId")
					.AddStr("@deviceId", i_DeviceId);
				using (var reader = command.ExecuteReader())
				{
					if(reader.Read())
					{
						o_Error = (int)Protocol.ErrorCode.GuestLoginNotAllowed;
						return;
					}
				}
			}

			int playerIdToOverwrite = 0;

			if (i_AccountType == Const.AccountTypes.Facebook || i_AccountType == Const.AccountTypes.Google)
			{
				string oldGuestAccountKey = Const.AccountIdPrefixes[(int)Const.AccountTypes.Guest] + i_DeviceId;
				string newAccountKey = Const.AccountIdPrefixes[(int)i_AccountType] + i_AccountId;

				//현Device로 Guest계정이 있는가
				//있으면 기존계정에서 변환을 할지, 기존계정을 덮어쓰고 새로 생성할지 선택해야 한다.
				if (i_CreateAccountOp == Const.CreateAccountOps.None && !string.IsNullOrEmpty(i_DeviceId))
				{

					command.SetSql("SELECT nickName, money, lv FROM players WHERE accountKey=@oldKey")
						.AddStr("@oldKey", oldGuestAccountKey);
					using (var reader = command.ExecuteReader())
					{
						if (reader.Read())
						{
							o_Error = (int)Protocol.ErrorCode.FbloginSelect;
							o_LoginSelectInfo = new LoginSelectInfo() { Nickname = reader.GetString(0), Money = reader.GetInt64(1), Lv = reader.GetInt32(2) };
							return;
						}
					}
				}
				// 기존 게스트 계정을 전환한다.
				if (i_CreateAccountOp == Const.CreateAccountOps.Translation)
				{
					if (string.IsNullOrEmpty(i_DeviceId))
					{
						o_Error = (int)Protocol.ErrorCode.InvalidRequest;
						return;
					}

					if(!findPlayerByAccountKey(command, oldGuestAccountKey, out o_Player, out deviceId))
					{ 
						o_Error = (int)Protocol.ErrorCode.DbQueryFail;
						return;
					}

					var profile = JsonConvert.DeserializeObject<PlayerProfile>(o_Player.ProfileJ);
					profile.FbUserId = i_FbUserId;
					profile.PortraitNo = 0;

					o_Player.ProfileJ = JsonConvert.SerializeObject(profile);
					o_Player.AccountKey = newAccountKey;
					if (o_Player.Nickname.StartsWith("GUEST"))
						o_Player.Nickname = i_SocialNickname;

					command.SetSql("UPDATE players SET accountKey=@newKey, nickName=@nick, deviceId=@deviceId, loginTime=@time, profileJ=@profileJ WHERE accountKey=@oldKey")
						.AddStr("@newKey", newAccountKey)
						.AddStr("@nick", o_Player.Nickname)
						.AddStr("@deviceId", i_DeviceId)
						.AddStr("@time", curTimeS)
						.AddStr("@profileJ", o_Player.ProfileJ)
						.AddStr("@oldKey", oldGuestAccountKey);
					int ret = command.ExecuteNonQuery();
					if (ret != 1)
					{
						o_Error = (int)Protocol.ErrorCode.DbInsertFail;
						o_Player = null;
						return;
					}
					o_AccountModified = 2;
					doCreateAccount = false; // 변환했으니 이하 코드에서 계정을 생성할 필요없다.
				}
				// 기존 계정을 버리고 새 계정을 생성한다.
				if (i_CreateAccountOp == Const.CreateAccountOps.Overwrite)
				{
					command.SetSql("SELECT id FROM players WHERE accountKey=@oldKey")
						.AddStr("@oldKey", oldGuestAccountKey);
					using (var reader = command.ExecuteReader())
					{
						if (reader.Read())
						{
							playerIdToOverwrite = reader.GetInt32(0);
						}
					}
					o_AccountModified = 2;
				}
			}

			if(doCreateAccount)
			{
				if (o_AccountModified == 0)
					o_AccountModified = 1;

				command = mySql.CreateCommand();
				long money = 10000 * 1;
				int ruby = 100;

				// nickname
				string nickname = null;
				if (i_AccountType == Const.AccountTypes.Guest)
					nickname = "GUEST" + (new Random().Next() % 9000 + 1000);
				else if (i_AccountType == Const.AccountTypes.Facebook || i_AccountType == Const.AccountTypes.Google)
					nickname = i_SocialNickname;
				else
					nickname = i_AccountId;

				// profile
				var profile = new PlayerProfile();
				profile.Country = i_Country;
				profile.Lang = i_Lang;

				if (i_AccountType == Const.AccountTypes.Facebook)
				{
					profile.FbUserId = i_FbUserId;
					profile.PortraitNo = 0;
				}
				else
				{
					profile.FbUserId = 0;
					profile.PortraitNo = (new Random().Next() % MiscCDB.Instance.NumOfPortraits) + 1;
				}

				string profileJson = JsonConvert.SerializeObject(profile);

				var maxStats = new PlayerHandMaxStats() { MaxLeague = 1, MaxStage = 1 };
				string maxStatsJ = JsonConvert.SerializeObject(maxStats);
				if (playerIdToOverwrite == 0)
				{
					command.SetSql("INSERT INTO players(accountKey, nickName, deviceId, profileJ, money, ruby, lv, exp, loginTime, lgTier, lgScore, lgScoreTime, lgTier2, lgScore2, lgScoreTime2, lgReward, lgRewardDayNo, lgRank, freeGiftTime, handCntStatsJ, handMaxStatsJ, GMailStatusJ, FriendsNoti, MailNoti, FrGiftsRecv, FrGiftsRecvDay, PurchasingId) " +
																				"VALUES (@accountKey, @nick, @deviceId, @profileJ, @money, @ruby, 1, 0, @time, 1, 0, @time, 0, 0, @time, 0, 0, 0, @time, '{}', @maxStatsJ, '{}', 0,0, 0,0, 0)");
				}
				else
				{
					// 초기화
					command.SetSql("UPDATE players SET accountKey=@accountKey, nickName=@nick, deviceId=@deviceId, profileJ=@profileJ, money=@money, ruby=@ruby, lv=1, exp=0, loginTime=@time, lgTier=1, lgScore=0, lgScoreTime=@time, lgTier2=0, lgScore2=0, lgScoreTime2=@time, lgReward=0, lgRewardDayNo=0, lgRank=0, freeGiftTime=@time, handCntStatsJ='{}', handMaxStatsJ=@maxStatsJ, GMailStatusJ='{}' WHERE id=@overwriteId;")
						.AddParam("@overwriteId", playerIdToOverwrite);
					// 메일도 삭제?
					//command.CommandText += $@"DELETE FROM Mails WHERE To={playerIdToOverwrite};";
					// 친구도 삭제?
				}
				command.AddStr("@accountKey", i_AccountKey)
					.AddStr("@nick", nickname)
					.AddStr("@deviceId", i_DeviceId)
					.AddStr("@profileJ", profileJson)
					.AddParam("@money", money)
					.AddParam("@ruby", ruby)
					.AddStr("@time", curTimeS)
					.AddStr("@maxStatsJ", maxStatsJ);
				int ret = command.ExecuteNonQuery();
				if (ret > 0)
				{
					o_Error = (int)Protocol.ErrorCode.None;
					o_Player = new Player();
					o_Player.Id = (int)command.LastInsertedId;
					if (playerIdToOverwrite != 0)
						Debug.Assert(playerIdToOverwrite == o_Player.Id);
					o_Player.AccountKey = i_AccountKey;

					o_Player.Nickname = nickname;
					o_Player.ProfileJ = profileJson;
					o_Player.Lv = 1;
					o_Player.Exp = 0;
					o_Player.Money = money;
					o_Player.Ruby = ruby;

					o_Player.LgTier = 1;
					o_Player.LgScore = 0;
					o_Player.LgScoreTime = curTime;
					o_Player.LgTier2 = 0;
					o_Player.LgScore2 = 0;
					o_Player.LgScoreTime2 = curTime;
					o_Player.LgReward = 0;
					o_Player.GMailStatusJ = "{}";
					o_Player.HandCntStatsJ = "{}";
					o_Player.HandMaxStatsJ = maxStatsJ;
				}
				else
				{
					o_Error = (int)Protocol.ErrorCode.DbInsertFail;
					return;
				}
			}

		

			// FB계정 생성인 경우 Devices 테이블에 FB계정 매핑정보를 등록
			if (i_AccountType == Const.AccountTypes.Facebook || i_AccountType == Const.AccountTypes.Google)
				insertOrUpdateDeviceTable(command);

		}

		bool findPlayerByAccountKey(MySqlCommand command, string accountKey, out Player player, out string oldDeviceId)
		{
			player = null;
			oldDeviceId = string.Empty;

			command.SetSql(@"SELECT id, accountKey, nickName, deviceId, profileJ, money, ruby, lv, exp, lgTier, lgScore, lgScoreTime, lgTier2, lgScore2, lgScoreTime2, lgReward, lgRank, freeGiftTime, handCntStatsJ, handMaxStatsJ, GMailStatusJ, FriendsNoti, MailNoti, FrGiftsRecv, FrGiftsRecvDay, PurchasingId FROM players
                                            WHERE accountKey=@accountKey")
				.AddStr("@accountKey", accountKey);

			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
					return false;
				player = new Player();
				player.Id = reader.GetInt32(0);
				player.AccountKey = reader.GetString(1);
				player.Nickname = reader.GetString(2);
				oldDeviceId = reader.GetString(3);
				player.ProfileJ = reader.GetString(4);
				player.Money = reader.GetInt64(5);
				player.Ruby = reader.GetInt32(6);
				player.Lv = reader.GetInt32(7);
				player.Exp = reader.GetInt32(8);

				player.LgTier = reader.GetInt32(9);
				player.LgScore = reader.GetInt64(10);
				player.LgScoreTime = reader.GetDateTime(11);
				player.LgTier2 = reader.GetInt32(12);
				player.LgScore2 = reader.GetInt64(13);
				player.LgScoreTime2 = reader.GetDateTime(14);
				player.LgReward = reader.GetInt64(15);
				player.LgRank = reader.GetInt32(16);
				player.FreeGiftTime = reader.GetDateTime(17);
				player.HandCntStatsJ = reader.GetString(18);
				player.HandMaxStatsJ = reader.GetString(19);
				player.GMailStatusJ = reader.GetString(20);
				player.FriendsNoti = reader.GetInt32(21);
				player.MailNoti = reader.GetInt32(22);
				player.FrGiftsRecv = reader.GetInt32(23);
				player.FrGiftsRecvDay = reader.GetInt32(24);
				player.PurchasingId = reader.IsDBNull(25) ? 0 : reader.GetInt32(25);
			}
			return true;
		}

		void updateWithDeviceId(MySqlCommand command, int playerId)
		{
			command.SetSql("UPDATE players SET deviceId=@deviceId WHERE id=@playerId")
				.AddStr("@deviceId", i_DeviceId)
				.AddParam("@playerId", playerId);
			command.ExecuteNonQuery();
		}
		void updateWithLoginTime(MySqlCommand command, int playerId, string date)
		{
			command.SetSql("UPDATE players SET loginTime=@time WHERE id=@playerId")
				.AddStr("@time", date)
				.AddParam("@playerId", playerId);
			command.ExecuteNonQuery();

		}
		bool insertOrUpdateDeviceTable(MySqlCommand command)
		{
			command.SetSql("INSERT INTO devices(Id, AccountKey) values (@deviceId, @accountKey) ON DUPLICATE KEY UPDATE AccountKey=@accountKey")
				.AddStr("@deviceId", i_DeviceId)
				.AddStr("@accountKey", i_AccountKey);
			int ret = command.ExecuteNonQuery();
			if (ret == 0)
			{
				o_Error = (int)Protocol.ErrorCode.DbInsertFail;
				return false;
			}
			return true;
		}
	}
}
