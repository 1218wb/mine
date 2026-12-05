using Basis.CDB;
using Game.Entity;
using Newtonsoft.Json;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{

	public class ShopPopupUi : UiCtrlT<ShopPopupUiParam>
	{
		public UIListView _listView;
		public UILabel _leagueBenefitMsg;

		public UISmartButton _cheatPurchaseBt;
		public UIPopupList _errorTestPopupList;
		public UILabel _errorTestValue;

		List<ShopDef> _sortedShopDefs;

		Eventplan_ShopBonus _shopEvent = null;

		public static void ShowDeferred()
		{
			NetGetShopStatus net = new NetGetShopStatus();
			net.Send(() =>
			{
				GuiManager.Instance.ShowPopup(UiId.ShopPopupUi, new ShopPopupUiParam(net.msg.LgTierNo));
			});
		}

		protected override void OnInit()
		{
			_sortedShopDefs = new List<ShopDef>(ShopCDB.Instance.GetAllDefs());
			_sortedShopDefs.Sort((a, b) => { return a.SortNo.CompareTo(b.SortNo); });
			_shopEvent = EventplanManager.Instance.FindShopEvent();

			LeagueDef curLeagueDef = LeagueCDB.Instance.GetDef(_uiParam.CurrTierNo);
			int bonusPercent = _sortedShopDefs[0].BonusRewardsPercent[_uiParam.CurrTierNo-1];
			_leagueBenefitMsg.SetActiveEx(bonusPercent > 0);
			_leagueBenefitMsg.text = string.Format(I18N.Translate(LC.LEAGUE_BENEFITS_MSG), curLeagueDef.Name, bonusPercent);

			_listView.Init(_sortedShopDefs.Count, onUpdateShopEntryUi, null, onClickShopEntryUi, false);

			// 치트 구매·결제 에러 테스트 UI는 개발자 옵션을 켰을 때만 보인다(룸 개발자 패널과 같은 기준).
			bool showDevUi = FrontInfo.DevOptionEnabled;
			if (!showDevUi)
				_useCheatPurchase = false;
			_cheatPurchaseBt.SetActiveEx(showDevUi);
			if (_errorTestValue)
				_errorTestValue.SetActiveEx(showDevUi);

			if (_errorTestPopupList)
			{
				// 목록의 부모(Pivot/ErrorTest)에 "Error Test" 라벨과 버튼이 함께 있으므로 묶음째 숨긴다.
				_errorTestPopupList.transform.parent.gameObject.SetActive(showDevUi);
				_errorTestPopupList.Clear();
				_errorTestPopupList.SetActiveEx(showDevUi && PurchaseManager.Instance.ErrorTestValueList.Length > 0);
				foreach (string s in PurchaseManager.Instance.ErrorTestValueList)
					_errorTestPopupList.AddItem(s);
				_errorTestPopupList.value = PurchaseManager.Instance.ErrorTestValue;
				_errorTestValue.text = PurchaseManager.Instance.ErrorTestValue;
			}
			_cheatPurchaseBt.Select(_useCheatPurchase);
			GameEvents.onUnityPurchasingInitialized += onUnityPurchasingInitialized;
			GameEvents.OnEventsModified += OnEventsModified;
		}
		protected override void OnClose()
		{
			GameEvents.onUnityPurchasingInitialized -= onUnityPurchasingInitialized;
			GameEvents.OnEventsModified -= OnEventsModified;
		}

		public void OnChangeErrorTestSelection()
		{
			if (_errorTestPopupList)
			{
				PurchaseManager.Instance.ErrorTestValue = _errorTestPopupList.value;
				_errorTestValue.text = PurchaseManager.Instance.ErrorTestValue;
			}
		}

		static bool _useCheatPurchase = false;
		public void OnClickUseCheatPurchase()
		{
			_useCheatPurchase = !_useCheatPurchase;
			_cheatPurchaseBt.Select(_useCheatPurchase);
		}

		void onUnityPurchasingInitialized()
		{
			NetUtil.ShowIAPWaitingUI(false);
			_listView.Refresh();
		}

		void onUpdateShopEntryUi(GameObject go, int index)
		{
			ShopDef shopDef = _sortedShopDefs[index];
			go.GetComponent<ShopItemEntryUi>().Setup(shopDef, _shopEvent, _uiParam.CurrTierNo);
		}

		void OnEventsModified()
		{
			_shopEvent = EventplanManager.Instance.FindShopEvent();
			_listView.Refresh();
		}

		void onClickShopEntryUi(GameObject go, int index)
		{
			ShopDef shopDef = _sortedShopDefs[index];

			//testWithSample(shopDef);

			if (Application.isEditor || _useCheatPurchase)
			{
				NetBuyProduct net = new NetBuyProduct(shopDef.Id, _uiParam.CurrTierNo);
				net.Send(() =>
				{
					Tracking.OnPurchase("test_product", 1000, 10f, 10f, "USD", null, null);
					//MsgBoxUi.Show("(Reward popup)", net.msg.Rewards[0].Cnt.ToMoneyStringKMBT());
					PurchaseManager.ShowRewardsPopup(net.msg.Rewards);
				});
				return;
			}

			PurchaseManager.Instance.StartPurchase(shopDef.Id, _uiParam.CurrTierNo, (PurchaseManager.PurchaseResult result) =>
			{

				if (result.ErrorType == PurchaseManager.PurchaseErrorTypes.None)
				{
					PurchaseManager.ShowRewardsPopup(result.Rewards);
				}
				else
				{
					FrDebug.Log(LogTags.Purchase, "ErrorType:" + result.ErrorType + "\nServerError:" + result.ServerError + "\nIapReason:" + result.FailReason);
					//MsgBoxUi.Show(null, "ErrorType:" + result.ErrorType + "\nServerError:" + result.ServerError + "\nIapReason:" + result.FailReason);

					PurchaseManager.ShowProperMessageBox(result);
				}
			});

		}

		void testWithSample(ShopDef shopDef)
		{
			NetUtil.ShowIAPWaitingUI(true);

			NetBeginPurchase begin = new NetBeginPurchase(shopDef.Id, _uiParam.CurrTierNo);
			begin.msg.ForceBegin = true;

			begin.Send(() =>
			{
				if (begin.msg.ErrorCode != Protocol.ErrorCode.None)
				{
					MsgBoxUi.Show(begin.msg.ErrorCode.ToString());
					return;
				}
				string receiptJ = System.IO.File.ReadAllText("Assets/ToolSettings/SampleGooglePurchaseData.txt");
				UnityInAppPurchaseData unityPurchaseData = JsonConvert.DeserializeObject<UnityInAppPurchaseData>(receiptJ);
				UnityInAppPurchaseDataPayload unityPayload = JsonConvert.DeserializeObject<UnityInAppPurchaseDataPayload>(unityPurchaseData.Payload);
				//GoogleInAppPurchaseData purchaseData = JsonConvert.DeserializeObject<GoogleInAppPurchaseData>(unityPayload.json);
				//GoogleSkuDetails skuDetails = JsonConvert.DeserializeObject<GoogleSkuDetails>(unityPayload.skuDetails);
				//Debug.Log("receipt:" + purchaseData.developerPayload);
				NetEndPurchase end = new NetEndPurchase(begin.msg.PurchaseId, unityPayload.json, unityPayload.skuDetails, "None", true);
				end.Send(() =>
				{
					NetUtil.ShowIAPWaitingUI(false);
					PurchaseManager.ShowRewardsPopup(end.msg.Rewards);
				});
			});
		}
	}

	public class ShopPopupUiParam : UiParam
	{
		public int CurrTierNo;
		public ShopPopupUiParam(int currTierNo)
		{
			CurrTierNo = currTierNo;
		}
	}

}