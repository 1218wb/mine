using UnityEngine;
using UnityEngine.Purchasing.Security;
using UnityEngine.Analytics;
using UnityEngine.UI;
using UnityEngine.Purchasing;
using Game.Entity;
using Newtonsoft.Json;
using Basis.CDB;
using Protocol.Entities;
using Protocol;
using System.Collections.Generic;

public class PurchaseManager : MonoBehaviour, IStoreListener
{
	public static PurchaseManager Instance;

	static IStoreController storeController = null;

	/// <summary>
	/// 서버에 저장되어 있던 '결제진행중인 purchaseId'.
	/// 이 값이 있다면, 최소한 결제프로세스를 시작했으며, 취소했었는지 결제했었는지 파악해야 한다.
	/// IAP PurchaseData의 developerPayload와 일치해야 하는 값이다.
	/// </summary>
	public int PurchasingId { get; set; }

	public enum States
	{
		None,
		Initializing,
		InitializationFailed,

		/// <summary>
		/// PurchasingId값이 존재하며 Protocol.EndPurchase()를 날려 오해를 풀어야 하는 상황.
		/// 결제취소였거나, 결제후 상품을 안받았은 상태.
		/// </summary>
		Resolving,

		/// <summary>
		/// 초기화 및 서버와의 불일치가 모두 해소되어 깨끗한 상태.
		/// </summary>
		Ready,

		// 구매 프로세스 중(BeginPurchase - Inapp결제 - EndPurchase - Consume)
		Purchasing,

		// 구매중 오류(복구불가능한). 앱 재실행 전엔 재결제를 막는다.
		PurchaseError,
	}

	public string[] ErrorTestValueList = {
		"None",
		"Up to BeginPurchase",
		"Up to IAP",
		"Up to SaveReceipt",
		"Up to Verification",
		"Up to GiveRewards",
	};

	public string ErrorTestValue = "None";

	public States State { get; set; }

	public bool IsReady()
	{
		return State == States.Ready;
	}

	public string GetLocalizedPriceString(string productId)
	{
		if (State == States.Initializing)
		{
			return "Wait..";
		}
		if (State == States.InitializationFailed)
		{
			return "Error";
		}
		foreach (Product item in storeController.products.all)
		{
			if (productId == item.definition.id)
				return item.metadata.localizedPriceString;
		}
		return "N/A";
	}

	void Awake()
	{
		Instance = this;
	}

	public void OnLogin(Protocol.Actions.Login msg)
	{
		PurchasingId = msg.PurchasingId;

		if (State == States.None)
		{
			InitStore();
		}
	}

	void InitStore()
	{
		State = States.Initializing;

		string[] googleProductIds = MiscCDB.Instance.GoogleProducts;

		if (Application.identifier.Contains("iuworld"))
			googleProductIds = new string[]{ "coin_2000" };

		ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
		foreach (string productId in googleProductIds)
		{
				builder.AddProduct(productId, ProductType.Consumable, new IDs { { productId, GooglePlay.Name } });
		}

		// 서버에서 구매 트랜젝션이 있는 경우에만 Waiting을 띄우자 (Resolve까지 해야 하므로).
		// (초기화가 느린 경우, 로비에 진입해도 뺑뺑이 돌면 곤란하니 백그라운드로 진행되는 느낌으로 하자)
		if(PurchasingId > 0)
			NetUtil.ShowIAPWaitingUI(true);

		UnityPurchasing.Initialize(this, builder);
	}

	void IStoreListener.OnInitialized(IStoreController controller, IExtensionProvider extensions)
	{
		storeController = controller;
		Debug.Log("IAP Initialized.");
		InstantMsgUi.Show("IAP Initialized", 1, false, false);

		if (PurchasingId == 0)
		{
			// 서버는 구매 트랜젝션 없음. 만약 영수증 데이터가 있다면 서버는 이미 상품지급까지 끝낸 상태. Consume만 시키면 됨.
			// 루프를 돌지만, 포커스는 purchsingId 상품 하나다.
			foreach (Product item in storeController.products.all)
			{
				if (item.hasReceipt)
					storeController.ConfirmPendingPurchase(item); // 불행히 성공여부를 모른다.
			}
			State = States.Ready;
			NetUtil.ShowIAPWaitingUI(false);
			GameEvents.onUnityPurchasingInitialized();
		}
		else
		{
			// 서버가 구매중으로 인식하고 있는 상태. 오해를 풀도록 하자.
			resolvePurchase((bool success) =>
			{
				FrDebug.Log(LogTags.Purchase, "ResolvePurchase End.");

				if (success)
				{
					PurchasingId = 0;
					State = States.Ready;
					
				}
				NetUtil.ShowIAPWaitingUI(false);
				GameEvents.onUnityPurchasingInitialized();
			});
		}
	}

	void IStoreListener.OnInitializeFailed(InitializationFailureReason error)
	{
		Debug.Log("IAP Failed to Initialize.");
		// 설정오류인 경우에만 Fail이 된다고 한다.
		State = States.InitializationFailed;
		NetUtil.ShowIAPWaitingUI(false);
		GameEvents.onUnityPurchasingInitialized();
	}

	// IAP 4.x에서 추가된 오버로드. 상세 메시지만 로그로 남기고 기존 처리와 동일하게 동작한다.
	void IStoreListener.OnInitializeFailed(InitializationFailureReason error, string message)
	{
		Debug.Log($"IAP Failed to Initialize: {error} / {message}");
		((IStoreListener)this).OnInitializeFailed(error);
	}

	void resolvePurchase(BoolCallbackType onComplete)
	{
		// 서버가 구매중으로 인식하고 있는 상태. 만약 영수증 데이터가 있다면 Protocol.EndPurchase 요청하여 서버측 구매프로세스를
		// 끝내야 한다(상품은 이미 지급되었거나, 이제 지급해야 할 수 있다)
		// 루프를 돌지만, 포커스는 purchsingId 상품 하나다.
		bool targetFound = false;
		foreach (Product item in storeController.products.all)
		{
			if (item.hasReceipt)
			{
				targetFound = true;
				UnityInAppPurchaseData unityPurchaseData = JsonConvert.DeserializeObject<UnityInAppPurchaseData>(item.receipt);
				UnityInAppPurchaseDataPayload unityPayload = JsonConvert.DeserializeObject<UnityInAppPurchaseDataPayload>(unityPurchaseData.Payload);
				GoogleInAppPurchaseData purchaseData = JsonConvert.DeserializeObject<GoogleInAppPurchaseData>(unityPayload.json);
				UnityDeveloperPayload unityDevPayload = JsonConvert.DeserializeObject<UnityDeveloperPayload>(purchaseData.developerPayload);
				string devPayloadJ = System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(unityDevPayload.developerPayload));
				GoogleDeveloperPayload devPayload = JsonConvert.DeserializeObject<GoogleDeveloperPayload>(devPayloadJ);
				int developerPayload = devPayload.purchaseId;
				GoogleSkuDetails skuDetails = JsonConvert.DeserializeObject<GoogleSkuDetails>(unityPayload.skuDetails);

				if (PurchasingId == developerPayload)
				{
					NetEndPurchase netEnd = new NetEndPurchase(PurchasingId, unityPayload.json, unityPayload.skuDetails, "None");
					netEnd.Send(() =>
					{
						if(netEnd.msg.ErrorCode != ErrorCode.None)
						{
							FrDebug.Error(LogTags.Purchase, "ResolvePurchase Error Occur(EndPurchase got ServerError). ProductID: " + item.definition.id + " ErrorCode:" + netEnd.msg.ErrorCode);
							PurchaseResult result = new PurchaseResult() { ErrorType = PurchaseErrorTypes.HasServerError, ServerError = netEnd.msg.ErrorCode };
							PurchaseManager.ShowProperMessageBox(result);
							onComplete(false);
							return;
						}
						PurchaseManager.ShowRewardsPopup(netEnd.msg.Rewards);
						
						storeController.ConfirmPendingPurchase(item); // 불행히 성공여부를 모른다.

						//Tracking
						{
							long rewardTotal = netEnd.msg.Rewards.Count > 0 ? netEnd.msg.Rewards[0].Cnt : 0;
							double price = skuDetails.price_amount_micros / 1000000f;
							Tracking.OnPurchase(purchaseData.productId, rewardTotal, price, price, skuDetails.price_currency_code, unityPayload.json, unityPayload.signature);
						}

						onComplete(true);
					});
				}
				else
				{
					// PurchasingId와 다른 영수증이 남아있다??
					// 
					FrDebug.Error(LogTags.Purchase, $"PurchaseId not match - purchsingId:{PurchasingId} devPayload:{developerPayload}");
				}
			}
		}

		// 영수증이 없으므로 purchasingId는 결제취소된 것.
		if (!targetFound)
		{
			NetCancelPurchase net = new NetCancelPurchase(PurchasingId, 0);
			net.Send(() =>
			{
				onComplete(true);
			});
		}
	}

	public enum PrecheckError
	{
		// 구매가능
		None,
		// 인앱초기화 안됨.
		IAPNotEnabled,
		// 준비상태가 아님.
		StateNotReady,
		// 이전 결제 진행중임
		PurchasingIdExists,
	}
	
	public class PurchaseResult
	{
		public PurchaseErrorTypes ErrorType;
		public PrecheckError PrecheckError;
		public Reward[] Rewards;
		public ErrorCode ServerError;
		public PurchaseFailureReason FailReason;
	}
	public enum PurchaseErrorTypes
	{
		None,
		PrecheckFailed, // 구매 시작 불가 => PrecheckError를 봐야 한다.
		HasServerError, // 서버 오류 => ErrorCode를 봐야 한다.
		DevPayloadNotMatch, // 해커인가?
		IapPurchaseFailed, // 유니티 인앱 실패 => PurchaseFailureReason를 봐야 한다.
	}

	public delegate void PurchaseCompleteCb(PurchaseResult result);

	PurchaseCompleteCb onPurchaseComplete;

	public void ConsumeForce()
	{
		foreach (Product item in storeController.products.all)
		{
			if (item.hasReceipt)
				storeController.ConfirmPendingPurchase(item); // 불행히 성공여부를 모른다.
		}
	}

	public void StartPurchase(int shopId, int lgTier, PurchaseCompleteCb onComplete)
	{
		ShopDef shopDef = ShopCDB.Instance.GetDef(shopId);

		FrDebug.Log(LogTags.Purchase, "StartPurchase.");
		onPurchaseComplete = onComplete;

		if (storeController == null)
		{
			callPurchaseComplete(new PurchaseResult() { ErrorType = PurchaseErrorTypes.PrecheckFailed, PrecheckError = PrecheckError.IAPNotEnabled });
			return;
		}
		if (State != States.Ready)
		{
			callPurchaseComplete(new PurchaseResult() { ErrorType = PurchaseErrorTypes.PrecheckFailed, PrecheckError = PrecheckError.StateNotReady });
			return;
		}
		if (PurchasingId != 0)
		{
			callPurchaseComplete(new PurchaseResult() { ErrorType = PurchaseErrorTypes.PrecheckFailed, PrecheckError = PrecheckError.PurchasingIdExists });
			return;
		}

		
		State = States.Purchasing;
		NetUtil.ShowIAPWaitingUI(true);

		// 구매1단계: 서버로부터 구매ID를 생성해 온다.
		NetBeginPurchase netBegin = new NetBeginPurchase(shopId, lgTier);
		netBegin.msg.ForceBegin = true; // CHECK

		netBegin.Send(() =>
		{
			// 에러발생.
			if (netBegin.msg.ErrorCode != 0)
			{
				PurchaseResult result = new PurchaseResult() { ErrorType = PurchaseErrorTypes.HasServerError, ServerError = netBegin.msg.ErrorCode };
				callPurchaseComplete(result);
				return;
			}

			PurchasingId = netBegin.msg.PurchaseId;

			if (ErrorTestValue == "Up to BeginPurchase")
				return;

			// 구매2단계: 플랫폼 결제가 시작된다!!
			FrDebug.Log(LogTags.Purchase, "Start Platform purchase. PurchaseID:" + PurchasingId);
			storeController.InitiatePurchase(shopDef.ProductId, netBegin.msg.DeveloperPayloadJ);
		});
	}

	void callPurchaseComplete(PurchaseResult result)
	{
		NetUtil.ShowIAPWaitingUI(false);
		if (onPurchaseComplete != null)
		{
			onPurchaseComplete(result);
			onPurchaseComplete = null;
		}
		
	}

	PurchaseProcessingResult IStoreListener.ProcessPurchase(PurchaseEventArgs e)
	{
		// 클라에서의 유효성 검사는 하지 않는다.
		//#if UNITY_ANDROID && !UNITY_EDITOR
		//		CrossPlatformValidator validator = new CrossPlatformValidator(GooglePlayTangle.Data(), AppleTangle.Data(), Application.identifier);
		//		try
		//		{
		//			IPurchaseReceipt[] result = validator.Validate(e.purchasedProduct.receipt);
		//			for(int i = 0; i < result.Length; i++)
		//				Analytics.Transaction(result[i].productID, e.purchasedProduct.metadata.localizedPrice, e.purchasedProduct.metadata.isoCurrencyCode, result[i].transactionID, null);
		//		}
		//		catch (IAPSecurityException)
		//		{
		//			isSuccess = false;
		//		}
		//#endif

		FrDebug.Log(LogTags.Purchase, "Platform Purchase Completed. ProductID: " + e.purchasedProduct.definition.id);

		UnityInAppPurchaseData unityPurchaseData = JsonConvert.DeserializeObject<UnityInAppPurchaseData>(e.purchasedProduct.receipt);
		UnityInAppPurchaseDataPayload unityPayload = JsonConvert.DeserializeObject<UnityInAppPurchaseDataPayload>(unityPurchaseData.Payload);
		GoogleInAppPurchaseData purchaseData = JsonConvert.DeserializeObject<GoogleInAppPurchaseData>(unityPayload.json);
		UnityDeveloperPayload unityDevPayload = JsonConvert.DeserializeObject<UnityDeveloperPayload>(purchaseData.developerPayload);
		string devPayloadJ = System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(unityDevPayload.developerPayload));
		GoogleDeveloperPayload devPayload = JsonConvert.DeserializeObject<GoogleDeveloperPayload>(devPayloadJ);
		GoogleSkuDetails skuDetails = JsonConvert.DeserializeObject<GoogleSkuDetails>(unityPayload.skuDetails);

		if (PurchasingId != devPayload.purchaseId)
		{
			FrDebug.Error(LogTags.Purchase, "Platform Purchase Error Occur(DevPayloadNotMatch). ProductID: " + e.purchasedProduct.definition.id + " PurchasingId:" + PurchasingId + " DevPayload:" + purchaseData.developerPayload);
			PurchaseResult result = new PurchaseResult() { ErrorType = PurchaseErrorTypes.DevPayloadNotMatch };
			callPurchaseComplete(result);
			return PurchaseProcessingResult.Pending;
		}

		// 결제 종료 요청 및 보상.
		NetEndPurchase netEnd = new NetEndPurchase(PurchasingId, unityPayload.json, unityPayload.skuDetails, ErrorTestValue);
		netEnd.Send(() =>
		{
			if (netEnd.msg.ErrorCode != 0)
			{
				FrDebug.Error(LogTags.Purchase, "Platform Purchase Error Occur(EndPurchase got ServerError). ProductID: " + e.purchasedProduct.definition.id + " ErrorCode:" + netEnd.msg.ErrorCode);

				PurchaseResult result = new PurchaseResult() { ErrorType = PurchaseErrorTypes.HasServerError, ServerError = netEnd.msg.ErrorCode };
				callPurchaseComplete(result);
				return;
			}

			// Consume시킨다. (불행히 성공여부를 모른다.)
			if (ErrorTestValue == "None")
				storeController.ConfirmPendingPurchase(e.purchasedProduct);

			State = States.Ready;

			//Tracking
			{
				long rewardTotal = netEnd.msg.Rewards.Count > 0 ? netEnd.msg.Rewards[0].Cnt : 0;
				float price = (float)(skuDetails.price_amount_micros / 1000000f);
				Tracking.OnPurchase(purchaseData.productId, rewardTotal, price, price, skuDetails.price_currency_code, unityPayload.json, unityPayload.signature);
			}

			PurchaseResult result2 = new PurchaseResult() { Rewards = netEnd.msg.Rewards.ToArray() };

			callPurchaseComplete(result2);
		});

		return PurchaseProcessingResult.Pending;
	}

	void IStoreListener.OnPurchaseFailed(Product product, PurchaseFailureReason errorReason)
	{
		if (errorReason != PurchaseFailureReason.UserCancelled)
			FrDebug.Error(LogTags.Purchase, "Platform Purchase Failed. ProductId: " + product.definition.id + " ErrorReason:" + errorReason);

		FrDebug.Error(LogTags.Purchase, "Call NetCancelPurchase.");
		NetCancelPurchase netCancel = new NetCancelPurchase(PurchasingId, (int)errorReason);
		netCancel.Send(() =>
		{
			PurchasingId = 0;
			if (errorReason == PurchaseFailureReason.UserCancelled)
				State = States.Ready;
			else
				State = States.PurchaseError;

			PurchaseResult result = new PurchaseResult() { ErrorType = PurchaseErrorTypes.IapPurchaseFailed, FailReason = errorReason };
			callPurchaseComplete(result);
		});
	}

	static public void ShowProperMessageBox(PurchaseResult result)
	{
		if (result.ErrorType == PurchaseErrorTypes.None)
			return;

		if (result.ErrorType == PurchaseErrorTypes.PrecheckFailed)
		{
			string title = I18N.Translate(LC.MSGBOX_TITLE_PURCHASE_FAILURE);
			switch (result.PrecheckError)
			{
				case PrecheckError.IAPNotEnabled:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.IAP_FAILURE_REASON_PURCHASING_UNAVAILABLE));
					break;
				case PrecheckError.StateNotReady:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.PURCHASE_STATE_NOT_READY));
					break;
				case PrecheckError.PurchasingIdExists:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.PREV_PURCHASE_NOT_COMPLETED));
					break;
			}
			return;
		}
		else if (result.ErrorType == PurchaseErrorTypes.HasServerError)
		{
			NetUtil.ShowNetErrorMsgBox((int)result.ServerError, string.Empty, string.Empty);
		}
		else if (result.ErrorType == PurchaseErrorTypes.IapPurchaseFailed)
		{
			if (result.FailReason == PurchaseFailureReason.UserCancelled)
				return;

			string title = I18N.Translate(LC.MSGBOX_TITLE_PURCHASE_FAILURE);
			switch (result.FailReason)
			{
				case PurchaseFailureReason.PurchasingUnavailable:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.IAP_FAILURE_REASON_PURCHASING_UNAVAILABLE));
					break;
				case PurchaseFailureReason.ExistingPurchasePending:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.IAP_FAILURE_REASON_EXISTING_PURCHASE_PENDING));
					break;
				case PurchaseFailureReason.ProductUnavailable:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.IAP_FAILURE_REASON_PRODUCT_UNAVAILABLE));
					break;
				case PurchaseFailureReason.SignatureInvalid:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.IAP_FAILURE_REASON_SIGNATURE_INVALID));
					break;
				case PurchaseFailureReason.PaymentDeclined:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.IAP_FAILURE_REASON_PAYMENT_DECLINED));
					break;
				case PurchaseFailureReason.DuplicateTransaction:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.IAP_FAILURE_REASON_DUPLICATE_TRANSACTION));
					break;
				case PurchaseFailureReason.Unknown:
				default:
					GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.IAP_FAILURE_REASON_UNKNOWN));
					break;
			}
		}
		else if (result.ErrorType == PurchaseErrorTypes.DevPayloadNotMatch)
		{
			string title = I18N.Translate(LC.MSGBOX_TITLE_PURCHASE_FAILURE);
			GuiManager.Instance.ShowMsgBox(title, I18N.Translate(LC.IAP_FAILURE_DEVELOPER_PAYLOAD_MISMATCH));
		}
	}

	static public void ShowRewardsPopup(IList<Reward> rewards)
	{
		long amount = rewards[0].Cnt;
		GuiManager.Instance.ShowPopup(UiId.PurchasePopupUi, new PurchasePopupUiParam() { BasicReward = amount });
	}

}