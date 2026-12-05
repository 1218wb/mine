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
	public class GetPersonalMailsCountQuery : Engine.Database.Driver.Query
	{
		public Int32 i_PlayerId;
		public DateTime i_TimeFrom;

		public int o_Count = 0;

		public GetPersonalMailsCountQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{

		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			// 기존: 존재하지 않는 'To' 컬럼(예약어)을 사용해 실행되면 SQL 오류였다. 수신자 컬럼은 Recipient. (GetPersonalMailsQuery와 같은 조건)
			// COUNT(*)는 BIGINT이므로 Convert로 읽는다.
			command.CommandText = $@"SELECT COUNT(*) FROM Mails
                                            WHERE Recipient={i_PlayerId} AND SendTime>='{i_TimeFrom.ToSqlString()}';";

			object countObj = command.ExecuteScalar();
			if (countObj == null || countObj == DBNull.Value)
			{
				SetError((int)Protocol.ErrorCode.DbQueryFail);
				return;
			}
			o_Count = Convert.ToInt32(countObj);
			command.CommandText = $@"UPDATE Players SET MailNoti={o_Count} WHERE Id={i_PlayerId}";
			command.ExecuteNonQuery();
		}
	}
}
