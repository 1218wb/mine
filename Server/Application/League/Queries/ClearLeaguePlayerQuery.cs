using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace League.Queries
{
	class ClearLeaguePlayerQuery : Engine.Database.Driver.Query
	{
		public ClearLeaguePlayerQuery()
			:base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{
		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();
			command.CommandText = "DELETE FROM LeaguePlayers;";
			command.ExecuteNonQuery();
		}
	}
}
