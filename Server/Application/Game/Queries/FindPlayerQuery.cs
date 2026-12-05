using Basis.Data.Models;
using Engine.Database;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	public class FindPlayerQuery : Engine.Database.Driver.Query
	{
		public string i_AccountKey;
		
		public Player o_player = new Player();
		public int o_error = 1; // unknown error

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.SetSql(@"SELECT id, accountKey, nickName, money, ruby, lv, exp, lgTier, lgScore, lgScoreTime, lgTier2, lgScore2, lgScoreTime2, lgReward FROM players
                                            WHERE accountKey=@accountKey")
				.AddStr("@accountKey", i_AccountKey);

			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					o_error = (int)Protocol.ErrorCode.PlayerNotFound;
					return;
				}
				o_error = 0; // success
				o_player.Id = reader.GetInt32(0);
				o_player.AccountKey = reader.GetString(1);
				o_player.Nickname = reader.GetString(2);
				o_player.Money = reader.GetInt64(3);
				o_player.Ruby = reader.GetInt32(4);
				o_player.Lv = reader.GetInt32(5);
				o_player.Exp = reader.GetInt32(6);

				o_player.LgTier = reader.GetInt32(7);
				o_player.LgScore = reader.GetInt64(8);
				o_player.LgScoreTime = reader.GetDateTime(9);
				o_player.LgTier2 = reader.GetInt32(10);
				o_player.LgScore2 = reader.GetInt64(11);
				o_player.LgScoreTime2 = reader.GetDateTime(12);
				o_player.LgReward = reader.GetInt64(13);
			}
			o_error = 0;
		}
	}
}
