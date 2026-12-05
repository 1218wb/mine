using Basis.CDB;
using Basis.Data;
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
	/// 구매종료 및 상품 지급
	/// </summary>
	public class EndPurchaseQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerId;
		public int i_PurchaseId;
		public ShopCDB i_ShopCDB;
		public string i_ReceiptProductId; // 영수증의 productId. purchases 행의 ProductId와 같아야 한다.
		public string i_PurchaseToken;    // 영수증의 purchaseToken. null이면(Dev 샘플 데이터) 재사용 검사 생략.

		public long o_MoneyDelta;

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			int lgTier = 1;
			int menuId = 0;
			string productId = null;
			// FOR UPDATE: 같은 구매에 대한 동시 요청을 직렬화한다.
			command.SetSql("SELECT State, ShopId, LgTier, ProductId FROM purchases WHERE Id=@purchaseId AND PlayerId=@playerId FOR UPDATE")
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
				menuId = reader.GetInt32(1);
				lgTier = reader.GetInt32(2);
				productId = reader.IsDBNull(3) ? string.Empty : reader.GetString(3).Trim();

				if (oldState == PurchaseState.RewardsCompleted)
				{
					SetError((int)Protocol.ErrorCode.PurchaseAlreadyRewarded);
					return;
				}
				if (oldState != PurchaseState.HasReceipt)
				{
					SetError((int)Protocol.ErrorCode.PurchaseStateWrong);
					return;
				}
			}

			// 싼 상품 영수증으로 비싼 상품(ShopId)을 완료하지 못하게 영수증 productId와 구매 시작 시 저장한 ProductId를 대조한다.
			if (string.IsNullOrEmpty(i_ReceiptProductId) || i_ReceiptProductId != productId)
			{
				SetError((int)Protocol.ErrorCode.PurchaseVerificationFailed, "ProductId mismatch");
				return;
			}

			// 같은 영수증(purchaseToken)으로 다른 구매를 완료하지 못하게 한다.
			// [임시] purchases에 token 컬럼·UNIQUE 인덱스가 없어 Receipt 문자열에서 찾는다(전체 스캔). 스키마 변경은 별도 승인 필요.
			if (i_PurchaseToken != null)
			{
				command.SetSql($"SELECT Id FROM purchases WHERE Id<>@purchaseId AND State IN ({(int)PurchaseState.HasReceipt},{(int)PurchaseState.RewardsCompleted}) AND Receipt IS NOT NULL AND LOCATE(@token, Receipt) > 0 LIMIT 1")
					.AddParam("@purchaseId", i_PurchaseId)
					.AddStr("@token", i_PurchaseToken);
				object dup = command.ExecuteScalar();
				if (dup != null && dup != DBNull.Value)
				{
					SetError((int)Protocol.ErrorCode.PurchaseAlreadyRewarded, "Receipt token already used");
					return;
				}
			}

			// 상품 지급 (리그 보너스 포함)
			ShopDef shopDef = i_ShopCDB.GetDef(menuId);

			if (lgTier > shopDef.BonusRewardsPercent.Length)
				lgTier = shopDef.BonusRewardsPercent.Length;
			if (lgTier < 1)
				lgTier = 1;

			long basicRewards = shopDef.RewardMoney;
			var ev = SnippetsContainer.Instance.ShopBonusEvent;
			if (ev != null && ev.IsInTime(DateTime.Now, 10) && ev.MenuIds.Contains(menuId))
			{
				basicRewards = (long)Math.Round((double)basicRewards * ev.Multiple);
			}
			// 기존: shopDef.RewardMoney로 계산해 상점 이벤트 배수(basicRewards)가 반영되지 않았다. (BuyProduct와 같은 계산으로 맞춤)
			long totalRewards = basicRewards * (100 + shopDef.BonusRewardsPercent[lgTier - 1]) / 100;
			o_MoneyDelta = totalRewards;

			// 상태 전이를 먼저 조건부로 처리하고 영향 행 수로 중복 지급을 막는다. (같은 트랜잭션이므로 이후 실패 시 함께 롤백)
			command.SetSql($"UPDATE purchases SET State={(int)PurchaseState.RewardsCompleted}, Rewards=@rewards, EndTime=CURRENT_TIMESTAMP WHERE Id=@purchaseId AND PlayerId=@playerId AND State={(int)PurchaseState.HasReceipt}")
				.AddStr("@rewards", totalRewards.ToString())
				.AddParam("@purchaseId", i_PurchaseId)
				.AddParam("@playerId", i_PlayerId);
			int ret = command.ExecuteNonQuery();
			if (ret != 1)
			{
				SetError((int)Protocol.ErrorCode.PurchaseAlreadyRewarded);
				return;
			}

			UpdateMoneyQuery updateMoney = new UpdateMoneyQuery() { i_PlayerUid = i_PlayerId, i_MoneyDelta = totalRewards, i_PurchasingId = 0 };
			updateMoney.Execute(); // 같은 스레드 command를 재사용하므로 아래에서 SetSql로 다시 지정한다.

			// Player테이블의 '구매중ID' 제거
			command = mySql.CreateCommand();
			command.CommandText = $@"UPDATE Players SET PurchasingId=0 WHERE id={i_PlayerId} AND PurchasingId!=0";
			ret = command.ExecuteNonQuery();
			if (ret != 1)
			{
				SetError((int)Protocol.ErrorCode.DbInsertFail);
				return;
			}
		}
	}
}
