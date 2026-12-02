using Basis.Data.Models;
using Engine.Framework;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	public class UpdateMoneyQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerUid;
		public long i_MoneyDelta;
		public int i_Lv = -1;
		public int i_exp = -1;
		public string i_CntStatsJ = null;
		public string i_MaxStatsJ = null;
		public string i_GMailStatusJ = null;
		public int i_PersonalMailCntDelta = 0;
		public DateTime i_FreeGiftTime = new DateTime(0);
		public int i_PurchasingId = -1;

		//public long o_moneyResult;
		//public int o_error = 1; // unknown error

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			StringBuilder sb = new StringBuilder("UPDATE players SET ", 512);

			bool doExec = false;
			if (i_MoneyDelta != 0)
			{
				sb.Append($@" money = GREATEST(0, money {i_MoneyDelta.ToString(" +#;-#;+0")}),");
				doExec = true;
			}
			if (i_Lv != -1 || i_exp != -1)
			{
				sb.Append($@" lv={ i_Lv}, exp={ i_exp},");
				doExec = true;
			}

			if (i_CntStatsJ != null)
			{
				sb.Append(" HandCntStatsJ='"); sb.Append(i_CntStatsJ); sb.Append("',");
				doExec = true;
			}
			if (i_MaxStatsJ != null)
			{
				sb.Append(" HandMaxStatsJ='"); sb.Append(i_MaxStatsJ); sb.Append("',");
				doExec = true;
			}
			if(i_GMailStatusJ != null)
			{
				sb.Append(" GMailStatusJ='"); sb.Append(i_GMailStatusJ); sb.Append("',");
				doExec = true;
			}
			if(i_PersonalMailCntDelta != 0)
			{
				sb.Append($@" MailNoti=GREATEST(0, MailNoti{i_PersonalMailCntDelta.ToString(" +#;-#;+0")}),");
				doExec = true;
			}
			if (i_FreeGiftTime.Ticks != 0)
			{
				sb.Append(" FreeGiftTime='"); sb.Append(i_FreeGiftTime.ToString("yyyy-MM-dd HH:mm:ss")); sb.Append("',");
				doExec = true;
			}
			if (!doExec)
				return;

			sb.Remove(sb.Length - 1, 1); // 맨 마지막의 ','제거.

			sb.Append(" WHERE id=");	sb.Append(i_PlayerUid.ToString());

			command.CommandText = sb.ToString();
#if DEBUG
			Debug.WriteLine("SQL: " + command.CommandText);
#endif
			int ret = command.ExecuteNonQuery();
			if (ret == 1)
			{
				//o_error = 0; // success
			}
			else
			{
				throw new GameException((int)Protocol.ErrorCode.DbQueryFail, "No affected rows.");
				//SetError((int)Protocol.ErrorCode.DbQueryFail, "No affected rows.");
				//o_error = (int)Protocol.ErrorCode.DbInsertFail;
			}
		}
	}
}
