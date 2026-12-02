using Basis.CDB;
using Basis.Data.Models;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	/// <summary>
	/// 구매 취소. 'PurchaseState.Begin'상태만 취소할 수 있다.
	/// </summary>
	public class CancelPurchaseQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerId;
		public int i_PurchaseId;
		public int i_CancelReason;

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			// 취소상태로 변경. State=None인 레코드만 취소가능.
			// (추후 레코드를 삭제?)
			command.CommandText = $@"UPDATE purchases SET State={(int)PurchaseState.Cancelled}, Receipt='CancelReason={i_CancelReason}' WHERE Id={i_PurchaseId} AND PlayerId={i_PlayerId} AND State={(int)PurchaseState.Begin}";
			int ret = command.ExecuteNonQuery();
			if (ret != 1)
			{ 
				//SetError((int)Protocol.ErrorCode.PurchaseStateWrong);
				//return;
			}

			// Player테이블의 '구매중ID' 제거
			command.CommandText = $@"UPDATE Players SET PurchasingId=0 WHERE id={i_PlayerId} AND PurchasingId!=0";
			ret = command.ExecuteNonQuery();
			if (ret != 1)
			{
				//SetError((int)Protocol.ErrorCode.DbInsertFail);
				//return;
			}
		}
	}
}
