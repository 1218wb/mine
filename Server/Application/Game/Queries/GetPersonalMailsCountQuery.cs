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

			command.CommandText = $@"SELECT COUNT(*) FROM Mails
                                            WHERE To={i_PlayerId} AND SendTime>='{i_TimeFrom.ToSqlString()}';";

			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					SetError((int)Protocol.ErrorCode.DbQueryFail);
					return;
				}
				o_Count = reader.GetInt32(0);
			}
			command.CommandText = $@"UPDATE Players SET MailNoti={o_Count} WHERE Id={i_PlayerId}";
			command.ExecuteNonQuery();
		}
	}
}
