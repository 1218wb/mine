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
	public class GetGlobalMailsQuery : Engine.Database.Driver.Query
	{
		public DateTime i_TimeFrom;
		
		public List<MailWithLocalTexts> o_Mails = new List<MailWithLocalTexts>();

		public GetGlobalMailsQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{

		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT m.Id, m.SendTime, m.Recipient, m.Msg, m.RewardType, m.RewardCnt, l.Text_EN, l.Text_KO, l.Text_AR FROM GlobalMails as m
                                            LEFT JOIN localtexts as l on m.Msg = l.TextKey WHERE m.SendTime>='{i_TimeFrom.ToString("yyyy-MM-dd HH:mm:ss")}' ORDER BY m.Id ;";
			
			using (var reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					MailWithLocalTexts mail = new MailWithLocalTexts();
					mail.Id = reader.GetInt32(0);
					mail.SendTime = reader.GetDateTime(1);
					mail.Recipient = reader.GetInt32(2);
					mail.Msg = reader.GetString(3);
					mail.RewardType = reader.GetInt32(4);
					mail.RewardCnt = reader.GetInt64(5);
					mail.Msg_EN = reader.IsDBNull(6) ? null : reader.GetString(6);
					mail.Msg_KO = reader.IsDBNull(7) ? null : reader.GetString(7);
					mail.Msg_AR = reader.IsDBNull(8) ? null : reader.GetString(8);
					o_Mails.Add(mail);
				}
			}

			command.CommandText = $@"DELETE FROM GlobalMails
                                            WHERE SendTime<'{i_TimeFrom.ToString("yyyy-MM-dd HH:mm:ss")}';";
			command.ExecuteNonQuery();
		}
	}
}
