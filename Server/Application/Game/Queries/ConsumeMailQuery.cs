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
	// 메일 삭제 및 보상 획득
	public class ConsumeMailQuery : Engine.Database.Driver.Query
	{
		public Int32 i_MailId;
		public DateTime i_TimeFrom;

		public Protocol.Entities.Reward o_Reward = new Protocol.Entities.Reward();
		public Protocol.ErrorCode o_ErrorCode;

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT SendTime, RewardType, RewardCnt FROM Mails
                                            WHERE Id={i_MailId}";

			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					o_ErrorCode = Protocol.ErrorCode.InvalidId;
					return;
				}
				DateTime timestamp = reader.GetDateTime(0);
				o_Reward.Type = reader.GetInt32(1);
				o_Reward.Cnt = reader.GetInt64(2);
				
				if(timestamp < i_TimeFrom)
				{
					o_ErrorCode = Protocol.ErrorCode.TimeExpired;
					return;
				}
			}

			command.CommandText = $@"DELETE FROM Mails
                                            WHERE Id={i_MailId};";
			command.ExecuteNonQuery();
		}
	}
}
