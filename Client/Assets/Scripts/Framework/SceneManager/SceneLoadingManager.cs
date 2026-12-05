#define USE_RANDOM_IDX
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public enum ScenePush
{
	None,
	Push,
	Pop,
}

public class SceneLoadingManager : MonoBehaviour
{

	static SceneLoadingManager _instance = null;
	LoadingUi _loadingSceneUi = null;
#if !USE_RANDOM_IDX
	static int _rotationIdx = -1;
#endif
	SceneId _prevSceneId = SceneId.None;

	string _prevSceneName = null;
	string _sceneNameToLoad = null;
	
	public SceneParam _sceneParamToLoad = null;
	public SceneContext _currSceneContext;
	CallbackType _onLoadingComplete;

	public static bool needApplyLanguageForStaticUis = false;

	//--StageId _prevBattleSceneStageId = StageId.Invalid; // 이전씬이 BattleScene이였다면 StageId를 저장해 둔다.

	enum State
	{
		None,
		CloseCurrScene,
		MakeEmptyScene,
		WaitOldSceneClose,
		WaitUnloadUnusedAssets,
		StartAsync,
		OnSyncLoading,
		Finalize,
		ShowErrorAndQuitApp,
	}
	State _state = State.None;

	AsyncOperation _async = null;


	[System.Serializable]
	public struct SceneContext // public and Serialize: debug용도
	{
		public SceneId sceneId;
		public string sceneName;
		public SceneParam sceneParam;
		public SceneContext(SceneId sceneId = SceneId.None) { this.sceneId = sceneId; sceneName = null; sceneParam = null; }
	}

	public List<SceneContext> _sceneStack = new List<SceneContext>(); // public: debug용도
	//CallbackType _onMainUiLoadComplate;

	//--List<SPOP> _spopList = null;

	public bool _isPoping = false;

	public static SceneLoadingManager Instance
	{
		get
		{
			if (null == _instance)
			{
				//GameObject go = null;
				//if (MainFrame.Instance == null)
				//{
				//	go = new GameObject(typeof(SceneLoadingManager).Name);
				//}
				//else
				//	go = MainFrame.Instance.gameObject;

				//_instance = go.AddComponent<SceneLoadingManager>();

				_instance = MainFrame.Instance.gameObject.AddComponent<SceneLoadingManager>();
			}
			return _instance;
		}
	}

	void Awake()
	{
		_currSceneContext.sceneName = SceneLoadingManager.GetLoadedSceneName();
		_currSceneContext.sceneId = _ResolveSceneId(_currSceneContext.sceneName);
		_currSceneContext.sceneParam = null;
	}

	void Start ()
	{
	
	}

	AsyncOperation _unloadAsync;

	void Update ()
	{
		switch (_state)
		{
			case State.CloseCurrScene:
				if(SceneManager.Instance != null)
					SceneManager.Instance.WillDestroy();
				_ShowLoadingUI();
				if(SceneManager.Instance != null)
					GuiManager.Instance.CloseUi(GuiManager.Instance.GetCurrMainUi());
				_ClearMiscObjects();

				if (SceneManager.Instance != null)
					SceneManager.Instance.Destroy();
				_state = State.MakeEmptyScene;
				GuiManager.Instance._LockUserInput(UserInputLockReason.SceneLoading, true);
				break;

			case State.MakeEmptyScene:
				//_ShowLoadingUI();

				ObsoleteUtil.Application_LoadLevel(SceneNames.EmptyScene);

				//if (!UnityEngine.SceneManagement.SceneManager.UnloadScene(_prevSceneName))
				//	FrDebug.Error("Failed to Unload Scene: " + _prevSceneName);
				
				SfxScreenFader.GetInstance(GuiLayer.Undefined).StartFade(0, 0, null);
				_state = State.WaitOldSceneClose;
				break;
			case State.WaitOldSceneClose:
				// 이전 SceneManager가 종료되길 기다린다.
				if (SceneManager.Instance == null)
				{
					_loadingSceneUi.SetProgress(0.05f);

					if (AssetBundleLoadModule.Instance != null)
						AssetBundleLoadModule.Instance.OnSceneUnloaded();

					_unloadAsync = Resources.UnloadUnusedAssets();
					_state = State.WaitUnloadUnusedAssets;
				}
				break;
			case State.WaitUnloadUnusedAssets:
				// UnloadUnusedAsset이 완료되길 기다린다.

				if (_loadingSceneUi != null && _unloadAsync != null)
					_loadingSceneUi.SetProgress(Mathf.Max(0.05f, 0.5f * _unloadAsync.progress));

				if (_unloadAsync == null || _unloadAsync.isDone)
				{
					_unloadAsync = null;

					// 언어교체후 타이틀씬으로의 전환시 항상 떠 있는 UI들을 직접 Refresh를 호출해 언어를 교체해 주는 부분
					if (needApplyLanguageForStaticUis)
					{
						needApplyLanguageForStaticUis = false;
						_ApplyLanguageForStaticUis();
					}

					System.GC.Collect();
					
					FileLogger.FlushAllFileLoggers();

					_state = State.StartAsync;
				}
				break;
			case State.StartAsync:
				_async = _LoadSceneAsync(_sceneNameToLoad);
                if (_async == null)
                {
                    FrDebug.Error("Cannot load scene: " + _sceneNameToLoad);
					GuiManager.Instance.ShowSystemMsgBox(I18N.Translate("에러"), I18N.Translate("리소스_로드_불가") + _sceneNameToLoad).SetResultCb(delegate(UiResult uiResult)
					{
						MainFrame.Instance.QuitApplication();
					});
                    break;
                }
				_state = State.OnSyncLoading;
				break;

			case State.OnSyncLoading:
				if(_loadingSceneUi != null)
					_loadingSceneUi.SetProgress(Mathf.Max(0.05f, 0.5f + 0.5f * _async.progress));
				if (_async.isDone)
					_state = State.Finalize;
				break;

			case State.Finalize:
				AssetBundleLoadModule.Instance.OnSceneLoadComplete(_sceneNameToLoad);
				//ObsoleteUtil.FinalizeLevelAsync(_sceneNameToLoad); 

				//FrDebug.Log("SceneLoadingManager - Finalize");

				// SceneManager에서의 LoadingProgress가 1이 될때까지 기다린다.
				if (SceneManager.Instance==null || SceneManager.Instance.GetLoadingProgress() == 1)
				{
					//FrDebug.Log("SceneLoadingManager - Call 'DoPostInit'");
					if(SceneManager.Instance != null)
						SceneManager.Instance._DoPostInit();

					GuiManager.Instance._UnlockUserInput(UserInputLockReason.SceneLoading, true);
					//--HomeEventBroker.Instance.OnAfterSceneLoad();
					
					_HideLoadingUI();
					_async = null;
					_state = State.None;
					_isPoping = false;
					//--if(_spopList != null)
					//--	_spopList.Clear();

					if (_onLoadingComplete != null)
						_onLoadingComplete();

					_onLoadingComplete = null;
					//_onMainUiLoadComplate = null;
					//IContentsLockManager_.Instance.KnockLockerRoom();
				}
				break;
		}
		
	}


	public void LoadScene(string sceneName, SceneParam sceneParam, List<SPOP> spopList = null, ScenePush push = ScenePush.None, CallbackType onComplete = null)
	{
		FrDebug.Log("SceneManager.LoadScene() [" + _currSceneContext.sceneName + "] -> [" + sceneName + "]");

        //로딩씬이 있는경우에 대쉬보드 눌리는 경우가 있으므로 숨겨준다.
        if (DashboardUi.Instance != null)
        {
            DashboardUi.Instance.ShowWithLayout(DashboardLayoutType.None, DashboardOpacity.Hide);
        }

		if (_state != State.None)
		{
			FrDebug.Assert(false, I18N.Translate("UI닫힘_경고"));
			return;
		}
		SceneId sceneId = _ResolveSceneId(sceneName);

		// 에디터에서 특정 씬부터 테스트하는 경우 씬 이동시 _sceneNameToLoad는 
		// 첫 씬의 이름을 들고 있지 않기 때문에 GetLoadedSceneName()을 호출하는게 정확하다
		_prevSceneName = GetLoadedSceneName();
		_sceneNameToLoad = sceneName;
		_sceneParamToLoad = sceneParam;

		SceneContext newSceneCtx = new SceneContext();
		newSceneCtx.sceneId = sceneId;
		newSceneCtx.sceneName = sceneName;
		newSceneCtx.sceneParam = sceneParam;

		_state = State.CloseCurrScene;

		SfxScreenFader.GetInstance(GuiLayer.Undefined).StartFade(Color.black, 1, 0, null);

		if (push == ScenePush.None)
		{
			RemoveAllSceneStackContexts();
		}
		else if(push == ScenePush.Push)
		{
			if(_currSceneContext.sceneId != sceneId)
				_PushCurrScene();
		}

		GuiManager.Instance._OnSceneLoadingStart(push);

		//--_prevBattleSceneStageId = _ExtractStageId();

		_prevSceneId = _currSceneContext.sceneId;
		_currSceneContext = newSceneCtx;
		_onLoadingComplete = onComplete;

		//--if (spopList != null)
		//--	_spopList = spopList;

		Update();
	}

	public bool IsLoading()
	{
		return _state == State.None ? false : true;
	}
	public bool IsLoadingSceneResources()
	{
		return _state > State.None && _state < State.Finalize;
	}

	void _ShowLoadingUI()
	{
		_loadingSceneUi = GuiManager.Instance.LoadStaticUi(UiId.LoadingUi) as LoadingUi;
	}

    /*--
	List<LoadingScreenDef> _MakeLoadingScreenList(StageId id)
	{
		var candiDefs = new List<LoadingScreenDef>();

		int lv1b = IPlayerManager_.Instance.GetPlayerData().lv + 1;

		var allDefs = LoadingScreenDB.Inst.GetAllDefs();
		foreach (LoadingScreenDef def in allDefs)
		{
			if (def.minLv <= lv1b && lv1b <= def.maxLv && def.uiType != 2)
			{
				// 컨텐츠에 맞는 컨텐츠 설명 로딩이미지를 보여주기 위하여
				// stageIds가 설정되어 있을 때는 현재 stageId와 일치하는지 확인함
				if ((def.stageIds.Length == 0) ||
					(def.stageIds.Length > 0 && def.stageIds.Exists(id)))
				{
					candiDefs.Add(def);
				}
			}
		}

		FrDebug.Assert(candiDefs.Count > 0, "Not exist loading screen match condition");
		if (candiDefs.Count <= 0)
		{
			candiDefs = allDefs.FindAll(def => def.uiType != 2);
			candiDefs.Sort((LoadingScreenDef a, LoadingScreenDef b) =>
			{
				return a.id.CompareTo(b.id);
			});
		}

		return candiDefs;
	}
    --*/

	void _HideLoadingUI()
	{
        FrResources.Instance.UnloadUnusedAssets();
		GuiManager.Instance.CloseUi(_loadingSceneUi);
	}


	void _TryCallSceneManager()
	{
		if (SceneManager.Instance != null)
		{
			//SceneManager.Instance.prevSceneName = _prevSceneName;
			//SceneManager.Instance._Init();
		}

		//SceneConfig sceneConfig = GameObject.FindFirstObjectByType<SceneConfig>();
		//if (sceneConfig != null)
		//{
		//	SceneManager sceneCtrl = sceneConfig.GetComponent<SceneManager>();

		//	if (sceneCtrl != null)
		//		sceneCtrl._Init();
		//}
	}

	void _ClearMiscObjects()
	{
		//Beacon.ClearBeaconMap();
	}

	public void _OnSceneManagerAwake(SceneManager sceneMgr)
	{
		//_prevSceneId = _currSceneContext.sceneId;
		//_currSceneId = sceneMgr._sceneId;
		//--sceneMgr._SetSPOPList(_spopList);
		//sceneMgr.onMainUiLoadComplete = _onMainUiLoadComplate;
	}

	public SceneId GetCurrSceneId()
	{
		return _currSceneContext.sceneId;
	}

	public SceneId GetPrevSceneId()
	{
		return _prevSceneId;
	}

	public string GetPrevSceneName()
	{
		return _prevSceneName;
	}

	public static string GetLoadedSceneName()
	{
		// Application.loadedLevelName만 가지고 판단할 수 없다.
		// 처음에 로딩한 scene이름만을 들고 있어 LoadLevel에 의해 로딩한 씬이름은 얻을 수 없기 때문이다.
		if (_instance == null)
			return ObsoleteUtil.GetLoadedLevelName();

		if (_instance._sceneNameToLoad == null)
			return ObsoleteUtil.GetLoadedLevelName();
		else
			return _instance._sceneNameToLoad;
	}

	public void RemoveAllSceneStackContexts()
	{
		_sceneStack.Clear();
	}

	public static SceneId _ResolveSceneId(string sceneName)
	{
		if (SceneNames.Title == sceneName)
			return SceneId.TitleScene;
		if (SceneNames.Lobby == sceneName)
			return SceneId.LobbyScene;
        return SceneId.None;
	}

	public SceneId GetLastPushedSceneId()
	{
		if (_sceneStack.Count > 0)
			return _sceneStack[_sceneStack.Count - 1].sceneId;
		return SceneId.None;
	}

	public bool PopScene(List<SPOP> spopList = null, SceneParam sceneParam = null, CallbackType onComplete = null)
	{
		if (MainFrame.isApplicationQuiting)
			return false;

		GuiManager.Instance.CloseStackedUis(_currSceneContext.sceneId);

		if (_sceneStack.Count == 0)
		{
			FrDebug.Error("PopScene() - SceneStack is empty.");
			return false;
		}
		SceneContext ctx = _sceneStack[_sceneStack.Count - 1];
		if (sceneParam != null)
			ctx.sceneParam = sceneParam;

		_sceneStack.RemoveAt(_sceneStack.Count - 1);

		//_onMainUiLoadComplate = onComplete;

		//--if (spopList != null)
		//--	_spopList = spopList;

		if (!MainFrame.isApplicationQuiting)
		{
			_isPoping = true;

			LoadScene(ctx.sceneName, ctx.sceneParam, null, ScenePush.Pop, onComplete);
			return true;
		}
		return false;
	}

	public bool HasSceneToPop()
	{
		return _sceneStack.Count > 0;
	}

	public bool IsSceneToPopNext(SceneId sceneId)
	{
		return _sceneStack.Count > 0 && _sceneStack[0].sceneId == sceneId;
	}

	void _PushCurrScene()
	{
		GuiManager.Instance.PushUi(UiPush.Push);
		_sceneStack.Add(_currSceneContext);
	}

	void _ApplyLanguageForStaticUis()
	{
		if (UIRoot.list != null && UIRoot.list.Count > 0)
		{
			UiCtrl[] uiCtrls = UIRoot.list[0].GetComponentsInChildren<UiCtrl>(true);
			for (int i = 0; i < uiCtrls.Length; i++)
				uiCtrls[i].Refresh();
		}
	}

	// CurrSceneContext에서 StageId를 추출한다 (만약 BattleScene인 경우)
	//StageId _ExtractStageId()
	//{
	//	BattleSceneParam batttleSceneParam = _currSceneContext.sceneParam as BattleSceneParam;
	//	if (batttleSceneParam != null && batttleSceneParam.battleCtx != null)
	//		return batttleSceneParam.battleCtx.stageId;
	//	return StageId.Invalid;
	//}


	public static AsyncOperation _LoadSceneAsync(string name)
	{
		AsyncOperation async = FrResources.Instance.LoadSceneAsync(name);

		if (async != null)
			return async;

		return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(name);
	}

	//public void _OnSceneDestroy(SceneManager sceneMgr)
	//{
	//}

#if UNITY_EDITOR
	public static string GetSceneNameForEditor()
	{
		if (Application.isPlaying)
			return SceneLoadingManager.GetLoadedSceneName();
		else
			return ObsoleteUtil.GetLoadedLevelName();
	}
#endif
}
