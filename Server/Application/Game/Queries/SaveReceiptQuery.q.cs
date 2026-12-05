using Basis.Data.Models;
using Engine.Database;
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
	/// 영수증 저장
	/// </summary>
	public class SaveReceiptQuery : Engine.Database.Driver.Query
	{
		public int i_PurchaseId;
		public int i_PlayerId;
		public string i_Receipt;
		public string i_Sku;
		public PurchaseState o_State;

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			// 다른 플레이어의 구매ID로 상태를 조회하지 못하도록 PlayerId도 조건에 넣는다.
			command.SetSql("SELECT State FROM purchases WHERE Id=@purchaseId AND PlayerId=@playerId")
				.AddParam("@purchaseId", i_PurchaseId)
				.AddParam("@playerId", i_PlayerId);
			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					SetError((int)Protocol.ErrorCode.PurchaseIdNotFound);
					return;
				}
				PurchaseState oldState = (PurchaseState)reader.GetInt32(0);

				// 이미 존재. 클라요청 재시도인 경우 발생할 수 있다.
				if (oldState >= PurchaseState.HasReceipt)
				{
					o_State = oldState;
					return;
				}

				if (oldState != PurchaseState.Begin)
				{
					SetError((int)Protocol.ErrorCode.PurchaseStateWrong);
					return;
				}
			}
			
			// 영수증 저장
			command.SetSql($@"UPDATE purchases SET State={(int)PurchaseState.HasReceipt}, Receipt=@receipt, SkuDetails=@sku WHERE Id=@purchaseId AND PlayerId=@playerId AND State={(int)PurchaseState.Begin}")
				.AddStr("@receipt", i_Receipt)
				.AddStr("@sku", i_Sku)
				.AddParam("@purchaseId", i_PurchaseId)
				.AddParam("@playerId", i_PlayerId);
			int ret = command.ExecuteNonQuery();
			if (ret != 1)
			{
				SetError((int)Protocol.ErrorCode.DbInsertFail);
				return;
			}
			o_State = PurchaseState.HasReceipt;
		}
	}
}
