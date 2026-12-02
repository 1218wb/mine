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
	public class GetPersonalMailsQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerId;
		public DateTime i_TimeFrom;
		public int i_LangType;

		public List<Mail> o_Mails = new List<Mail>();

		
		public GetPersonalMailsQuery() // : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{

		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			//command.CommandText = $@"SELECT Id, SendTime, Sender, Recipient, Msg, RewardType, RewardCnt FROM Mails
              //                              WHERE Recipient={i_PlayerId} AND SendTime>='{i_TimeFrom.ToSqlString()}';";

			command.CommandText = $@"SELECT m.Id, m.SendTime, m.Sender, m.Recipient, m.Msg, m.RewardType, m.RewardCnt, l.Text_{Const.LangCode_UpperCase[i_LangType]} FROM Mails as m
                                            LEFT JOIN localtexts as l on m.Msg = l.TextKey WHERE m.Recipient={i_PlayerId} AND m.SendTime>='{i_TimeFrom.ToSqlString()}';";

			using (var reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					var mail = new Mail();
					mail.Id = reader.GetInt32(0);
					mail.SendTime = reader.GetDateTime(1);
					mail.Sender = reader.GetInt32(2);
					mail.Recipient = reader.GetInt32(3);
					mail.Msg = reader.GetString(4);
					mail.RewardType = reader.GetInt32(5);
					mail.RewardCnt = reader.GetInt64(6);
					if (!reader.IsDBNull(7))
						mail.Msg = reader.GetString(7);

					o_Mails.Add(mail);
				}
			}

			command.CommandText = $@"DELETE FROM Mails
                                            WHERE SendTime<'{i_TimeFrom.ToString("yyyy-MM-dd HH:mm:ss")}';";
			command.ExecuteNonQuery();
		}
	}
}
