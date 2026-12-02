using Basis.Data.Models;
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
	public class GetReservedMailsQuery : Engine.Database.Driver.Query
	{
		public DateTime i_curTime;
		
		public List<Mail> o_Mails = new List<Mail>();

		public GetReservedMailsQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{

		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT Id, SendTime, Recipient, Msg, RewardType, RewardCnt FROM ReservedMails
                                            WHERE SendTime<='{i_curTime.ToSqlString()}' AND State=1";

			using (var reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					Mail mail = new Mail();
					mail.Id = reader.GetInt32(0);
					mail.SendTime = reader.GetDateTime(1);
					mail.Recipient = reader.GetInt32(2);
					mail.Msg = reader.GetString(3);
					mail.RewardType = reader.GetInt32(4);
					mail.RewardCnt = reader.GetInt64(5);
					o_Mails.Add(mail);
				}
			}
		}
	}
}
