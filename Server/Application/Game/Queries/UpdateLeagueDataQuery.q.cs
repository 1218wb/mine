namespace Application.Game.Queries
{
	using System;

	public class UpdateLeagueDataQuery : Engine.Database.Driver.Query
	{
		public int i_playerUid;
		public long i_Score;
		public DateTime i_scoreTime;
		public bool i_alwaysIntoScore2;
		//public long o_moneyResult;
		public int o_error = 1; // unknown error

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			if(i_alwaysIntoScore2)
				command.CommandText = $@"UPDATE players SET lgScore2 = @newScore, lgScoreTime2 = @newTime WHERE id = @playerUid";
			else
				command.CommandText = 	$@"UPDATE players SET lgScore = IF (lgTier2 = 0, @newScore, lgScore), lgScoreTime = IF (lgTier2 = 0, @newTime, lgScoreTime), lgScore2 = IF (lgTier2 <> 0, @newScore, lgScore2), lgScoreTime2 = IF (lgTier2 <> 0, @newTime, lgScoreTime2) WHERE id = @playerUid";

			command.Parameters.AddWithValue("@newScore", i_Score);
			
			command.Parameters.AddWithValue("@newTime", i_scoreTime);
			command.Parameters.AddWithValue("@playerUid", i_playerUid);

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
