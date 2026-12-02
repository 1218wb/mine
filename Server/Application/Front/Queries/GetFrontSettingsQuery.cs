using Basis.Data.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Front.Queries
{
	public class GetFrontSettingsQuery : Engine.Database.Driver.Query
	{
		public List<Snippet> o_Snippets = new List<Snippet>();

		public GetFrontSettingsQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{
		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT Id, TimeVal, Data FROM Snippets";

			using (var reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					Snippet entry = new Snippet();
					entry.Id = reader.GetString(0);
					entry.TimeVal = reader.IsDBNull(1) ? new DateTime(0) : reader.GetDateTime(1);
					entry.Data = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
					o_Snippets.Add(entry);
				}
			}
		}
	}
}
