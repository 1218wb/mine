using Basis.Data.Models;
using Engine.Database;
using Engine.Framework;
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
	public class SetSnippetQuery : Engine.Database.Driver.Query
	{
		public string i_Id;
		public DateTime i_Timestamp = new DateTime(0); // 옵션
		public bool i_TimestampAuto;
		public string i_Data = string.Empty; // 옵션

		public SetSnippetQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{

		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			string timestampS = i_TimestampAuto ? ServerClock.Time.ToSqlString() : i_Timestamp.ToSqlString();
				
			command.SetSql("INSERT INTO Snippets(Id, TimeVal, Data) VALUES (@id, @time, @data) ON DUPLICATE KEY UPDATE TimeVal=@time, Data=@data;")
				.AddStr("@id", i_Id)
				.AddStr("@time", timestampS)
				.AddStr("@data", i_Data);

			command.ExecuteNonQuery();
		}
	}
}
