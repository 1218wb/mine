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
		public Int32 i_PlayerId; // 메일 수신자. 다른 플레이어의 메일을 받지 못하게 조건에 사용.
		public DateTime i_TimeFrom;

		public Protocol.Entities.Reward o_Reward = new Protocol.Entities.Reward();
		public Protocol.ErrorCode o_ErrorCode;

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			// 기존: Id만으로 조회·삭제해 남의 메일 보상도 받을 수 있었고, 동시 요청 시 두 번 지급될 수 있었다.
			command.CommandText = $@"SELECT SendTime, RewardType, RewardCnt FROM Mails
                                            WHERE Id={i_MailId} AND Recipient={i_PlayerId} FOR UPDATE";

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
                                            WHERE Id={i_MailId} AND Recipient={i_PlayerId};";
			if (command.ExecuteNonQuery() != 1)
			{
				// 다른 요청이 먼저 삭제(수령)함
				o_ErrorCode = Protocol.ErrorCode.InvalidId;
				return;
			}
		}
	}
}
