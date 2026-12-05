using Basis.Data.Models;
using Engine.Database;
using Engine.Framework;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	public class UpdateProfileQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerUid;
		public string i_Nickname; // Nickname 아니면 ProfileJson 둘중 하나 지정됨.
		public string i_ProfileJson;
		
		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			if(i_Nickname != null)
				command.SetSql("UPDATE players SET Nickname=@value WHERE id=@playerId").AddStr("@value", i_Nickname);
			else
				command.SetSql("UPDATE players SET profileJ=@value WHERE id=@playerId").AddStr("@value", i_ProfileJson);
			command.AddParam("@playerId", i_PlayerUid);

			int ret = command.ExecuteNonQuery();
			if (ret == 1)
			{
				//o_error = 0; // success
			}
			else
			{
				throw new GameException((int)Protocol.ErrorCode.DbQueryFail, "No affected rows.");
			}
		}
	}
}
