using Engine.Framework;
using Protocol.Actions;
using Application.Game.Queries;
using Basis.CDB;
using Protocol.Entities;
using RoomServer;
using Basis.Data.Models;
using Newtonsoft.Json;
using Engine.Framework.IAP;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, EndPurchase msg)
		{
			if (msg.ErrorTestCode == "Up to IAP")
				return;

			SaveReceiptQuery saveReceiptQuery = new SaveReceiptQuery();
			saveReceiptQuery.i_PurchaseId = msg.PurchaseId;
			saveReceiptQuery.i_PlayerId = this.Player.Id;
			saveReceiptQuery.i_Receipt = msg.Receipt;
			saveReceiptQuery.i_Sku = msg.Sku;

			saveReceiptQuery.ExecuteAsync(this, () =>
			{
				PurchaseState state = saveReceiptQuery.o_State;

				if (state == PurchaseState.None || state == PurchaseState.Cancelled)
				{
					msg.ErrorCode = Protocol.ErrorCode.PurchaseStateWrong;
					notifier.Response(msg);
					return;
				}

				if(state == PurchaseState.RewardsCompleted)
				{
					msg.ErrorCode = Protocol.ErrorCode.PurchaseAlreadyRewarded;
					notifier.Response(msg);
					return;
				}

				bool isSampleData = msg.IsSampleData && Engine.Framework.Api.ServiceType == ServiceTypes.Dev;

				if (msg.ErrorTestCode == "Up to SaveReceipt")
					return;

				// 구글 검증
				GoogleInAppPurchaseData receipt = JsonConvert.DeserializeObject<GoogleInAppPurchaseData>(msg.Receipt);

				PurchaseVerification.Request req = new PurchaseVerification.Request() { i_Receipt = receipt, i_AppId = msg.AppId, i_IsSampleData = isSampleData };
				req.DoRequest(() =>
				{
					if(req.ErrorNo != 0)
					{
						msg.ErrorCode = (Protocol.ErrorCode)req.ErrorNo;
						notifier.Response(msg);
						return;
					}

					if (msg.ErrorTestCode == "Up to Verification")
						return;

					giveRewardsAndEndPurchase(notifier, msg);
				});

			});
		}

		void giveRewardsAndEndPurchase(INotifier notifier, EndPurchase msg)
		{
			EndPurchaseQuery query = new EndPurchaseQuery();

			query.i_PlayerId = this.Player.Id;

			query.i_PurchaseId = msg.PurchaseId;
			query.i_ShopCDB = ShopCDB.Instance; //Query 쓰레드에서 CDB를 사용해야 하므로 인스턴스를 미리 꺼내둔다.
			
			query.ExecuteAsync(this, () =>
			{
				this.Player.Money += query.o_MoneyDelta;
				this.Player.PurchasingId = 0;

				if (msg.ErrorTestCode == "Up to GiveRewards")
					return;

				msg.WealthStatus = BuildWealthStatus();
				msg.Rewards.Add(new Reward() { Type = 0, Cnt = query.o_MoneyDelta });

				// 룸에 있다면, Player Money를 갱신시켜 준다.
				if (this.RoomUid != 0)
				{
					RoomRequest_UpdatePlayerMoney rr = new RoomRequest_UpdatePlayerMoney() { i_PlayerUid = Player.Id, i_RoomUid = RoomUid, i_UserToken = RoomUserToken, i_PlayerMoney = Player.Money };
					rr.DoRequest(this, () =>
					{
						notifier.Response(msg);
					});
				}
				else
				{
					notifier.Response(msg);
				}
			});
		}

	}
}