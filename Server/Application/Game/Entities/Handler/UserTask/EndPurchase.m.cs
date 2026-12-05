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
			bool isLive = Engine.Framework.Api.ServiceType == ServiceTypes.Live;

			// 예외상황 테스트 코드(ErrorTestCode)는 Live에서 무시한다.
			string errorTestCode = isLive ? string.Empty : (msg.ErrorTestCode ?? string.Empty);

			if (errorTestCode == "Up to IAP")
				return;

			// 영수증은 저장 전에 형식부터 확인한다. (기존: 역직렬화 예외가 OnException까지 올라감)
			GoogleInAppPurchaseData receipt = null;
			try
			{
				if (!string.IsNullOrEmpty(msg.Receipt))
					receipt = JsonConvert.DeserializeObject<GoogleInAppPurchaseData>(msg.Receipt);
			}
			catch (System.Exception)
			{
				receipt = null;
			}
			bool isSampleDataReq = msg.IsSampleData && Engine.Framework.Api.ServiceType == ServiceTypes.Dev;
			if (receipt == null || string.IsNullOrEmpty(receipt.productId) || (!isSampleDataReq && string.IsNullOrEmpty(receipt.purchaseToken)))
			{
				msg.ErrorCode = Protocol.ErrorCode.PurchaseVerificationFailed;
				notifier.Response(msg);
				return;
			}

			// 구매 테스트용 앱(iuworld)의 영수증은 Live에서 받지 않는다.
			if (isLive && (msg.AppId ?? string.Empty).Contains("iuworld"))
			{
				msg.ErrorCode = Protocol.ErrorCode.PurchaseVerificationFailed;
				notifier.Response(msg);
				return;
			}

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

				// 샘플 데이터(에디터 테스트)는 Dev에서만.
				bool isSampleData = isSampleDataReq;

				if (errorTestCode == "Up to SaveReceipt")
					return;

				// 구글 검증 (구매 상태·payload의 purchaseId까지 확인)
				PurchaseVerification.Request req = new PurchaseVerification.Request() { i_Receipt = receipt, i_AppId = msg.AppId, i_IsSampleData = isSampleData, i_ExpectedPurchaseId = msg.PurchaseId };
				req.DoRequest(() =>
				{
					if(req.ErrorNo != 0)
					{
						msg.ErrorCode = (Protocol.ErrorCode)req.ErrorNo;
						notifier.Response(msg);
						return;
					}

					if (errorTestCode == "Up to Verification")
						return;

					giveRewardsAndEndPurchase(notifier, msg, receipt, isSampleData, errorTestCode);
				});

			});
		}

		void giveRewardsAndEndPurchase(INotifier notifier, EndPurchase msg, GoogleInAppPurchaseData receipt, bool isSampleData, string errorTestCode)
		{
			EndPurchaseQuery query = new EndPurchaseQuery();

			query.i_PlayerId = this.Player.Id;

			query.i_PurchaseId = msg.PurchaseId;
			query.i_ShopCDB = ShopCDB.Instance; //Query 쓰레드에서 CDB를 사용해야 하므로 인스턴스를 미리 꺼내둔다.
			// 영수증 productId ↔ purchases 행 ProductId 대조, 같은 purchaseToken 재사용 방지에 사용
			query.i_ReceiptProductId = receipt.productId;
			query.i_PurchaseToken = isSampleData ? null : receipt.purchaseToken;

			query.ExecuteAsync(this, () =>
			{
				this.Player.Money += query.o_MoneyDelta;
				this.Player.PurchasingId = 0;

				if (errorTestCode == "Up to GiveRewards")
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