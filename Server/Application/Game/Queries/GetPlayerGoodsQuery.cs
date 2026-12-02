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
	public class GetPlayerGoodsQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerUid;

		public long o_Money;
		public int o_Ruby;
		public int o_Lv;
		public int o_Exp;
		//public int o_error = 1; // unknown error

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT money, ruby, lv, exp FROM players WHERE id={i_PlayerUid}";

			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					throw new GameException((int)Protocol.ErrorCode.DbQueryFail, "Player not found:" + i_PlayerUid);
					//o_error = (int)Protocol.ErrorCode.PlayerNotFound;
					//return;
				}
				//o_error = 0; // success
				o_Money = reader.GetInt64(0);
				o_Ruby = reader.GetInt32(1);
				o_Lv = reader.GetInt32(2);
				o_Exp = reader.GetInt32(3);
			}
			//o_error = 0;
		}
	}
}
