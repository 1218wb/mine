using Engine.Database;

namespace Application.Game.Queries
{
	public class SaveLeagueRewardQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerUid;
		public long i_Reward;
		public int i_Rank;
		public int i_RewardDayNo;
		public int i_NextTier;
		public string i_MaxStatsJ = null;

		//public long o_moneyResult;
		public int o_error = 1; // unknown error

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			string maxStatsQ = string.Empty;
			if (i_MaxStatsJ != null)
				maxStatsQ = ", handMaxStatsJ=@maxStatsJ";

			command.SetSql($@"UPDATE players SET lgReward = lgReward + {i_Reward}, lgRank={i_Rank}, lgTier2 = {i_NextTier}, lgRewardDayNo = {i_RewardDayNo} {maxStatsQ} WHERE id = {i_PlayerUid} AND lgRewardDayNo <> {i_RewardDayNo}");
			if (i_MaxStatsJ != null)
				command.AddStr("@maxStatsJ", i_MaxStatsJ);

			int ret = command.ExecuteNonQuery();
			if (ret == 1)
			{
				o_error = 0; // success
			}
			else
			{
				o_error = (int)Protocol.ErrorCode.DbInsertFail;
			}
		}
	}
}
