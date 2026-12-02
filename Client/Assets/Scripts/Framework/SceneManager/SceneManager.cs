using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public abstract class SceneManagerFactory
{
	abstract protected SceneManager CreateObj(SceneId sceneId);
}

public class SceneParam
{
	public UiId wantUiId; // Scene의 MainUI가 로드된 직후 띄울 UI를 지정
	public UiParam wantUiParam;
	public UiPush wantUiPush;

	public SceneParam() { wantUiId = UiId.Invalid; wantUiParam = null; wantUiPush = UiPush.None; }
	public SceneParam(UiId uiId, UiParam uiParam, UiPush pushOpt)
	{
		this.wantUiId = uiId;
		this.wantUiParam = uiParam;
		this.wantUiPush = pushOpt;
	}
}


/// <summary>
///  Scene loading Post Operation. 씬 로딩 및 메인UI로드 직후 호출되는 동작을 정의한다.
/// </summary>
public class SPOP
{
}

/// <summary>
/// UI를 로딩하는 SPOP
/// </summary>
public class SPOPLoadUi : SPOP
{
	public UiCtrlType type;
	public UiId uiId;
	public UiParam uiParam;
	public UiPush uiPush;
	public SPOPLoadUi(UiCtrlType type, UiId uiId, UiParam uiParam, UiPush uiPush)
	{
		this.type = type;  this.uiId = uiId; this.uiParam = uiParam; this.uiPush = uiPush;
	}
}

public abstract class SceneManager : MonoBehaviour
{
	static public SceneManager Instance;

	public SceneId _sceneId = SceneId.None;
	protected enum SceneLoadingState
	{
		None,
		Inited,
		PostInited,
		WillDestroy,
	}
	protected SceneLoadingState _sceneLoadingState { get; private set; }

	float _loadingProgress = 0;

	public string prevSceneName { get; private set; }
	public string sceneName { get; private set; }

	public SceneData _sceneDataBase;

	[System.NonSerialized]
	public UiId _mainUiId = UiId.Invalid;

	public SceneParam _param { get; protected set;  }

	public CallbackType onSceneDestroy = null;

	//--List<SPOP> _spopList;

	bool _selfLoading = false;
	float _nextLazyUpdateCheckTime = 0;
	long _lazyUpdateSeq = 0;

	//WorldCameraHideReason _worldCamHideReasons = 0;
	int[] _worldCamHideRefCnts = new int[(int)WorldCameraHideReason._NumOfTypes];
	

	protected virtual void OnTest() { }

	/// <summary>
	/// 씬 초기화시 첫번째로 호출됨 (OnInit -> OnInitSceneMainUi -> OnPostInit)
	/// 씬의 MainUi는 아직 생성되어 있지 않다.
	/// 아직 로딩 진행창이 떠 있는 상황이므로 무거운 초기화작업을 진행할 수 있다. 
	/// (무거운 초기화 작업이 오래 걸리는 경우, OnUpdateLoading()를 사용하여 시분할로 진행할 수 있다)
	/// </summary>
	protected virtual void OnInit() { }

	/// <summary>
	/// 씬 초기화시 두번째로 호출됨 (OnInit -> OnInitSceneMainUi -> OnPostInit)
	/// 씬의 MainUi가 생성된 직후이다(단, 생성이 아니라 UI Stack기능에 의해 재 활성화되었을 수 있음)
	/// 아직 로딩 진행창이 떠 있는 상황.
	/// </summary>
	protected virtual void OnInitSceneMainUi() { }

	/// <summary>
	/// 씬 초기화시 세번째로 호출됨 (OnInit -> OnInitSceneMainUi -> OnPostInit)
	/// 씬로딩 프로세스가 완료된 직후 호출된다.
	/// 씬UI가 노출되는 상황이므로 무거운 초기화 작업을 진행하지 말것(OnInit(), OnInitSceneMainUi()에서 하거나, OnUpdateLoading()를 이용한다)
	/// </summary>
	protected virtual void OnPostInit() { }

	protected virtual void OnUpdate() { }

	protected virtual void OnLazyUpdate(LazyUpdateType lazyType) { }

	protected virtual void OnClose() { }

	protected virtual void OnClick(GameObject go) { }
	//protected virtual void OnGameMsg(GameMsg msg) { }

	protected virtual void OnDragStart(GameObject go)
	{
	}
	protected virtual void OnDragEnd(GameObject go)
	{
	}
	protected virtual void OnDrag(GameObject go, Vector2 delta)
	{
	}
	protected virtual void OnPress(GameObject go, bool pressed)
	{
	}
	protected virtual void OnSceneMainUiPushed(bool pushed)
	{
	}

	public bool IsPostInitDone()
	{
		return _sceneLoadingState == SceneLoadingState.PostInited;
	}

	//[System.NonSerialized]
	//public static UiId _extraUiId = UiId.Invalid;
	//public static UiParam _extraUiParam = null;

	public void _Init()
	{
		_sceneLoadingState = SceneLoadingState.Inited;

		SceneLoadingManager sceneLoader = SceneLoadingManager.Instance;
		if (sceneLoader == null)
			sceneName = string.Empty;
		else
			sceneName = SceneLoadingManager.GetLoadedSceneName();

		_param = sceneLoader._sceneParamToLoad;

		if (MainFrame.Instance != null)
			MainFrame.Instance._OnSceneLoaded();

		// 끊김시 복구모드를 기본으로 설정.
		//--Networks.netBehaviours[0].recoverModeForDisconnect = NetRecoverMode.None;

		if(_selfLoading)
			OnTest();

		OnInit();

		if (SceneLoadingManager.Instance._isPoping)
		{
			// UI Pop동작에 의해 Scene이 로드된 직후인 경우, 이 씬의 MainUi는 현재 Push되어 있으므로, 일부러 호출해 주어야 한다.
			NotifySceneMainUiPushed(_sceneId, true); // Scene MainUi가 푸시됨.

			GuiManager.Instance.PopUi();
		}
		else if(_mainUiId != UiId.Invalid)
		{
			UiPush uiPush = (GuiManager.Instance.GetCurrMainUi() != null) ? UiPush.Push : UiPush.None;
			//if (uiPush == UiPush.Push)
			//	GuiManager.Instance.ShowMsgBox(UiId.ExceptionMsgBoxUi, new ExceptionMsgBoxUiParam(LogType.Error, "테스트", "MainUi Push", ""));
			
			UiCtrl sceneMainUi = GuiManager.Instance.LoadMainUi(_mainUiId, null, uiPush);
			sceneMainUi._sceneIdForMainUi = _sceneId;
		}
		
		OnInitSceneMainUi();

		//if (onMainUiLoadComplete != null)
		//{
		//	onMainUiLoadComplete();
		//	onMainUiLoadComplete = null;
		//}
		//--if (_spopList != null)
		//--	_HandleSPOPList();
		
		//if (_extraUiId != UiId.Invalid)
		//{
		//	GuiManager.Instance.LoadMainUi(_extraUiId, _extraUiParam, UiPush.Main);
		//	//switch (_extraUiId)
		//	//{
		//	//	case UiId.BarrackMainUi:
		//	//		IContentsLockManager_.Instance.KnockLockerRoom();
		//	//		break;
		//	//}
		//	_extraUiId = UiId.Invalid;
		//	_extraUiParam = null;
		//}
	}

	public void _DoPostInit()
	{
		if (_sceneLoadingState == SceneLoadingState.PostInited)
			return;

		OnPostInit();

		_sceneLoadingState = SceneLoadingState.PostInited;
	}

	//public void _EndPrepare()
	//{
	//	_DoPostInit();
	//}

	/// <summary>
	/// 만약 초기화시 heavy한 작업을 시분할로 하고 싶을 때 사용한다. 
	/// 로딩이 끝나면 loadingProgress를 1로 리턴해야 한다. (이때 SceneLoadingManager에서 씬로딩 프로세스을 완료시킨다)
	/// (loadingProgress값은 씬로딩창에서 로딩 진행도 출력에 참고된다)
	/// </summary>
	protected virtual void OnUpdateLoading(ref float loadingProgress)
	{
		loadingProgress = 1;
	}
	

	void Awake()
	{
		SceneLoadingManager.Instance._OnSceneManagerAwake(this);
		prevSceneName = SceneLoadingManager.Instance.GetPrevSceneName();
		FrDebug.Assert(Instance == null);
		Instance = this;
	}
	void OnDestroy()
	{
		if (onSceneDestroy != null)
			onSceneDestroy();

		FrDebug.Assert(Instance != null);
		Instance = null;
	}

	void OnEnable()
	{
		//LogicEvents.onGameMsg += HandleGameMsg;
		UICamera.onClick += HandleClick;
		UICamera.onPress += HandlePress;
		UICamera.onDragStart += HandleDragStart;
		UICamera.onDragEnd += HandleDragEnd;
		UICamera.onDrag += HandleDrag;
		UICamera.onHover += HandleHover;
		UICamera.onDragOver += HandleDragOver;
		UICamera.onPress += OnPress;
	}
	void OnDisable()
	{
		//LogicEvents.onGameMsg -= HandleGameMsg;
		UICamera.onClick -= HandleClick;
		UICamera.onPress -= HandlePress;
		UICamera.onDragStart -= HandleDragStart;
		UICamera.onDragEnd -= HandleDragEnd;
		UICamera.onDrag -= HandleDrag;
		UICamera.onHover -= HandleHover;
		UICamera.onDragOver -= HandleDragOver;
		UICamera.onPress -= OnPress;
	}

	void Start()
	{
		//if (_loadingState == LoadingState.None) // 씬을 독립적으로 테스트하는 경우(SceneLoadingManager에 의해 로딩되지 않은 경우) 직접 Init호출
		//	_Prepare();
	}

	public void Destroy()
	{
		if(!MainFrame.isApplicationQuiting)
			GameEvents.onSceneWillChange();
		OnClose();
		Destroy(gameObject);
	}

	int _updateCnt = 0; // Scene Async시점과 같은 프레임에 초기화가 호출되면 번들 리소스 로딩 실패하여 1프레임 늦게 SceneManager의 초기화를 유도한다.

	protected virtual void Update()
	{
		if (_updateCnt == 1 && _sceneLoadingState == SceneLoadingState.None)
		{
			// 이전씬이 없으면 단독 씬 호출로 판단
			_selfLoading = string.IsNullOrEmpty(SceneLoadingManager.Instance.GetPrevSceneName());
			_Init();
		}

		_updateCnt++;

		if (_sceneLoadingState == SceneLoadingState.Inited && _selfLoading && _loadingProgress == 1)
			_DoPostInit();

		//RbDebug.Assert(_loadingState != LoadingState.None);

		if (_sceneLoadingState == SceneLoadingState.Inited)
		{
			OnUpdateLoading(ref _loadingProgress);
		}
		else if (_sceneLoadingState == SceneLoadingState.PostInited)
		{
			OnUpdate();

			// 게으른 업데이트 제공
			if (_nextLazyUpdateCheckTime < Time.unscaledTime)
			{
				OnLazyUpdate(LazyUpdateType.Every50ms);
				_nextLazyUpdateCheckTime += 0.05f; // 최소 50ms 단위부터 시작
				if (_nextLazyUpdateCheckTime < Time.unscaledTime)
					_nextLazyUpdateCheckTime = Time.unscaledTime;
				_lazyUpdateSeq++;

				if (_lazyUpdateSeq % 2 == 0)
					OnLazyUpdate(LazyUpdateType.Every100ms);
				if (_lazyUpdateSeq % 20 == 0)
					OnLazyUpdate(LazyUpdateType.Every1s);
				if (_lazyUpdateSeq % 100 == 0)
					OnLazyUpdate(LazyUpdateType.Every5s);
				if (_lazyUpdateSeq % 200 == 0)
					OnLazyUpdate(LazyUpdateType.Every10s);
			}
		}

		//if (!_devOptionUiState)
		//{
		//	if (Input.touchCount >= 4 || (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.F10)))
		//	{
		//		_devOptionUiState = true;
		//		GuiManager.Instance.ShowQueuedPopup(UiId.DevOptionUi, null).SetResultCb(delegate(UiResult result) {
		//			_devOptionUiState = false;
		//		});
		//	}
		//}
	}
	//static bool _devOptionUiState = false;

	public float GetLoadingProgress()
	{
		return _loadingProgress;
	}

	void HandleClick(GameObject go)
	{
		//if (go && go.layer == Layers.UI)
		//	return;

		OnClick(go);
	}

	//toturial
	public void OnClickForTutorial(GameObject go)
	{
		OnClick(go);
	}
	public void OnPressForTutorial(GameObject go, bool isPressed)
	{
		OnPress(go, isPressed);
	}

	bool _devOptionEnabledOnDragStart;


	void HandleDragStart(GameObject go)
	{
		//FrDebug.Log("HandleDragStart : " + ((go == null) ? "null " : go.name));
		//if (go && go.layer == Layers.UI)
		//	return;
		_devOptionEnabledOnDragStart = FrontInfo.DevOptionEnabled;

		OnDragStart(go);
	}

	void HandleDragEnd(GameObject go)
	{
		//if (go && go.layer == Layers.UI)
		//	return;

		//FrDebug.Log("HandleDragEnd : " + ((go == null) ? "null " : go.name));
		OnDragEnd(go);
	}
	void HandlePress(GameObject go, bool state)
	{
		//FrDebug.Log("HandlePress : " + ((go==null )? "null " : (go.name + " state:")) + state);
	}
	

	public void HandleDrag(GameObject go, Vector2 delta)
	{
		//if (go && go.layer == Layers.UI)
		//	return;
		//FrDebug.Log("HandleDrag:" + go.name + " delta:" + delta.x + ", " + delta.y + " total: " + UICamera.currentTouch.totalDelta.x);

		if (FrontInfo.isWhite || Application.isEditor)
		{
			// 좌하단에서 우상단 드래그시 개발자 버튼 열리게.
			if (UICamera.currentTouch != null
				&& ResolutionManager.Instance != null
				&& UICamera.currentTouch.totalDelta.x > ResolutionManager.Instance._currScreenWidth * 85 / 100
				&& UICamera.currentTouch.totalDelta.y > ResolutionManager.Instance._currScreenHeight * 85 / 100)
			{
				if (_devOptionEnabledOnDragStart == FrontInfo.DevOptionEnabled)
				{
					FrontInfo.DevOptionEnabled = !_devOptionEnabledOnDragStart;
					MainframeUtil.SettingDevOption(!_devOptionEnabledOnDragStart);

					GameEvents.OnDevOptionChanged();
				}

				if(!DeviceConfig.Instance.FrontLog)
				{
					DeviceConfig.Instance.FrontLog = true;
					DeviceConfig.Save();
				}
				//LiveTitleSceneMainUi titleUi = GuiManager.Instance.FindUi(UiId.LiveTitleSceneMainUi) as LiveTitleSceneMainUi;
				//if (titleUi != null)
				//	titleUi.ShowDeveloperFeatures();
			}
		}

		OnDrag(go, delta);
	}
	void HandleHover(GameObject go, bool state)
	{
		//FrDebug.Log("HandleHover : " + ((go == null) ? "null " : (go.name + " state:")) + state);
	}
	void HandleDragOver(GameObject go, GameObject obj)
	{
		//FrDebug.Log("HandleDragOver : " + ((go == null) ? "null " : go.name) + " Obj : " + (obj==null? "null" : obj.name));
	}

	//public void _SetSPOPList(List<SPOP> spopList)
	//{
	//	_spopList = spopList;
	//}

	//void _HandleSPOPList()
	//{
	//	for (int i = 0; i < _spopList.Count; i++)
	//	{
	//		SPOP spop = _spopList[i];
	//		SPOPLoadUi loadUi = spop as SPOPLoadUi;
	//		if (loadUi != null)
	//		{
	//			if (loadUi.type == UiCtrlType.Popup)
	//				GuiManager.Instance.ShowPopup(loadUi.uiId, loadUi.uiParam, loadUi.uiPush);
	//			else
	//				GuiManager.Instance.LoadMainUi(loadUi.uiId, loadUi.uiParam, loadUi.uiPush);
	//			continue;
	//		}
	//	}
	//}

	protected virtual bool OnEscapeKey()
	{
		return false;
	}

	public bool HandleEscapeKey()
	{
		if (_sceneLoadingState != SceneLoadingState.PostInited)
			return true;

		return OnEscapeKey();
	}

	// button 사용을 필터링
	public virtual bool CanButtonClick(UiCtrl uiCtrl, UISmartButton button)
	{
		return true;
	}

	AmbientSetting _sceneAmbientOrig = null;
	int _sceneAmbientOverrideRefCnt = 0;
	public void ApplySceneAmbientSetting(AmbientSetting newAmbient)
	{
		if (_sceneAmbientOrig == null)
		{
			_sceneAmbientOrig = new AmbientSetting();
			_sceneAmbientOrig.CopyFromRenderSettings();
		}
		newAmbient.PasteToRenderSettings();
		_sceneAmbientOverrideRefCnt++;
	}

	public void RestoreSceneAmbientSetting(SceneId sceneIdOnApplySceneAmbient)
	{
		if (_sceneId != sceneIdOnApplySceneAmbient) // 다른씬에서 Apply되었던 동작에 대한 Restore라서 무시
			return;

		if (_sceneAmbientOverrideRefCnt > 0)
			_sceneAmbientOverrideRefCnt--;

		if (_sceneAmbientOverrideRefCnt == 0)
		{
			if (_sceneAmbientOrig == null)
			{
				FrDebug.Assert(false, "_sceneAmbientOrig Not Exist.");
				return;
			}
			_sceneAmbientOrig.PasteToRenderSettings();
		}
	}

	public void WillDestroy()
	{
		_sceneLoadingState = SceneLoadingState.WillDestroy;
	}
	

	protected virtual bool IsReadyForTutorial()
	{
		return true;
	}

	public static bool IsSceneReadyForTutorial(SceneId sceneId)
	{
		SceneManager sceneMgr = SceneManager.Instance;
		if (sceneMgr == null)
			return false;
		if (sceneMgr._sceneId != sceneId)
			return false;
		if (!sceneMgr.IsPostInitDone())
			return false;

		return sceneMgr.IsReadyForTutorial();
	}

	public virtual bool WantTimePause()
	{
		return false;
	}

	public static void NotifySceneMainUiPushed(SceneId sceneId, bool pushed)
	{
		if (Instance != null && Instance._sceneId == sceneId)
			Instance.OnSceneMainUiPushed(pushed);
	}
	
	public void _HideOrRestoreWorldCamera(bool doHide, WorldCameraHideReason reason)
	{
		if (_worldCamHideRefCnts == null)
		{
			_worldCamHideRefCnts = new int[(int)WorldCameraHideReason._NumOfTypes];
			_worldCamHideRefCnts.Fill(0);
		}

		if (doHide)
		{
			_worldCamHideRefCnts[(int)reason]++;
			// RefCnt 디버깅
			//Debug.Log("[" + this.name + "] WorldCam++: " + _worldCamHideRefCnts[0] + ", " + _worldCamHideRefCnts[1] + ", " + _worldCamHideRefCnts[2]);
		}
		else
		{
			_worldCamHideRefCnts[(int)reason]--;
			// RefCnt 디버깅
			//Debug.Log("[" + this.name + "] WorldCam--: " + _worldCamHideRefCnts[0] + ", " + _worldCamHideRefCnts[1] + ", " + _worldCamHideRefCnts[2]);
		}

		// 모든 RefCnt가 0일때만 카메라를 켠다.
		if (_worldCamHideRefCnts.CountIf(x => x > 0) == 0)
		{
			Camera worldCam = MainFrame.Instance.GetWorldCamera();
			if (worldCam != null)
				worldCam.gameObject.SetActive(true);
		}
		else
		{
			Camera worldCam = MainFrame.Instance.GetWorldCamera();
			if (worldCam != null)
				worldCam.gameObject.SetActive(false);
		}
	}

}

