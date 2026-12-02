using Basis.Data.Models;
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
	public class GetPlayerMiscQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerUid;

		public int o_FriendsNoti;
		

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT FriendsNoti FROM players WHERE id={i_PlayerUid}";

			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					throw new GameException((int)Protocol.ErrorCode.DbQueryFail, "Player not found:" + i_PlayerUid);
					//o_error = (int)Protocol.ErrorCode.PlayerNotFound;
					//return;
				}
				//o_error = 0; // success
				o_FriendsNoti = reader.GetInt32(0);
			}
			//o_error = 0;
		}
	}
}
