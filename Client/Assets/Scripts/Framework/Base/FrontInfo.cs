using UnityEngine;
using System.Collections;
using CodeStage.AntiCheat.ObscuredTypes;
using System.Collections.Generic;

public static class FrontInfo
{
	static OnlineMode _onlineMode = OnlineMode.NotDefined; // 아직 모드가 결정되지 않음
	static string _devAccountName;
	static AccountTypes _accountType = AccountTypes.Default;
	static string _gameServerAddress = string.Empty;

	readonly static string AccountTypeSaveKey = @"TH.AccountType";
	readonly static string DevAccountNameSaveKey = @"TH.DevAccountName";

	public static AccountTypes AccountType
	{
		get
		{
			if (_accountType == AccountTypes.Default)
				_accountType = (AccountTypes)PlayerPrefs.GetInt(AccountTypeSaveKey, (int)AccountTypes.Guest);
			return _accountType;
		}
		set
		{
			if (_accountType == value)
				return;
			_accountType = value;
			PlayerPrefs.SetInt(AccountTypeSaveKey, (int)_accountType);
		}
	}
	public static string DevAccountName
	{
		get
		{
			if(string.IsNullOrEmpty(_devAccountName))
				_devAccountName = ObscuredPrefs.GetString(DevAccountNameSaveKey, string.Empty);
			return _devAccountName;
		}
		set
		{
			if (_devAccountName == value)
				return;
			_devAccountName = value;
			ObscuredPrefs.SetString(DevAccountNameSaveKey, _devAccountName);
		}
	}

	public static string AccountName { get; private set; }

	public static void SetAccountTypeAndName(AccountTypes type, string name)
	{ 
		if (!FrApplication.IsLiveMode)
			Debug.Log("FrontInfo.SetAccountTypeAndName: " + type + ", " + name);

		AccountType = type;
		if (AccountName != name)
		{
			AccountName = name;
			GameOption.InvalidateAll();
		}
		if (type == AccountTypes.Dev)
			DevAccountName = name;

		_RebuildAccountHash();
	}
	
	/// <summary>
	/// online모드 여부 결정
	/// TitleScene이라면 Button을 클릭할 때 on/offline이 결정된다.
	/// TitleScene이 아니거나, TitleScene이라도 SceneConfig가 활성화되지 않은 상태면 MainFrame이 실행될때 on/offline이 결정된다.
	/// </summary>
	public static bool _offlineTest
	{
		get
		{
			FrDebug.Assert(_onlineMode != OnlineMode.NotDefined);
			return (_onlineMode == OnlineMode.Online) ? false : true;
		}
	}

	/// <summary>
	/// 서버에 의해 조종되는 클라 타입
	/// </summary>
#if UNITY_EDITOR
	public static ServiceStages ServiceStage = ServiceStages.Dev;
#else
	public static ServiceStages ServiceStage = ServiceStages.Dev;
#endif

	/// <summary>
	/// 서버주소 별칭. 개발자 옵션에서만 사용되는 값. 커스텀 주소 사용시에만 값이 존재. 
	/// </summary>
	//public static string gameServerAliasName { get; set; }

	/// <summary>
	/// Title씬에서 결정된 게임서버 주소. (커스텀 주소 사용을 안하면 'formalGameSeverAddress'와 동일하다)
	/// </summary>
	public static string gameServerAddress
	{
		get { return _gameServerAddress; }
		set {
			_gameServerAddress = value;
			if (Application.isEditor)
				ClientSettings.RecentDevGameServerUrl = value;
		}
	}

	/// <summary>
	/// 서버로부터 CheckVersion시 받은 정식 게임서버 주소.
	/// </summary>
	public static string formalGameSeverAddress { get; set; }

	/// <summary>
	/// 온라인 여부.
	/// </summary>
	public static OnlineMode onlineMode { get { return _onlineMode; } }

	// 로깅이 허용되는 보안레벨인가
	public static bool loggingAllowed
	{
		get
		{
			if (Application.isEditor)
				return true;
			else
			{
				// 기본은 white유저여부로 판단하되,
				//CheckVersion 이전엔 white유저여부를 알 수 없으므로 DeviceConfig의 FrontLog값으로 판단한다.

				if (_isWhite == -1)
					return DeviceConfig.Instance.FrontLog;
				return _isWhite == 1;
			}

		}
	}

	// UnitTest를 위해 Online모드로 강제설정한다.
	public static void SetOnlineForUnitTest()
	{
		_onlineMode = OnlineMode.Online;
		_RebuildAccountHash();
		FrDebug.Log("<color=white>Set OnlineMode = true(For UnitTest)</color>");
	}

	//public static string GetDefaultAccountNameForOffline()
	//{
	//	if (string.IsNullOrEmpty(DeveloperConfig.Instance.loginId))
	//		return System.Environment.MachineName;
	//	else
	//		return DeveloperConfig.Instance.loginId;
	//}

	//public static bool tutorialBattleOnLogin;

	// 로그인시 서버로부터 받는다.
	public static ServiceType serverServiceType = ServiceType.QA;

	public static bool CanService(ServiceType itemServiceType)
	{
		// 하위타입(예:Dev)의 Item은 상위서비스(예:QA)서버에서 등장하면 안된다.
		return itemServiceType >= serverServiceType;
	}

	/// <summary>
	/// Online모드가 지정되었나
	/// </summary>
	public static bool HasSetOnlineMode()
	{
		return _onlineMode == OnlineMode.NotDefined ? false : true;
	}

	public static void SetOnlineMode(bool isOnline)
	{
		FrDebug.Log("<color=white>set OnlineMode = " + isOnline + "</color>");
		if (_onlineMode == OnlineMode.NotDefined)
		{
			_onlineMode = isOnline ? OnlineMode.Online : OnlineMode.Offline;
			if (_onlineMode == OnlineMode.Online)
				FrDebug.Log(@"<color=white>Online mode start.</Color>");
		}
		else
		{
			FrDebug.Assert(false, @"OnlineMode has already set.");
		}
		_RebuildAccountHash();
	}


	public static void ClearOnlineMode()
	{
		FrDebug.Log("<color=white>Clear OnlineMode</color>");
		_onlineMode = OnlineMode.NotDefined;
		_RebuildAccountHash();
	}

	// (해킹 검출을 위한) 스테이지정보 + 최종 데미지 값
	public static string lastStage = string.Empty;

	/// <summary>
	/// 계정구분이 필요한 파일이름을 만드는데 쓰일 해시값. (계정 + 서버LocType을 이용해 해시를 만듦)
	/// (다른 서버로 로그인을 해도 같은 gameOption을 사용하는 문제로 인해 v160부터 LocType도 사용하도록 바꿈)
	/// </summary>
	public static string accountHash { get; private set; }

	/// <summary>
	/// accountHash의 이전 방식.(계정만으로 해시를 만듦)
	/// </summary>
	public static string oldStyleAccountHash { get; private set; }

	/// <summary>
	/// 로컬저장되는 캐쉬파일 암호키 (서버에서 받아와야??)
	/// </summary>
	public static string playerFileEncKey = @"tora.tora";
	static void _RebuildAccountHash()
	{
		Debug.Log("_RebuildAccountHash()");
		string acountNameEx = AccountName + (FrontInfo.onlineMode == OnlineMode.Online ? string.Empty : @"_");

		FrontInfo.oldStyleAccountHash = acountNameEx.GetMD5Hash();
		FrontInfo.accountHash = (acountNameEx + ((int)activeServerLoc)).ToString().GetMD5Hash();
	}

	/// <summary>
	/// 서버가 원하는 번들버전. 이 값은 VersionCheck시 서버로부터 받는다. white유저는 white번들버전가 들어있다.
	/// </summary>
	public static string wantBundleId = @"0";

	/// <summary>
	/// 프론트에 등록된 일반번들버전.
	/// </summary>
	public static string normalBundleVer = string.Empty;
	/// <summary>
	/// 프론트에 등록된 white유저용 번들버전.
	/// </summary>
	public static string testBundleVer = string.Empty;

	public static List<ServerCand> receivedServerList = new List<ServerCand>();

	public static void BuildServerList(ServerCand[] servers)
	{
		receivedServerList.Clear();
		if(servers != null)
			receivedServerList.AddRange(servers);

		// 서버가 아무 목록도 안줬다면 라이브 서버로만 채워둔다.
		//if (servers.IsNullOrEmpty())
		//{
		//	foreach (var entry in ClientSettings.Instance.GetServerLocationsForLive())
		//		receivedServerList.Add(new Entity.Server() { locType = entry.locId });
		//}
		
	}

	// CheckVersion시 서버에서 결정해 준 서버 로케이션
	static int _activeServerLoc = 0;

	public static int activeServerLoc
	{
		get
		{
			return _activeServerLoc;
		}
		set
		{ 
			if (_activeServerLoc == value) 
				return; 
			_activeServerLoc = value;
			GameOption.InvalidateAll();
			_RebuildAccountHash();
		}
	}

	// CheckVersion시 서버에서 결정해 준 서버 리전. ServerRegion참고.
	static int _activeServerRegion = 0;
	public static int activeServerRegion
	{
		get {
			if (DeveloperConfig.Instance.forceRegion > 0)
				return DeveloperConfig.Instance.forceRegion;
			return _activeServerRegion;
		}
		set { _activeServerRegion = value; }
	}

	// CheckVersion시 서버에서 결정해 준 서버 이름
	public static string activeServerName = string.Empty;

	static int _isWhite = -1;

	// 개발자인가
	public static bool isWhite 
	{
	  get
		{
			return _isWhite==1 || Application.isEditor;
		}
		set
		{
			_isWhite = value?1:0;
		}
	}

	public static bool DevOptionEnabled = false;
}
