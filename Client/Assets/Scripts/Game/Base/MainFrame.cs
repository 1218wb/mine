#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
#define USE_ILOVEGAME_QUIT

using UnityEngine;
using System.Collections;
using System;
using GameLogicInternal;
using CodeStage.AntiCheat.Detectors;
using CodeStage.AntiCheat.ObscuredTypes;
using Assets.Scripts.Game.Util;
using Framework.Utils;

[Flags]
public enum MainFrameFacilityFlags
{
	MainFrame = 1 << 0,
	GuiMgr = 1 << 1,
	ClockMgr = 1 << 2,
	NetworkManager = 1 << 3,
	AssetBundleLoadModule = 1 << 4,
	ResolutionMgr = 1 << 5,
	SfxPoolManager = 1 << 6,
	SfxManager = 1 << 7,
	// 위에 추가하세요
	_NumOfType,

	AllFlags = MainFrame
			|GuiMgr
			| ClockMgr
			| NetworkManager
			| AssetBundleLoadModule
			| ResolutionMgr
			| SfxPoolManager
}


public partial class MainFrame : MonoBehaviour {

	public static MainFrame Instance = null;
	bool _initialized = false;

	public static bool isApplicationQuiting = false;

	public static bool showQuitAppMsgBoxByEscapeKey = false;

	[System.NonSerialized]	public bool _started = false;
	[System.NonSerialized]	public bool _postInitCalled = false;
	[System.NonSerialized]	public bool _createdAtRunTime = false; // start() 시점에 false값이면 씬에 MainFrame이 미리 포함되어 있는 상황이다.
	//GameApp _gameApp = null;

	//public MainFrameFacilityFlags FacilityFlags { get; set; }

	Camera _worldCamera = null;
	CameraController _worldCameraController = null;
	GameLogic _gameLogic = null;

	public bool _guildwarNotiConnected = false;

	
	public IGameLogic gameLogic { get { return _gameLogic; }  }

	public Camera GetWorldCamera()
	{
		if (_worldCamera == null)
			if (SceneConfig.Instance != null)//_worldCamera = CameraUtil.GetCamera(CameraDepth.WorldCamera);
				_worldCamera = SceneConfig.Instance.worldCamera;

        //if (_worldCamera == null && includeMainCamera)
        //    _worldCamera = CameraUtil.FindMainCamera();
		return _worldCamera;
	}


	public CameraController GetWorldCameraController()
	{
		if (_worldCameraController == null)
		{
			Camera cam = GetWorldCamera();
			_worldCameraController = cam.transform.parent.GetComponent<CameraController>();
		}
		return _worldCameraController;
	}

	public Camera GetUiCamera()
	{
		return CameraUtil.GetCamera(CameraDepth.UICamera);
	}

	
	//int worldCamDisablingRefCnt = 0;
	public void HideWorldCamera(WorldCameraHideReason reason)
	{
		if(SceneManager.Instance != null)
			SceneManager.Instance._HideOrRestoreWorldCamera(true, reason);
	}
	public void RestoreWorldCamera(WorldCameraHideReason reason)
	{
		if (SceneManager.Instance != null)
			SceneManager.Instance._HideOrRestoreWorldCamera(false, reason);
	}


	/// <summary>
	/// MainFrame과 그의 부속장치들이 모두 초기화되었으면 true를 리턴한다.
	/// </summary>
	public bool IsInitialized() { return _initialized; }
	
	[HideInInspector]
	public Transform _sfx3dRoot;
	
	void Awake()
	{
#if UNITY_EDITOR
		// 임시 테스트
		
#endif

		if (Instance != null)
			FrDebug.Assert(false);
		else
			Instance = this;

		System.Environment.SetEnvironmentVariable("MONO_REFLECTION_SERIALIZER", "yes");

		MainframeUtil.LoadGameSettings();

		//
		// 로그 설정
		//
		LogService.enableLog = LogSettings.Instance._enableLog;

		/*--
		if (DeveloperConfig.Instance.misc.useCustomLogTagFlags)
			LogService.LogTagMask = (int)DeveloperConfig.Instance.misc.customLogTagFlags;
		else
		--*/
		LogService.LogTagMask = (int)LogSettings.Instance._tagFlags;
        
		//
		// AntiCheatToolkit 관련 세팅
		//
		//InjectionDetector.StartDetection(OnInjectionDetected);
		//ObscuredInt.SetNewCryptoKey(434523);
		//ObscuredCheatingDetector ocDetect = gameObject.AddComponent<ObscuredCheatingDetector>();
		//ocDetect.autoDispose = false;
		//ocDetect.autoStart = false;
		//SpeedHackDetector shDetector = gameObject.AddComponent<SpeedHackDetector>();
		//shDetector.autoDispose = false;
		//shDetector.interval = 1;
		//shDetector.maxFalsePositives = 5;
		//shDetector.coolDown = 30;
		//shDetector.autoStart = false;

		if (Application.isPlaying)
		{
			I18N.ChangeLanguage(DeviceConfig.Instance.Lang);
		}
		if (_initialized == false)
		{
			FrDebug.Log("MainFrame.Awake - Call Init()");
			Init();
		}

		_lazyUpdateGenerator = new LazyUpdateGenerator(_OnLazyUpdate);

		MainFrame.OnMainFrameFacilityCreated(MainFrameFacilityFlags.MainFrame);

#if UNITY_EDITOR
		GameEvents.onEditorResumed += OnEditorResumed;
		GameEvents.onEditorPaused += OnEditorPaused;
#endif
	}
	void OnDisable()
	{
		FrDebug.Log("MainFrame.Disable");
	}
	void OEnable()
	{
		FrDebug.Log("MainFrame.enable");
	}

	// Use this for initialization
	void Start ()
	{
		FrDebug.Log("MainFrame.Start");
		_started = true;
#if UNITY_EDITOR
		_CheckSceneError();
#endif

		
		if (_createdAtRunTime)
		{
			if (!_postInitCalled)
				ExceptionUtil.Throw("아직 초기화되지 않은 MainFrame장치들이 있습니다. MainFrame.OnMainFrameFacilityCreated()를 참고.");
		}
		else
		{
			// 스킬 테스트 툴인 경우 해당한다. 툴에서는 MainFrame이 씬에 미리 생성되어져 있으므로 MainFrame Facility타입이 추가된 경우 다시 생성해야 한다.
			if (!_postInitCalled)
				ExceptionUtil.Throw("메인프레임을 다시 생성하고 실행하세요.");
		}

		// 편의기능. 메인카메라에 혹시 audioListener가 있으면 disable시킨다(임의의 씬에서 UI를 테스트하는 등)
		if (Camera.main != null)
		{
			AudioListener l = Camera.main.GetComponent<AudioListener>();
			if (l != null)
				l.enabled = false;
		}

#if UKYANG_NETWORK_TEST
		InitDevTest();
#endif

	}

	void FixedUpdate()
	{
		if (gameLogic != null)
			gameLogic.OnFixedUpdate();
	}

	LazyUpdateGenerator _lazyUpdateGenerator;

	// Update is called once per frame
	void Update()
	{
		_HandleInput();

		_lazyUpdateGenerator.DoUpdate();

		Game.View.PortraitTextureCache.Instance.OnUpdate();
	}

	public void _OnSceneLoaded()
	{
		//_worldCamera = CameraUtil.GetCamera(CameraDepth.WorldCamera);
		_worldCamera = CameraUtil.FindMainCamera();
	}

	void _OnLazyUpdate(LazyUpdateType type)
	{
		if (gameLogic != null)
			gameLogic.OnLazyUpdate(type);

		GameEvents.OnLazyUpdate(type);

		if(type == LazyUpdateType.Every1s)
			FileLogger.UpdateAllFileLoggers(1f);
	}

	
	void _HandleInput()
	{
		if (Input.GetKeyUp("escape"))
		{
			HandleEscapeKey(false);
		}
		
		if (Input.GetKeyUp(KeyCode.F12))
		{
			FrUtil.SaveScreenshot();
		}

		//if (BuildSetting.instance.buildType != BuildSetting.BuildType.LIVE)

		//{
		//	if (Input.GetKeyDown(KeyCode.Z) || (Input.touchCount == 3 && _prevTouchCount == 0))
		//	{
		//		//if (GameSettings.Instance == null)
		//		//	return;

		//		//if (GameSettings.Instance._logSettings == null)
		//		//	return;

		//		ScreenLogger sl = LogSettings.Instance.GetComponent<ScreenLogger>();
		//		if (sl == null)
		//			return;

		//		sl.SetEnable(!sl.enabled);
		//	}

		//	_prevTouchCount = Input.touchCount;
		//}
	}

	UiCtrl _quitAppConfirmPopupUi = null;
	public static bool isEscapingByDashboardBackButton { get; private set; }

	public void HandleEscapeKey(bool byDashboard)
	{
		isEscapingByDashboardBackButton = byDashboard;
		FrDebug.Log("MainFrame.HandleEscapeKey()");

		if (_quitAppConfirmPopupUi != null)
		{
			_quitAppConfirmPopupUi.Close();
			return;
		}

		if (SceneLoadingManager.Instance != null && SceneLoadingManager.Instance.IsLoading())
		{
			FrDebug.Log("EscapeKey is ignored since the scene Is Loading.");
			return;
		}
        /*--
		if (TutorialManager.Instance.HasActiveTutorial() && !byDashboard)
		{
			_AskAndQuitApplication();

			//_quitAppConfirmPopupUi = GuiManager.Instance.ShowSystemMsgBox(I18N.Translate("튜토리얼이_진행중입니다") + @" " + I18N.Translate("게임을_종료하시겠습니까?"), MsgBoxType.OkCancel);
			//_quitAppConfirmPopupUi.SetResultCb(delegate(UiResult result)
			//{
			//	if (result.btId == ButtonId.Ok)
			//		MainFrame.Instance.QuitApplication();
			//});

			return;
		}
        --*/
		showQuitAppMsgBoxByEscapeKey = false;

		bool doNextHandleEscapeKey = false;
		if (!GuiManager.Instance.HandleEscapeKey())
			doNextHandleEscapeKey = true;

		if (showQuitAppMsgBoxByEscapeKey)
		{
			_AskAndQuitApplication();
			return;
		}

		if (doNextHandleEscapeKey && SceneManager.Instance != null)
		{
			bool handled = SceneManager.Instance.HandleEscapeKey();
			if(handled)
			{
				FrDebug.Log("EscapeKey has handled by SceneManager[" + SceneManager.Instance.name + "]");
				return;
			}
			_AskAndQuitApplication();
			return;
		}
		
	}

	public void OnApplicationQuit()
	{
		FrDebug.Log("MainFrame.OnApplicationQuit()");
		
		isApplicationQuiting = true;
		GameOption.SaveAll();
		GuiManager.Instance.CloseAll();
		FileLogger.CloseAllFileLoggers();
	}
	public void QuitApplication()
	{
		//ILGLogic.SendPlayerInfos();

		FrDebug.Log("MainFrame.QuitApplication");

		isApplicationQuiting = true;

		GuiManager.Instance.CloseAll();
		
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
		Application.Quit();
#endif
	}

#if UNITY_EDITOR
	void OnEditorResumed()
	{
        // 에디터에서는 ApplicationPause신호가 발생하지 않으므로 
        // Editor PlayMode가 'pause'->'play'로 바뀔 때 신호를 받아 에뮬레이트한다.
        //--if(DeveloperConfig.Instance.simulateAppPauseOnEditor)
        //--	OnApplicationPause(false);
    }
    void OnEditorPaused()
	{
        //--if (DeveloperConfig.Instance.simulateAppPauseOnEditor)
        //  --OnApplicationPause(true);
	}
#endif

	void OnApplicationPause(bool paused)
	{
		FileLogger.FlushAllFileLoggers();
		if (paused)
		{
			ObscuredPrefs.Save();
			//FrDebug.Log("[PlayTimeEvent] Save PlayerPrefs OnApplicationPaused");

			GameEvents.onApplicationPaused();
			
			
			ClockManager.Instance.EnableAccumulatingActivatingTime(false);
		}
		else
		{
			// Disconnect시 시간이 정지되는 모드였다면 다시 로그인한다.
			bool sceneWantPauseTime = SceneManager.Instance ? SceneManager.Instance.WantTimePause() : false;
			if (sceneWantPauseTime)
			{
				//재로그인
			}

			#if UKYANG_NETWORKTEST2
			ClockManager.Instance.SetServerTime(ClockManager.utcNow.Ticks - System.TimeSpan.TicksPerHour);
			//NetServiceWebsocket2._sessionExpiredSimul = true;
			#endif

			if (ClockManager.Instance != null)
				ClockManager.Instance.UpdateClock();
		
			GameEvents.onApplicationResumed();

			if (ClockManager.Instance != null && NetworkManager.Instance != null)
			{
				bool hasEnteredGame = (NetworkManager.Instance.IsTcpEstablished() && NetworkManager.Instance.GotPlayerStatus);
				if (hasEnteredGame)
				{
					if (ClockManager.Instance != null)
						ClockManager.Instance.DoTimeSync(() =>
						{
							ClockManager.Instance.EnableAccumulatingActivatingTime(true);
						});
				}
				else
				{
					ClockManager.Instance.EnableAccumulatingActivatingTime(true);
				}
			}

		}

	}

	void OnApplicationFocus(bool hasFocus)
	{
		//if(!hasFocus)
		//	ObscuredPrefs.Save();
	}

	void OnDestroy()
	{
		ObscuredPrefs.Save();
		//FrDebug.Log("[PlayTimeEvent] Save PlayerPrefs OnDestroy");

		FrDebug.Assert(Instance != null);
		Instance = null;
	}

	/// <summary>
	/// 첫번째 초기화 - MainFrame의 부속 Manager들이 초기화되기 전 호출
	/// </summary>
	public void Init()
	{
		Application.logMessageReceived += ExceptionUtil.HandleExceptionLog;

		
#if UNITY_EDITOR
		//if (DeveloperConfig.Instance.misc.simpleUnitTest)
		//{
		//	SimpleUnitTest.DoTest();
		//}
#endif

		// DateTime.Today는 자정 시각이라 Millisecond가 항상 0 → 연출 랜덤이 매번 같았다. 현재 시각 Tick으로 시드를 준다.
		UnityEngine.Random.InitState(unchecked((int)DateTime.Now.Ticks));

		//// TitleScene이 아니거나 활성화된 SceneConfig가 없으면 Online모드 확정하고 지금 GameLogic을 생성한다.
		//if (!FrontInfo.HasSetOnlineMode() && FrUtil.CanStartOfflineMode())
		//{
		//	FrontInfo.SetOnlineMode(false);
		//	CreateGameLogic();
		//}
		//else if (SceneConfig.Instance != null && SceneConfig.Instance._forceOfflineMode)
		//{
		//	if(!FrontInfo.HasSetOnlineMode())
		//		FrontInfo.SetOnlineMode(false);
		//	CreateGameLogic();
		//}

		//_gameApp = new GameApp();
		//_gameApp.Init();

		//_initialized = true;
		/*
		SceneConfig sceneConfig = FindFirstObjectByType<SceneConfig>();
		if (sceneConfig != null)
		{
			Camera cam = GetWorldCamera();
			if (cam != null && sceneConfig._defaultCameraPose.fov > 0)
			{
				cam.transform.localPosition = sceneConfig._defaultCameraPose.position;
				cam.transform.localRotation = Quaternion.Euler(sceneConfig._defaultCameraPose.rotation);
				cam.nearClipPlane = sceneConfig._defaultCameraPose.nearClip;
				cam.farClipPlane = sceneConfig._defaultCameraPose.farClip;
				cam.fieldOfView = sceneConfig._defaultCameraPose.fov;
			}

			if (sceneConfig._firstSceneUi != UiId.InvalidId)
				GuiManager.Instance.LoadSceneUi(sceneConfig._firstSceneUi, null);
		}
		*/
		//yield return new WaitForEndOfFrame();

		//GuiManager.Instance.LoadSceneUi(UiId.TestSceneUi1, null);

		//ApplyGameFrameRate();
		
#if UNITY_EDITOR
		QualitySettings.vSyncCount = 0;
#else
		QualitySettings.vSyncCount = 1;
#endif
	}

	/// <summary>
	/// MainFrame의 부속 Manager들이 초기화된 후 호출
	/// </summary>
	public void PostInit()
	{
		if(Application.isPlaying)
			FrDebug.Assert(_facilityCreatedFlags == MainFrameFacilityFlags.AllFlags);

		_postInitCalled = true;

		if (Application.isPlaying)
		{
			CreateSubsystem(typeof(PurchaseManager), "PurchaseManager", false);
			//CreateSubsystem(typeof(AdMobManager), "AdMobManager", false);
			CreateSubsystem(typeof(BgmVolumeDownByPopup), "BgmVolumeDownByPopup", false);
			CreateSubsystem(typeof(NativePlugin), "NativePlugin", false);

			GameEvents.OnTickerModified -= TickerMsgUi.OnStaticTickerModified;
			GameEvents.OnTickerModified += TickerMsgUi.OnStaticTickerModified;
			/*--
			CreateSubsystem(typeof(HomeEventBroker), "HomeEventBroker", true);
			CreateSubsystem(typeof(NpcDialogManager), "NpcDialogManager", true);
			CreateSubsystem(typeof(GmsUiManager), "GmsUiManager", true);

			//활성화된 SceneConfig가 없으면 Online모드 확정하고 지금 GameLogic을 생성한다.
			if (!FrontInfo.HasSetOnlineMode() && FrUtil.CanStartOfflineMode())
			{
				StartOfflineMode();
			}

			for (int i = 0; i < 1; i++)
			{
				Networks.netManagers[i].SetNetServiceProxy(Networks.netBehaviours[i]);
				Networks.netManagers[i].SetDefaultErrorCallback(Networks.netBehaviours[i].DefaultErrorCallback);
				Networks.netManagers[i].SetDefaultExceptionCallback(Networks.netBehaviours[i].DefaultExceptionCallback);
			}
            --*/
			// 타이틀 화면이 없으니 로직생성을 여기서
			CreateGameLogic();
		}

		ApplyDeviceOption();

		_initialized = true;
	}

	static MainFrameFacilityFlags _facilityCreatedFlags;
	//const int _facilityCreateFlagAll = (1<<(int)MainFrameFacilityType._NumOfType)-1;

	public static void OnMainFrameFacilityCreated(MainFrameFacilityFlags flag)
	{
		// UI즉석 테스트의 경우 MainFrame이 이미 생성되어져 있는 상황이기 때문에 MainFrame의 모든 GameObject가 Awake되는 시점을
		// 판단하기 위한 코드이다.

		_facilityCreatedFlags |= flag;
		Debug.Log("<color=blue>MainFrameFacility: " + flag.ToString() + "</Color>");
		// 모든 MainFrame 장치들이 생성(Awake)이 될 때, 즉시 MainFrame의 PostInit()를 진행시킨다.
		if (_facilityCreatedFlags == MainFrameFacilityFlags.AllFlags)
			MainFrame.Instance.TryPostInit();
	}

	public void CreateGameLogic()
	{
		FrDebug.Assert(gameLogic == null);

		_gameLogic = new GameLogic();
		_gameLogic.Init();
	}

	public void TryPostInit()
	{
		if(!_postInitCalled)
			PostInit();
	}

	public void StartOfflineMode()
	{
		if (!FrontInfo.HasSetOnlineMode())
			FrontInfo.SetOnlineMode(false);
		CreateGameLogic();
	}

	public void ApplyDeviceOption()
	{
		ApplyFrameRate();

		DeviceConfig option = DeviceConfig.Instance;

		SoundManager.Instance.bgmVolume = option.BgmVolume;
		SoundManager.Instance.voiceVolume = SoundManager.Instance.sfxVolume = option.FxVolume;
		SoundManager.Instance.bgmEnabled = !option.BgmSoundOff;
		SoundManager.Instance.sfxEnabled = SoundManager.Instance.voiceEnabled = !option.FxSoundOff;

		// 슬립모드 적용(단, 전투중엔 슬립모드가 되면 안된다)
		/*--bool isBattleGoing = IBattleSimulator_.Instance != null && IBattleSimulator_.Instance._state != BattleState.BattleFinished2;
		if (isBattleGoing)
			Screen.sleepTimeout = SleepTimeout.NeverSleep;
		else
        --*/
			Screen.sleepTimeout = option.KeepScreenOn ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;

		if (Application.isMobilePlatform)
			Application.runInBackground = false;
		else
			Application.runInBackground = true;
	}

	public void ApplyFrameRate()
	{
		switch (DeviceConfig.Instance.FrameRateType)
		{
			case 0:
				Application.targetFrameRate = 20;
				QualitySettings.vSyncCount = FrApplication.IsMobile ? 0 : 0;
				break;
			case 1:
				//Application.targetFrameRate = 40;
				Application.targetFrameRate = 30;
				QualitySettings.vSyncCount = FrApplication.IsMobile ? 2 : 0;
				break;
			case 2:
				//Application.targetFrameRate = 60;
				Application.targetFrameRate = 40;
				QualitySettings.vSyncCount = FrApplication.IsMobile ? 0 : 0;
				break;
			case 3:
				//Application.targetFrameRate = 60;
				Application.targetFrameRate = 60;
				QualitySettings.vSyncCount = FrApplication.IsMobile ? 1 : 0;
				break;
		}

		if (!FrApplication.IsMobile)
		{
            /*--
			switch (DeveloperConfig.Instance.misc.editorFrameRate)
			{
				case EditorFrameRateType.Rate60:
					Application.targetFrameRate = 60;
					QualitySettings.vSyncCount = 1;
					break;
				case EditorFrameRateType.DependOnClientConfig:
					break;
				case EditorFrameRateType.Unlimit:
					Application.targetFrameRate = 0;
					QualitySettings.vSyncCount = 0;
					break;
			}
            --*/
		}
		FrDebug.Log("FrameRate:" + Application.targetFrameRate);
	}

	public void MoveToTitleScene()
	{
		NetworkManager.Instance.Disconnect();

		SceneManager.Instance.onSceneDestroy = delegate()
		{
			ResetContent();
		};
		SceneLoadingManager.Instance.LoadScene(SceneNames.Title, null);
	}

	// Title씬으로 이동할 때 호출됨.
	public void ResetContent()
	{
		FrDebug.Log("MainFrame - Begin ResetContent...");

		//--TutorialManager.Instance.Destroy();
		GuiManager.Instance.ResetContent();
		MainframeUtil.ResetContent();
        //--RankingBoardCache.ResetContentAll();
        //--CommonUiObjPools.Instance.DestroyAllPools();
        //--GmsUiManager.Instance.ResetContent();
        SfxPoolManager.Instance.ResetContent();

		if (_gameLogic != null)
			_gameLogic.Destroy();
		_gameLogic = null;

		AssetBundleLoadModule.Instance.ResetContent();

		FrontInfo.ClearOnlineMode();
		_guildwarNotiConnected = false;
		//LoginInfo.accountName = string.Empty;

		FrDebug.Log("MainFrame - End ResetContent. ");
	}

	void OnInjectionDetected()
	{
		Debug.LogWarning("InjectionDetected.");
	}

	void OnObscuredCheatingDetected()
	{
		Debug.LogWarning("OnObscuredCheatingDetected.");
	}

	public void CreateSubsystem(System.Type type, string name, bool underUiRoot = false)
	{
		GameObject parentGo = underUiRoot ? UIRoot.list[0].gameObject : this.gameObject;
		GameObject subsystemGo = NGUITools.AddChild(parentGo, false);
		subsystemGo.AddComponent(type);
		subsystemGo.name = name;
	}

	void _AskAndQuitApplication()
	{
		//if (Application.isEditor)
		//{
			_quitAppConfirmPopupUi = GuiManager.Instance.ShowSystemMsgBox(I18N.Translate("게임을_종료하시겠습니까?"), MsgBoxType.OkCancel);
			_quitAppConfirmPopupUi.SetResultCb(delegate(UiResult result)
			{
				if (result.btId == ButtonId.OK)
					MainFrame.Instance.QuitApplication();
			});
		//}
		//else
		//{
			// SomethingSDK.QuitApplication();
		//}
	}


#if UNITY_EDITOR
	void _CheckSceneError()
	{
		//테스트를 위한 씬 실행시, MainFrame과 SceneConfig가 동시에 실행되지 않게끔 체크
		if (!_createdAtRunTime)
		{
			SceneConfig sceneConfig = FindFirstObjectByType<SceneConfig>();

			if (sceneConfig != null && sceneConfig.isActiveAndEnabled && sceneConfig._sceneId != SceneId.SkillTestScene)
			{
				sceneConfig.ShowErrorOnGUI("SceneConfig와 MainFrame을 동시에 실행할 수는 없습니다!! 둘 중 하나를 제거 또는 비활성화 바람.");
				gameObject.SetActive(false);
			}
		}
	}
#endif

}
