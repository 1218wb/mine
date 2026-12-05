using Engine.Framework;
using Protocol.Actions;
using Application.Game.Queries;
using Basis.CDB;
using System.Collections.Generic;
using Newtonsoft.Json;
using Engine.Framework.IAP;
using Basis.Data.Models;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, BeginPurchase msg)
		{
			if (msg.LgTier > 0 && msg.LgTier != Player.LgTier)
			{
				msg.ErrorCode = Protocol.ErrorCode.LeagueTierNotMatch;
				notifier.Response(msg);
				return;
			}

			ShopDef shopDef = ShopCDB.Instance.FindDef(msg.ShopId);
			if (shopDef == null)
			{
				msg.ErrorCode = Protocol.ErrorCode.InvalidId;
				notifier.Response(msg);
				return;
			}

			// 서버 상점 데이터의 ProductId와 클라가 결제하려는 ProductId가 같아야 한다.
			// 주의: Basis/CDB/ShopCDB.cs가 ProductId를 "coin_2000"으로 강제하고 있어(구매 테스트용),
			//       그 강제가 남아 있는 동안은 coin_2000 이외 상품의 구매 시작이 거부된다.
			if (shopDef.ProductId != msg.ProductId)
			{
				// 서버와 클라의 ProductId가 다르다??
				msg.ErrorCode = Protocol.ErrorCode.Fail;
				notifier.Response(msg);
				return;
			}

			// forceBegin(진행 중 구매 무시)은 Dev에서만. Live에서는 절대 허용하지 않는다.
			bool forceBegin = msg.ForceBegin && Engine.Framework.Api.ServiceType == ServiceTypes.Dev;

			if (this.Player.PurchasingId != 0 /*&& this.Player.PurchasingState != (int)PurchaseState.None*/ && !forceBegin)
			{
				msg.ErrorCode = Protocol.ErrorCode.OtherPurchaseIsProgressing;
				notifier.Response(msg);
				return;
			}

			BeginPurchaseQuery query = new BeginPurchaseQuery();
			query.i_PlayerId = this.Player.Id;
			query.i_MarketType = msg.MarketType;
			query.i_ShopId = msg.ShopId;
			query.i_ProductId = shopDef.ProductId;
			//query.i_ReusePurchaseId = this.Player.PurchasingId;
			query.i_State = (int)PurchaseState.Begin;
			// 리그 보너스 계산용 티어는 클라 값이 아니라 서버 값을 저장한다.
			// (기존: msg.LgTier가 0이면 위 검사를 통과하고 그대로 저장되어 EndPurchase에서 1로 보정됨)
			query.i_LgTier = Player.LgTier;
			query.i_ForceBegin = forceBegin;

			query.ExecuteAsync(this, () =>
			{
				this.Player.PurchasingId = query.o_PurchaseId;
				msg.PurchaseId = query.o_PurchaseId;
				msg.DeveloperPayloadJ = JsonConvert.SerializeObject(new GoogleDeveloperPayload() { purchaseId = msg.PurchaseId });

				notifier.Response(msg);
			});
		}

	}
}