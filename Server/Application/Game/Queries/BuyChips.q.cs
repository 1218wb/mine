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
	public class BuyChipsQuery : Engine.Database.Driver.Query
	{
		public int i_playerUid;
		public long i_moneyDelta;

		//public long o_moneyResult;
		public int o_error = 1; // unknown error

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"UPDATE players SET money = money {i_moneyDelta.ToString("+#;-#;+0")} WHERE id={i_playerUid}";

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
