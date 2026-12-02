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

			ShopDef shopDef = ShopCDB.Instance.GetDef(msg.ShopId);

			// 나중에
			//if(shopDef.ProductId != msg.ProductId)
			//{
			//	// 서버와 클라의 ProductId가 다르다??
			//	msg.ErrorCode = Protocol.ErrorCode.Fail;
			//	notifier.Response(msg);
			//	return;
			//}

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
			query.i_LgTier = msg.LgTier;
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