using Game.Entity;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Analytics;

public class Tracking
{
	static public void SetUserId(int userId)
	{
		//// 유니티
		// Unity 6에서 Analytics.SetUserId가 제거됨. 사용자 ID 연동이 필요하면 Unity Analytics(UGS) SDK로 교체해야 한다.
	}

	static public void OnSignup(AccountTypes accountType)
	{
		//// 유니티
		AuthorizationNetwork type = AuthorizationNetwork.Internal;

		if (Application.isEditor)
		{
		}
		else if (FrApplication.IsMobileIPhone)
		{
			type = AuthorizationNetwork.GameCenter;
		}
		else
		{ 
			if (accountType == AccountTypes.Facebook)
				type = AuthorizationNetwork.Facebook;
			else if (accountType == AccountTypes.Google)
				type = AuthorizationNetwork.Google;
		}

		PlayerStatus playerStatus = PlayerManager.Instance.PlayerStatus;

		AnalyticsEvent.UserSignup(type, new Dictionary<string, object>()
		{
			{ "user_id", playerStatus.Uid }
		});

		//// 코차바
		var koEvent = new Kochava.Event(Kochava.EventType.RegistrationComplete);
		koEvent.userId = playerStatus.Uid.ToString();
		Kochava.Tracker.SendEvent(koEvent);
	}

	static public void OnAchievement(string name, int duration)
	{
		PlayerStatus playerStatus = PlayerManager.Instance.PlayerStatus;

		//// 코차바
		var koEvent = new Kochava.Event(Kochava.EventType.Achievement);
		koEvent.userId = playerStatus.Uid.ToString();
		koEvent.name = name;
		koEvent.duration = duration;
		Kochava.Tracker.SendEvent(koEvent);
	}

	static bool _gameShareSent = false;

	static public void OnShareLink()
	{
		if (_gameShareSent)
			return;

		_gameShareSent = true;

		PlayerStatus playerStatus = PlayerManager.Instance.PlayerStatus;

		AnalyticsEvent.Custom("game_share", new Dictionary<string, object>()
		{
			{ "user_id", playerStatus.Uid }
		});

		////// 코차바
		//var koEvent = new Kochava.Event("GameShare");
		//koEvent.userId = playerStatus.Uid.ToString();
		//Kochava.Tracker.SendEvent(koEvent);
	}

	static public void OnLevelUp()
	{
		Debug.Log("Tracking.OnLevelUp");
		//// 유니티
		PlayerStatus playerStatus = PlayerManager.Instance.PlayerStatus;
		AnalyticsEvent.LevelUp(playerStatus.Lv, new Dictionary<string, object>()
		{
			{ "user_id", playerStatus.Uid },
			{ "user_lv", playerStatus.Lv },
			{ "user_money", playerStatus.Money },
		});
		//// 코차바
		var koEvent = new Kochava.Event(Kochava.EventType.LevelComplete);
		koEvent.userId = playerStatus.Uid.ToString();
		koEvent.level = playerStatus.Lv.ToString();
		Kochava.Tracker.SendEvent(koEvent);
	}

	static public void OnChipsAcquired(long amount, int stageId)
	{
		//// 유니티
		PlayerStatus playerStatus = PlayerManager.Instance.PlayerStatus;
		AnalyticsEvent.ItemAcquired(AcquisitionType.Soft, "Bet", amount, "0", null, stageId.ToString(), null, new Dictionary<string, object>()
		{
			{ "user_id", playerStatus.Uid },
			{ "user_lv", playerStatus.Lv },
			{ "user_money", playerStatus.Money },
		});
		////// 코차바
		//var koEvent = new Kochava.Event("WinChips");
		//koEvent.userId = playerStatus.Uid.ToString();
		//koEvent.quantity = amount;
		//Kochava.Tracker.SendEvent(koEvent);
	}

	static public void OnChipsSpent(long amount, int stageId)
	{
		//// 유니티
		PlayerStatus playerStatus = PlayerManager.Instance.PlayerStatus;
		AnalyticsEvent.ItemSpent(AcquisitionType.Soft, "Bet", amount, "0", null, stageId.ToString(), null, new Dictionary<string, object>()
		{
			{ "user_id", playerStatus.Uid },
			{ "user_lv", playerStatus.Lv },
			{ "user_money", playerStatus.Money },
		});
		////// 코차바
		//var koEvent = new Kochava.Event("LoseChips");
		//koEvent.userId = playerStatus.Uid.ToString();
		//koEvent.quantity = amount;
		//Kochava.Tracker.SendEvent(koEvent);
	}
	static public void OnViewAds()
	{
		Debug.Log("Tracking.OnViewAds");
		//PlayerStatus playerStatus = PlayerManager.Instance.PlayerStatus;
		//AnalyticsEvent.AdStart(true, AdvertisingNetwork.)
	}

	static public void OnPurchase(string productId, long acquiredChips, double dallorPrice, double price, string currency, string receipt, string receiptSig)
	{
		Debug.Log("Tracking.OnPurchase");

		//// 유니티
		PlayerStatus playerStatus = PlayerManager.Instance.PlayerStatus;
		AnalyticsEvent.IAPTransaction("Shop", (float)dallorPrice, "0", null, null, null, new Dictionary<string, object>()
		{
			{ "user_id", playerStatus.Uid },
			{ "user_lv", playerStatus.Lv },
			{ "user_money", playerStatus.Money },
			{ "chip_amount",  acquiredChips},
			{ "product_id",  productId},
			{ "local_price",  price},
			{ "currency",  currency},
		});
		OnChipsAcquired(acquiredChips, 0);

		//// 코차바
		Kochava.Event myEvent = new Kochava.Event(Kochava.EventType.Purchase);
		myEvent.userId = playerStatus.Uid.ToString();
		myEvent.level = playerStatus.Lv.ToString();
		myEvent.name = productId;
		myEvent.contentId = productId;
		myEvent.price = price;
		myEvent.currency = currency;
		myEvent.quantity = acquiredChips;
		if (FrApplication.IsMobileAndroid && receipt != null)
			myEvent.setReceiptFromGooglePlayStore(receipt, receiptSig);
		//else if (FrApplication.IsMobileIPhone)
		//	myEvent.setReceiptFromAppleAppStoreBase64EncodedString(...);
		Kochava.Tracker.SendEvent(myEvent);
	}
}
