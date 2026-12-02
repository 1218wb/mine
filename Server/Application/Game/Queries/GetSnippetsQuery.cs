using Basis.Data.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	public class GetEventplansQuery : Engine.Database.Driver.Query
	{
		public List<Eventplan> o_Eventplans = new List<Eventplan>();

		public GetEventplansQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{

		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT EventType, Enabled, TimeFrom, TimeTo, ContentJ FROM Eventplans where Enabled=true";

			using (var reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					Eventplan entry = new Eventplan();
					entry.EventType = (EventTypes)reader.GetInt32(0);
					entry.TimeFrom = reader.GetDateTime(2);
					entry.TimeTo = reader.GetDateTime(3);
					entry.ContentJ = reader.GetString(4);
					o_Eventplans.Add(entry);
				}
			}
		}
	}
}
