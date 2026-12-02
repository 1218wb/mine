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
	public class BeginPurchaseQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerId;
		public int i_MarketType;
		public int i_ShopId;
		public string i_ProductId;
		//public int i_ReusePurchaseId;
		public int i_State = 0;
		public int i_LgTier;
		public bool i_ForceBegin;

		public int o_PurchaseId;

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			//// 동일 상품의 완료 안된 구매상태가 존재하면 안된다.
			//foreach(int purchasingId in i_PurchasingIds)
			//{
			//	command.CommandText = $@"SELECT * FROM purchases WHERE Id={purchasingId} AND ProductId='{i_ProductId}' AND State!={(int)PurchaseState.RewardsCompleted} AND State!={(int)PurchaseState.Cancelled}";

			//	var reader = command.ExecuteReader();
			//	if (reader.HasRows)
			//	{
			//		SetError((int)Protocol.ErrorCode.PurchaseNeedResolve);
			//		return;
			//	}
			//}

			
			// 새 구매상태 생성
			command.CommandText = $@"INSERT INTO purchases(PlayerId, MarketType, ShopId, ProductId, State, LgTier, BeginTime) VALUES ({i_PlayerId}, {i_MarketType}, {i_ShopId}, '{i_ProductId}', {i_State}, {i_LgTier}, CURRENT_TIMESTAMP)";
			int ret = command.ExecuteNonQuery();
			if (ret != 1)
			{
				SetError((int)Protocol.ErrorCode.DbInsertFail);
				return;
			}

			o_PurchaseId = (int)command.LastInsertedId;

			// Player 테이블에도 구매중인 ID 추가 (로그인시 구매중 여부 빠른 액세스)

			if(i_ForceBegin)
				command.CommandText = $@"UPDATE Players SET PurchasingId={o_PurchaseId} WHERE id={i_PlayerId}";
			else
				command.CommandText = $@"UPDATE Players SET PurchasingId={o_PurchaseId} WHERE id={i_PlayerId} AND PurchasingId=0";

			ret = command.ExecuteNonQuery();
			if (ret != 1)
			{
				SetError((int)Protocol.ErrorCode.DbInsertFail);
				return;
			}
		}
	}
}
