using Basis.Data.Models;
using Engine.Framework.Utils;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	/// <summary>
	/// (서버실행 또는 리그 정산 직후) 리그 데이터를 정상화시킨다.
	/// lgScore2를 lgScore로, lgScoreTime2를 lgScoreTime으로, lgTier2를 lgTier로 값을 이동한다.
	/// (리그서버가 Normal 상태인데 lgScoreTime이 리그 dayNo가 아니라면 정상화 필요)
	/// </summary>
	public class ResolveLeagueDataQuery : Engine.Database.Driver.Query
	{
		public int i_playerUid;
		public int i_leagueDayNo;
		//public long i_addScore; // 추가할 점수가 있나

		public long o_moneyResult;
		public int o_lgOldTier;
		public long o_lgScore;
		public DateTime o_lgScoreTime;
		public int o_lgNewTier;
		public long o_lgReward;
		public int o_lgRank;
		public int o_error = 1; // unknown error

		public override void Execute()
		{
			long lgScore2 = 0;
			DateTime lgScoreTimeNew;

			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;

			{
				var command = mySql.CreateCommand();

				command.CommandText = $@"SELECT money, lgTier, lgTier2, lgScore, lgScore2, lgScoreTime, lgScoreTime2, lgReward, lgRank FROM players WHERE id={i_playerUid}";

				using (var reader = command.ExecuteReader())
				{
					if (!reader.Read())
					{
						o_error = (int)Protocol.ErrorCode.DbQueryFail;
						return;
					}
					o_moneyResult = reader.GetInt64(0);
					o_lgOldTier = reader.GetInt32(1);
					o_lgNewTier = reader.GetInt32(2);
					o_lgScore = reader.GetInt32(3);
					lgScore2 = reader.GetInt32(4);
					o_lgScoreTime = reader.GetDateTime(5);
					lgScoreTimeNew = reader.GetDateTime(6);
					o_lgReward = reader.GetInt64(7);
					o_lgRank = reader.GetInt32(8);
				}
			}
			int oldDayNo = League.Api.GetLeagueDayNo(o_lgScoreTime);

			// 이미 정상화 됨
			if(o_lgNewTier == 0)
			{
				o_lgNewTier = o_lgOldTier;
				o_error = (int)Protocol.ErrorCode.AlreadyProcess;
				return;
			}

			o_lgScore = lgScore2;
			o_lgScoreTime = lgScoreTimeNew;
			oldDayNo = League.Api.GetLeagueDayNo(o_lgScoreTime);

			if (oldDayNo != i_leagueDayNo)
				o_lgScoreTime = League.Api.LeagueDayNoToDate(i_leagueDayNo);

			// Upate League Data
			{
				var command = mySql.CreateCommand();

				command.CommandText = $@"UPDATE players SET money = money + lgReward, lgScore = lgScore2, lgScoreTime = lgScoreTime2, lgTier = lgTier2, lgScore2 = 0, lgTier2 = 0, lgReward = 0 WHERE id = {i_playerUid}";
				
				int ret = command.ExecuteNonQuery();
				if (ret != 1)
				{
					o_error = (int)Protocol.ErrorCode.DbInsertFail;
					return;
				}
			}
			o_moneyResult += o_lgReward;


			o_error = 0; // success

		}
	}
}
