#pragma warning disable 0649 // private field never assigned.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;
using Basis.CDB;
using Protocol.Entities;
using Protocol;
using GoogleMobileAds.Api;
using System.Collections;
using System.Threading;
using Engine.Framework;
using Game.Entity;

public class AdMobManager : MonoBehaviour
{
	public static AdMobManager Instance;

	//RewardBasedVideoAd ad;
	RewardedAd rewardedAd;

	[SerializeField] string appId;
	[SerializeField] string unitId;
	[SerializeField] bool isTest;
	[SerializeField] bool useTestUnit;
	[SerializeField] string TestDeviceId;

	Thread _mainThread;
	
	enum ResultContextTypes
	{
		AdLoaded,
		AdOpening,
		ErrorOccur,
		Rewarded,
	}
	class ResultContext
	{
		public ResultContextTypes Type;
		public string Error;
		public long Reward;
		public ResultContext(ResultContextTypes type)
		{ Type = type;  }
	}
	// Thread가 달라 비동기 처리.
	ResultContext _resultContext = null;

	void Awake()
	{
		Instance = this;
		_mainThread = System.Threading.Thread.CurrentThread;
	}

	void Start()
	{
		MobileAds.Initialize(appId);
		//ad = RewardBasedVideoAd.Instance;
		
		////광고요청이 성공적으로 로드되면 호출됩니다.
		//ad.OnAdLoaded += OnAdLoaded;
		////광고요청을 로드하지 못했을 때 호출됩니다.
		//ad.OnAdFailedToLoad += OnAdFailedToLoad;
		////광고가 표시될 때 호출됩니다.
		//ad.OnAdOpening += OnAdOpening;
		////광고가 재생되기 시작하면 호출됩니다.
		//ad.OnAdStarted += OnAdStarted;
		////사용자가 비디오 시청을 통해 보상을 받을 때 호출됩니다.
		//ad.OnAdRewarded += OnAdRewarded;
		////광고가 닫힐 때 호출됩니다.
		//ad.OnAdClosed += OnAdClosed;
		////광고클릭으로 인해 사용자가 애플리케이션을 종료한 경우 호출됩니다.
		//ad.OnAdLeavingApplication += OnAdLeavingApplication;

		LoadAd();

		
	}

	void LoadAd()
	{
		string unitId = this.unitId;
		
		if(FrApplication.IsDebugKeystoreMode)
		{
			isTest = true;
			useTestUnit = true;
		}

		if (isTest && useTestUnit)
		{
			unitId = "ca-app-pub-3940256099942544/5224354917"; //테스트 유닛 ID
		}

		//AdRequest request = new AdRequest.Builder().Build();
		//ad.LoadAd(request, unitId);

		this.rewardedAd = new RewardedAd(unitId);

		//광고요청이 성공적으로 로드되면 호출됩니다.
		rewardedAd.OnAdLoaded += OnAdLoaded;
		//광고요청을 로드하지 못했을 때 호출됩니다.
		rewardedAd.OnAdFailedToLoad += OnAdFailedToLoad2;
		rewardedAd.OnAdFailedToShow += OnAdFailedToShow;
		//광고가 표시될 때 호출됩니다.
		rewardedAd.OnAdOpening += OnAdOpening;
		//광고가 재생되기 시작하면 호출됩니다.
		//rewardedAd.OnAdStarted += OnAdStarted;
		//사용자가 비디오 시청을 통해 보상을 받을 때 호출됩니다.
		rewardedAd.OnUserEarnedReward += OnAdRewarded;
		//광고가 닫힐 때 호출됩니다.
		rewardedAd.OnAdClosed += OnAdClosed;
		//광고클릭으로 인해 사용자가 애플리케이션을 종료한 경우 호출됩니다.
		//rewardedAd.OnAdLeavingApplication += OnAdLeavingApplication;

		// Create an empty ad request.
		AdRequest request = null;
		if (isTest && TestDeviceId.Length > 0)
			request = new AdRequest.Builder().AddTestDevice(AdRequest.TestDeviceSimulator).AddTestDevice(TestDeviceId).Build();
		else
			request = new AdRequest.Builder().Build();

		// Load the rewarded ad with the request.
		this.rewardedAd.LoadAd(request);
	}

	public bool IsAdLoaded()
	{
		return rewardedAd != null && rewardedAd.IsLoaded();
	}

	public Callback OnAdLoadedCallback;
	public Callback OnAdOpeningCallback;
	public Callback OnAdRewardedCallback;

	public void OnBtnViewAdClicked()
	{
		if (this.rewardedAd.IsLoaded())
		{
			this.rewardedAd.Show();
		}
		else
		{
			InstantMsgUi.Show(I18N.Translate(LC.AD_IS_NOT_LOADED), 1.5f);
		}

		//if (ad.IsLoaded())
		//{
		//	Debug.Log("View Ad");
		//	ad.Show();
		//}
		//else
		//{
		//	Debug.Log("Ad is Not Loaded");
		//	LoadAd();
		//}
	}

	void OnAdLoaded(object sender, EventArgs args)
	{
		Debug.Log("OnAdLoaded IsMainThread=" + (_mainThread == System.Threading.Thread.CurrentThread));
		_resultContext = new ResultContext(ResultContextTypes.AdLoaded);
		
	}
	void OnAdFailedToLoad(object sender, AdFailedToLoadEventArgs e)
	{
		Debug.Log("OnAdFailedToLoad");
		
	}
	void OnAdFailedToLoad2(object sender, AdErrorEventArgs e)
	{
		Debug.Log("OnAdFailedToLoad");

		_resultContext = new ResultContext(ResultContextTypes.ErrorOccur) { Error = e.Message };
	}
	void OnAdFailedToShow(object sender, AdErrorEventArgs e)
	{
		Debug.Log("OnAdFailedToShow");

		_resultContext = new ResultContext(ResultContextTypes.ErrorOccur) { Error = e.Message };
	}

	void OnAdOpening(object sender, EventArgs e)
	{
		Debug.Log("OnAdOpening");
		_resultContext = new ResultContext(ResultContextTypes.AdOpening);
	}

	void OnAdStarted(object sender, EventArgs e)
	{
		Debug.Log("OnAdStarted IsMainThread=" + (_mainThread == System.Threading.Thread.CurrentThread));
	}

	void OnAdRewarded(object sender, GoogleMobileAds.Api.Reward e)
	{
		Debug.Log("OnAdRewarded IsMainThread=" + (_mainThread == System.Threading.Thread.CurrentThread));
		_resultContext = new ResultContext(ResultContextTypes.Rewarded) { Reward = (long)e.Amount };
	}

	void OnAdClosed(object sender, EventArgs e)
	{
		Debug.Log("OnAdClosed IsMainThread=" + (_mainThread == System.Threading.Thread.CurrentThread));
		LoadAd();
	}
	void OnAdLeavingApplication(object sender, EventArgs e) { Debug.Log("OnAdLeavingApplication"); }

	private void Update()
	{
		if(_resultContext != null)
		{
			switch(_resultContext.Type)
			{
				case ResultContextTypes.AdLoaded:
					if (OnAdLoadedCallback != null)
						OnAdLoadedCallback();
					break;
				case ResultContextTypes.AdOpening:
					if (OnAdOpeningCallback != null)
						OnAdOpeningCallback();
					break;
				case ResultContextTypes.ErrorOccur:
					string msg = I18N.Translate(LC.AD_HAS_PROBLEM_LOADING_VIDEO);
					if (FrontInfo.DevOptionEnabled)
						msg += "(" + _resultContext.Error + ")";

					InstantMsgUi.Show(msg, 1.5f);
					break;
				case ResultContextTypes.Rewarded:
					if (OnAdRewardedCallback != null)
						OnAdRewardedCallback();
					break;
			}
			
			_resultContext = null;
		}
	}
}
