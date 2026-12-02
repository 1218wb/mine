using Basis.Data.Models;
using Engine.Framework;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	public class GetFriendsStatusQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerId;
		public int i_OldFriendNoti;

		public FriendsStatus o_FriendsStatus = new FriendsStatus();
	
		public GetFriendsStatusQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{
		}
		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText =
				$@"SELECT PlayerIdA, PlayerIdB, ActorId, State, GiftsAB, GiftTimeAB, GiftsBA, GiftTimeBA, Nickname, LoginTime, ProfileJ FROM friends JOIN players ON friends.PlayerIdB=Players.Id WHERE PlayerIdA={i_PlayerId} union " +
				$@"SELECT PlayerIdA, PlayerIdB, ActorId, State, GiftsAB, GiftTimeAB, GiftsBA, GiftTimeBA, Nickname, LoginTime, ProfileJ FROM friends JOIN players ON friends.PlayerIdA=Players.Id WHERE PlayerIdB={i_PlayerId}";

			int notiCnt = 0;
			bool doRemove = false;
			DateTime yesterday = ServerClock.Time - System.TimeSpan.FromDays(1);

			using (var reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					FriendInfo friend = new FriendInfo();
					int i = 0;
					int idA = reader.GetInt32(i++);
					int idB = reader.GetInt32(i++);
					int actId = reader.GetInt32(i++);
					int state = reader.GetSByte(i++);
					int giftsAB = reader.GetSByte(i++);
					DateTime timeAB = reader.GetDateTime(i++);
					int giftsBA = reader.GetSByte(i++);
					DateTime timeBA = reader.GetDateTime(i++);
					string nickname = reader.GetString(i++);
					DateTime loginTime = reader.GetDateTime(i++);
					PlayerProfile profile = JsonConvert.DeserializeObject<PlayerProfile>(reader.GetString(i++));
					long portraitEx = profile.PortraitNo == 0 ? profile.FbUserId : profile.PortraitNo;

					bool isAB = idA == i_PlayerId;
					bool isMyAction = actId == i_PlayerId;
					friend.PlayerUid = isAB ? idB : idA;
					friend.Nickname = nickname;
					friend.LoginTime = loginTime.Ticks;
					friend.PortraitEx = portraitEx;
					friend.Gifts = isAB ? giftsBA : giftsAB;
					friend.GiftTime = isAB ? timeAB.Ticks : timeBA.Ticks;

					if (state == (int)Const.FriendStates.WillRemove)
					{
						// 삭제 대기 시간이 지나 지워야 한다.
						if (timeAB < yesterday)
							doRemove = true;
						continue;
					}

					if (state == (int)Const.FriendStates.Pending)
					{
						if (isMyAction)
							o_FriendsStatus.FriendsReqSent.Add(friend);
						else
							o_FriendsStatus.FriendsReqRecv.Add(friend);
					}
					else
					{
						// 받은 선물 갯수(받은 선물은 상대방 레코드에 있다)
						notiCnt += isAB ? giftsBA : giftsAB;

						o_FriendsStatus.Friends.Add(friend);
					}
				}
			}

			notiCnt += o_FriendsStatus.FriendsReqRecv.Count;
			o_FriendsStatus.NotiCnt = notiCnt;

			if (i_OldFriendNoti != notiCnt)
			{
				command.CommandText = $"UPDATE players SET FriendsNoti={notiCnt} WHERE id={i_PlayerId}";
				command.ExecuteNonQuery();
			}

			if(doRemove)
			{
				string yesterdayS = yesterday.ToString("yyyy-MM-dd HH:mm:ss");
				command.CommandText = $"DELETE FROM friends WHERE playerIdA={i_PlayerId} AND state=3 AND giftTimeAB < '{yesterdayS}'; ";
				command.CommandText += $"DELETE FROM friends WHERE playerIdB={i_PlayerId} AND state=3 AND giftTimeAB < '{yesterdayS}';";
				command.ExecuteNonQuery();
			}
		}
	}
}
