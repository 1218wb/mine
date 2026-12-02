using Basis.Data.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace League.Entities
{
	public partial class LeagueContainer
	{
		public class PlayerProfileTemp
		{
			public int PortraitNo;
			public long FbUserId;
		}

		bool _isRestoring = false;

		public void RestoreLeaguePlayers()
		{
			Console.WriteLine("Start Restore LeaguePlayers...");
			_isRestoring = true;

			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();
			command.CommandText = "SELECT State, DayNo FROM LeagueState;";// WHERE Id = 1;";
			command.ExecuteNonQuery();
			int state = 0;
			int dayNo = 0;
			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
					throw new Exception("Cannot read a League State from DB.");
				state = reader.GetInt32(0);
				dayNo = reader.GetInt32(1);
			}
			if (state == 0 || state == 1) // normal or PayReward
			{
				int counter = 0;
				int skipCnt = 0;
				command.CommandText = "SELECT Id,nickName,profileJ, lgTier, lgScore, lgScoreTime,lgTier2, lgScore2, lgScoreTime2, ZoneIdx  FROM Players JOIN leaguePlayers ON Players.Id = LeaguePlayers.PlayerUid;";
				command.ExecuteNonQuery();
				using (var reader = command.ExecuteReader())
				{
					while (reader.Read())
					{
						if (reader.IsDBNull(0))
						{
							skipCnt++;
							continue;
						}
						ZPlayer player = new ZPlayer();
						player.PlayerUid = reader.GetInt32(0);
						player.Nickname = reader.GetString(1);
						if(!reader.IsDBNull(2))
						{
							PlayerProfileTemp pp = JsonConvert.DeserializeObject<PlayerProfileTemp>(reader.GetString(2));
							player.PortraitNo = pp.PortraitNo;
							player.FbUserId = pp.FbUserId;
						}
						int tierNo = reader.GetInt32(3);
						long score = reader.GetInt64(4);
						long scoreTime = reader.GetDateTime(5).Ticks;
						int tierNo2 = reader.GetInt32(6);
						long score2 = reader.GetInt64(7);
						long scoreTime2 = reader.GetDateTime(8).Ticks;
						player.TierNo = (tierNo2 == 0) ? tierNo : tierNo2;
						player.Score = (tierNo2 == 0) ? score : score2;
						player.ScoreTime = (tierNo2 == 0) ? scoreTime : scoreTime2;
						player.ZoneIdx = reader.GetInt32(9);
						LeagueContainer.Instance.RestorePlayer(player);
						counter++;
					}
				}

				Console.WriteLine($" {counter} LeaguePlayers have been restored.");
				if(skipCnt > 0)
					Console.WriteLine($" ({skipCnt} LeaguePlayers have been skipped).");
			}

			if (state == 1) // pay reward
			{
				StartFrom_PayRewardState(dayNo);
			}
			if (state == 2) // Prepare zone
			{
				// 서버다운 전에 로그온 유저들을 모아 zone을 구성하는 중이였으니 지금은 아무것도 필요없다.
			}
			
			Console.WriteLine("End Restore LeaguePlayers.");

			_isRestoring = false;
		}
	}
}
