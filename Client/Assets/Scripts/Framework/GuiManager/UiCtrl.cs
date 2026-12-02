#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.ComponentModel;

public class UiCtrlT : UiCtrlT<UiParam, UiResult>
{
}

public class UiCtrlT<TParamType> : UiCtrlT<TParamType, UiResult>
	where TParamType : UiParam
{
}

public class UiCtrlT<TParamType, TResultType> : UiCtrl
	where TParamType : UiParam
	where TResultType : UiResult
{
	//[NonSerialized] public Type _resultType;
	public TParamType _uiParam { get; protected set; }
	TResultType _uiResult { get { if (_uiResultInternal == null) _uiResultInternal = _CreateDefaultResult(); return _uiResultInternal as TResultType; } set { _uiResultInternal = value; } }

	
	sealed protected override void _RelayUiParam()
	{
		_uiParam = _uiParamBase as TParamType;
		if(!(_uiParamBase == null || _uiParam != null))
			FrDebug.Assert(false, @"UiCtrl [" + name + @"] 전달된 uiParam의 타입이 " + typeof(TParamType).Name + @"과 다릅니다.");
	}
	sealed public override Type GetResultType() { return typeof(TResultType); }
}

public class UiCtrl : UiCtrlBase, ISetResultCb
{
	public virtual UiDef UiDef { get; set; }
	public virtual string ResourcePath { get; set; }

	public UiResult uiResult { get { if (_uiResultInternal == null) _uiResultInternal = _CreateDefaultResult(); return _uiResultInternal; } }

	[HideInInspector]
	public bool _isRootUi = false;

	[HideInInspector]
	public bool _isMainUi = true;

	[HideInInspector]
	public bool _isAPKCoreUi = false; // APK에 배포되는 UI인가. CoreUI이면 UIAtlas대신 CoreUiAtlas를 사용해야 한다.

	[HideInInspector]
	public bool _useCache = false;

	[HideInInspector]
	public UiStackFrame _stackCtxToPop = null; // Close된 후 Pop시켜야 할 UI들

	static UiCtrl _rootUiCtrl = null;
	static Transform _disabledUisRoot = null;

	[NonSerialized]
	public int _instId = -1;

	[NonSerialized]
	public UiCtrlType _type = UiCtrlType.Child;

	[NonSerialized]
	public UiPush _pushType = UiPush.None;

	[NonSerialized]
	public bool _isDashboardModified = false;

	[NonSerialized]
	protected bool _supressPopupCollider = false;

	//[NonSerialized]
	//public bool _isEventUi = false; // EventUI인가 (군단레벨업UI 등)

	protected bool _refreshOnEnabled = false;

	bool _isEnabled = false;

	public static UiCtrl rootUiCtrl
	{
		get
		{
			if (_rootUiCtrl == null && !Application.isPlaying)
			{
				GameObject go = GameObject.Find(@"UI Root");
				if (go != null)
					_rootUiCtrl = go.GetComponent<UiCtrl>();
			}
			return _rootUiCtrl;
		}
		set
		{
			_rootUiCtrl = value;
		}
	}
	public static Transform disabledUisRoot
	{
		get
		{
			if (_disabledUisRoot == null)
				_disabledUisRoot = rootUiCtrl.transform.Find("DisabledUisRoot");
			return _disabledUisRoot;
		}
		set
		{
			_disabledUisRoot = value;
		}
	}
	public bool hasCached { get; set; }
	public bool isSceneMainUi { get { return _sceneIdForMainUi != SceneId.None; } }

	// Scene의 MainUi인 경우 SceneId가 지정된다.
	public SceneId _sceneIdForMainUi { get; set; }

	//public Camera worldCamera { get; set; }

	private int _refreshFlags = 0;

	public UiParam _uiParamBase { get; private set; }

	[HideInInspector]
	public TouchCloseType _touchCloseType = TouchCloseType.None;

	[HideInInspector]
	public float _canTouchTime = 1;

	[HideInInspector]
	public float _autoCloseTime = 1;

	public enum TouchCloseType
	{
		None,
		UseCollider, // 클릭시, 현재 UI는 닫히지만 백그라운드 UI들은 반응하지 않음.
		TooltipLike, // 클릭시, 닫히는 동시에 백그라운드의 UI들이 클릭에 반응하는 방식
		AutoClose,

	}

	//static Stack<UiCtrl> currentList = new Stack<UiCtrl>();
	//public static UiCtrl current = null;

	//[System.NonSerialized]
	//public UiCallbackType _resultCb;


	//[System.NonSerialized]
	//public UiResult _defaultUiResult;


	public UiState _uiState { get; private set; }
	public int _depthRaised { get; set; }

#if UNITY_EDITOR
	[HideInInspector] public string _guid;
#endif

	protected UiResult _uiResultInternal = null;

	float _initializedTime;
	//protected bool _isFirstInit = true; //임시
	bool _isCreated = false;
	//bool _isOnInit = false; // OnInit()가 진행중인지 여부
	//public delegate void OnUiEnabled(bool enabled);
	//public delegate void OnUiStateChanged(UiState newState);

	public Action<UiCtrl, bool> _onUiEnabled = delegate (UiCtrl ui, bool state) { GameEvents.onUiEnabled(ui, state); };
	public Action<UiCtrl, UiState> _onUiStateChanged = delegate (UiCtrl ui, UiState newState) { GameEvents.onUiStateChanged(ui, newState); };

	[HideInInspector]
	public bool _dontPopUiOrScene = false;

	bool _anchorsUpdated = false;

	// 승계받은 DashboardModification. 
	// MainUi, PopupUi이면서 OnModifyDashboard를 override하지 않는 ui라면 이전 StackFrame의 것을 승계받는다.
	// 이값은 ui 'pop'동작시 dashboard를 복구하는데 쓰이며, 이 장치가 없는 경우 'OnModifyDashboard를 override하지 않는 ui는 
	// 'pop'동작시 방금닫았던 상위UI의 대쉬보드상태가 그대로 유지되어버리는 부작용이 발생한다.
	DashboardModification _inheritedDashboardMod = null;
	bool _inheritedDashboardEnabling = true;

	// _inheritedDashboardMod에 상위스택UI의 mod를 승계받기 위해, 가장 최근의 mod를 항상 저장해 놓는 전역 멤버.
	static DashboardModification _recentDashboardModification = null;

	static readonly List<UiCtrl> _dummyEmptyUis = new List<UiCtrl>();

	// GuiManager에 의해 로드되지 않고 편집창에 열어놓는 UI인 경우에 테스트를 위해 호출됨.
	protected virtual void OnTest()
	{
	}

	protected virtual void OnCreate()
	{
	}

	protected virtual void OnReuse()
	{
	}

	protected virtual void OnInit()
	{
	}
	protected virtual void OnClose()
	{
	}
	protected virtual void OnUpdate()
	{
	}
	protected virtual void OnLazyUpdate(LazyUpdateType lazyType)
	{
	}
	protected virtual void OnEnableUI()
	{
	}
	protected virtual void OnDisableUI()
	{
	}
	protected virtual void OnEnterForeground()
	{
	}
	protected virtual void OnExitForeground()
	{
	}

	// 동기 또는 비동기 Refresh신호시 추가로 Refresh할 Ui목록을 제공하기 위해 override한다.
	// Page의 내부에 또 Page가 있는 경우, 내부의 모든 페이지를 연쇄적으로 비동기 갱신할 목적으로 쓰인다.
	protected virtual List<UiCtrl> BuildRefreshListenerUis()
	{
		return _dummyEmptyUis;
	}

	protected virtual void OnRefresh(int flags)
	{
		//if (_isOnInit)
		//{
		//	FrDebug.Error("재귀호출 발생. OnRefresh()를 오버라이드하여 구현해야 합니다.");
		//	Debug.Break();
		//	return;
		//}
		//OnInit();
	}

	protected virtual void OnDepthRaised(int depthOffset)
	{
	}

	protected virtual DashboardModification OnModifyDashboard()
	{
		return null;
	}

	protected virtual bool OnEscapeKey()
	{
		if (_childUiCtrls != null)
		{
			for (int i = 0; i < _childUiCtrls.Count; i++)
			{
				UiCtrlBase childUi = _childUiCtrls[i];
				if (childUi != null && childUi.isActiveAndEnabled)
					if (childUi.HandleEscapeKey())
						return true;
			}
		}

		// 팝업UI인 경우 Escape키에 대한 기본 동작은 'Cancel 또는 Close버튼이 있는 경우 닫는다' 이다.
		if (_type == UiCtrlType.Popup)
		{
			// 'Cancel'버튼이 있는 팝업UI는 EscapeKey에 의해 닫힌다
			UISmartButton[] buttons = GetComponentsInChildren<UISmartButton>();
			//if (buttons.Length == 0)
			//	Close();
			for (int i = 0; i < buttons.Length; i++)
			{
				if (buttons[i]._btId == ButtonId.Cancel || buttons[i]._btId == ButtonId.Close)
				{
					Close();
					return true;
				}
			}
			if (_touchCloseType == TouchCloseType.TooltipLike)
			{
				Close();
				// Dashboard백버튼일 땐 이후 Escape계속 처리. 디바이스 백버튼일 땐 Tooltip만 닫히게.
				if (MainFrame.isEscapingByDashboardBackButton)
					return false;
				else
					return true;
			}
			// Cancel, Close버튼이 없으면 Escape키로 닫아져선 안된다.
			MainFrame.showQuitAppMsgBoxByEscapeKey = true;
			return true;
		}

		// 메인 UI인 경우 기본 동작은 스택된 UI가 존재한다면 '닫는다'이며, 존재하지 않는다면 처리하지 않는다.
		if (_type == UiCtrlType.Main)
		{
			bool isSceneMainUi = false;
			SceneManager sceneMgr = SceneManager.Instance;
			if (sceneMgr != null && sceneMgr._mainUiId == _uiId)
				isSceneMainUi = true;

			if (!isSceneMainUi && GuiManager.Instance.HasStackedUi())
			{
				Close();
				return true;
			}
		}

		return false;
	}

	public virtual bool OnF5Key()
	{
		return false;
	}

	public virtual void OnNotifyTutorial()
	{

	}

    /*--    
	/// <summary>
	/// 튜토리얼 버튼홀 포커싱을 위한 버튼 검색. 최상단 UI에서만 검색한다. 서브 클래스에서 각각 다른 구현이 필요할 수 있다.
	/// </summary>
	/// <param name="findType">찾는 유형</param>
	/// <param name="id">버튼ID 또는 캐릭터 이름 등등</param>
	/// <param name="retPos">버튼의 월드 포지션을 리턴</param>
	/// <param name="doFocus">ListView인 경우 포커싱을 위해 스크롤을 시도할 것인가</param>
	/// <returns>검색 성공시 true</returns>
	public virtual bool FindButtonForTutorial(ButtonFindParam param)
	{
		if (param.findType == ButtonFindType.ButtonId)
		{
			UISmartButton bt = FindButton(param.id, false);
			if (bt != null)
			{
				param.SetResult(bt);
				return true;
			}
		}
		else if (param.findType == ButtonFindType.UIWidget)
		{
			UIWidget w = FindUIWidget(param.id, false);
			if (w != null)
			{
				param.SetResult(w);
				return true;
			}
		}
		return false;
	}
    --*/

	protected virtual void _RelayUiParam() { }
	public virtual Type GetResultType() { return typeof(UiResult); }

	protected virtual void Awake()
	{
		if (_isRootUi)
			UiCtrl._rootUiCtrl = this;

		if(!_isCreated)
			_Create();
	}

	void _Create()
	{
		if (_isCreated)
		{
			FrDebug.Error("UiCtrl('" + name + "') has already created.");
			return;
		}
		bool isParent = name[name.Length - 1] == ')' && name.EndsWith(@"(Clone)");
		if (isParent)
		{
			if (!gameObject.activeInHierarchy)
			{
				UiCtrl[] childs = transform.GetComponentsInChildren<UiCtrl>(true);
				for (int i = 0; i < childs.Length; i++)
				{
					_AddChild(childs[i]);
					childs[i]._isCreated = true;
				}
			}
		}
		else
		{
			UiCtrl parentUi = NGUITools.FindInParents<UiCtrl>(transform.parent);
			if (parentUi != null)
				parentUi._AddChild(this);
		}

		OnCreate();
		// Instantiate되지 않는 UiCtrl은 직접 초기화한다.
		//bool isInstantiated = name[name.Length - 1] == ')' && name.EndsWith("(Clone)");
		//if (!isInstantiated)
		//	_Init();

		_isCreated = true;
	}

	protected virtual void OnDestroy()
	{
		if (_uiState != UiState.WillDestroy) // 직접 Close하지 않은 경우 스스로 Destroy
		{
			_OnWillDestroy();
		}
	}

	/*protected virtual */
	void OnEnable()
	{
		if (_uiState >= UiState.Inited && _uiState < UiState.WillDestroy)
		{
			OnEnableUI();
			_isEnabled = true;

			if(_refreshOnEnabled)
				_refreshFlags = Flags32.All;

			if (_type == UiCtrlType.Main || _type == UiCtrlType.Popup)
				_TryChangeDashboardLayout(GuiManager.Instance.isEnablingUiByPopping);

			//Refresh(false);

			_onUiEnabled(this, true);
#if GAMEVIL			
			if (_uiId != UiId.Invalid)
			{
				//FrDebug.Log("<color=yellow>Ui Activate :" + _uiId + "</color>");
				if(GAManager.Instance != null)
					GAManager.Instance.LogScreen_EnableUI(_uiId);
			}
#endif			
		}
	}
	/*protected virtual */
	void OnDisable()
	{
		if (_isEnabled)
		{
			_isEnabled = false;
			OnDisableUI();
			
			_onUiEnabled(this, false);
#if GAMEVIL			
			if (_uiId != UiId.Invalid)
			{
				//FrDebug.Log("<color=yellow>Ui Activate :" + _uiId + "</color>");
				if(GAManager.Instance != null)
					GAManager.Instance.LogScreen_DisableUI(_uiId);
			}
#endif			
		}
	}

	sealed public override void _Init()
	{
		ExceptionUtil.Throw(_uiState < UiState.Inited, @"UiCtrl(" + name + @") has already initialized.");

		if (!_isCreated)
			_Create();

		_ChangeUiState(UiState.Inited);

		_initializedTime = Time.unscaledTime;

		_RelayUiParam();

#if UNITY_EDITOR
		// GuiManager에 의해 로드되지 않고 편집창에 열어놓는 UI인 경우 테스트 코드를 실행
		if (_instId == -1)
		{
			// 단, 다른 UI에 포함되어 있지 않은 최상단 UI어야 한다.
			UiCtrl parentUiCtrl = NGUITools.FindInParents<UiCtrl>(transform.parent);
			if (parentUiCtrl == null || (parentUiCtrl != null && parentUiCtrl._isRootUi))
			{
				ResolutionManager.Instance.DoUpdate();

				OnTest();
			}

			// 씬에 포함시켜 실행하는 테스트인 경우라면 UiPush동작 등을 위해 currMainUi로 등록해 준다.
			if (parentUiCtrl != null && parentUiCtrl._isRootUi && GuiManager.Instance.GetCurrMainUi() == null)
			{
				GuiManager.Instance._SetAsMainUi(this);
			}
		}
#endif

		if (_type == UiCtrlType.Popup && _touchCloseType == TouchCloseType.TooltipLike)
			UICamera.onPress += _OnPressTooltipLike;

		//_isOnInit = true;
		if (_uiId != UiId.Invalid)
		{
			FrDebug.Log("<color=blue>Ui Activate :" + _uiId + "</color>");
#if GAMEVIL			
			if(GAManager.Instance != null)
				GAManager.Instance.LogScreen_EnableUI(_uiId);
#endif
		}
	
		OnInit();
		
		//_isOnInit = false;

		//_isFirstInit = false;

		if (_childUiCtrls == null)
			_childUiCtrls = new List<UiCtrlBase>();

		int numChilds = _childUiCtrls.Count; // iterating중 추가,삭제가 발생할 우려.
		for (int i=0; i< numChilds; i++)
		{
			var childUi = _childUiCtrls[i];
			if(((UiCtrl)childUi)._uiState == UiState.None)
				childUi._Init();
		}

		// OnInit()에서 refreshFlag를 지정한 경우 Refresh()를 실행.
		TryRefresh();

		if (isActiveAndEnabled)
		{
			OnEnableUI();
			_isEnabled = true;

			if (_type == UiCtrlType.Main || _type == UiCtrlType.Popup)
				_TryChangeDashboardLayout();
		}


		if (_uiParamBase != null && _uiParamBase.onLoadCompleted != null)
		{
			_uiParamBase.onLoadCompleted(this);
		}

		// OnEnableUI()에서 ui를 disable시켰을 가능성이 있으므로 한번 체크한 뒤 notify한다.
		if(isActiveAndEnabled)
			_onUiEnabled(this, true);

		GameEvents.OnLazyUpdate -= _OnLazyUpdate;
		GameEvents.OnLazyUpdate += _OnLazyUpdate;
	}

	protected virtual void Start()
	{
#if UNITY_EDITOR
		if (_instId == -1 && _uiState == UiState.None)
		{
			// 팝업인가?
			var panel = GetComponent<UIPanel>();
			if (panel && panel.depth >= (int)GuiLayer.PopupUi)
				this._type = UiCtrlType.Popup;
		}
#endif

		// 팝업UI의 배경 터치를 막기 위한 BoxCollider.
		_AttachBoxColliderForPopupUi();
		
		// GuiManager에 의해 로드되지 않고 다른 UI에 포함되어 있거나, 씬에 이미 포함돼 있는 경우  스스로 Init한다.
		if (_instId == -1 && _uiState == UiState.None)
		{
			//if(!_isRootUi)
			//	FrDebug.Warning("UiCtrl이 초기화되어 있지 않습니다. Start() 이전에 초기화되어 있어야 합니다. name: " + name);

			_Init();
#if UNITY_EDITOR
			// 씬에 포함시켜 실행하는 테스트인 경우라면 UiPush동작 등을 위해 currMainUi로 등록해 준다.
			UiCtrl parentUiCtrl = NGUITools.FindInParents<UiCtrl>(transform.parent);
			if (parentUiCtrl != null && parentUiCtrl._isRootUi && GuiManager.Instance.GetCurrMainUi() == null)
				GuiManager.Instance._SetAsMainUi(this);
#endif
		}
	}


	protected virtual void Update()
	{
		//#if UNITY_EDITOR
		//		// 편집을 위해 드래그한 경우를 판단하여 DummyRoot밑으로 옮긴다.
		//		if (NGUITools.FindInParents<UIRoot>(gameObject) == null && NGUITools.FindInParents<DummyUIRoot>(gameObject) == null)
		//		{
		//			MainframeUtil.MoveToDummyRoot(this);
		//			_Init();
		//		}
		//#endif
		if (_uiState == UiState.WillDestroy)
			return;

		TryRefresh();

		OnUpdate();
		
		if (_type == UiCtrlType.Popup)
		{
			//if (_touchCloseType == TouchCloseType.TooltipLike)
			//{
			//	if (Input.touchCount > 0 || Input.anyKeyDown)
			//	{
			//		bool isButtonTouching = UICamera.currentTouch != null && FrUtil.IsAncestor(UICamera.currentTouch.current, gameObject);
			//		if (!isButtonTouching)
			//		{
			//			FrDebug.Log("Close by touch.");
			//			Close();
			//		}
			//	}
			//}
			if (_touchCloseType == TouchCloseType.AutoClose)
			{
				if (Time.unscaledTime - _initializedTime > _autoCloseTime)
					Close();
			}
		}

	}

	void _OnLazyUpdate(LazyUpdateType type)
	{
		OnLazyUpdate(type);
	}

	void LateUpdate()
	{
		TryRefresh();
	}

#if UNITY_EDITOR
	//void OnValidate()
	//{
		//FrDebug.Log("OnValidate: " + name + "(" + gameObject.GetInstanceID() + ")");
		// 편집을 위해 드래그한 경우를 판단하여 DummyRoot밑으로 옮긴다.
		//gameObject.
		//if (NGUITools.FindInParents<UIRoot>(gameObject) == null/* && NGUITools.FindInParents<DummyUIRoot>(gameObject) == null*/)
		//{
		//	FrDebug.Log("Move to UIRoot: " + name);
		//	MainframeUtil.MoveToDummyRoot(this);
		//}
	//}
#endif

	public override void _Deactivate()
	{
		if (this == null)
		{
			FrDebug.Assert(false);
			return;
		}

		//Reset();
		if (gameObject == null)
		{
			FrDebug.Assert(false);
			return;
		}

		NGUITools.SetActive(gameObject, false);
	}

	public override void _OnWillDestroy()
	{
		GameEvents.OnLazyUpdate -= _OnLazyUpdate;

		if (_type == UiCtrlType.Popup  && _touchCloseType == TouchCloseType.TooltipLike)
			UICamera.onPress -= _OnPressTooltipLike;

		bool notInited = (_uiState == UiState.None);

		_ChangeUiState(UiState.WillDestroy);


		_CloseChildren();

		// OnClose를 호출하되, 초기화를 거치치 않는 경우라면 건너뛴다.
		if (!notInited)
		{
			OnClose();
			if(_uiId != UiId.Invalid)
				FrDebug.Log("<color=blue>Ui Close :" + _uiId + "</color>");
		}
		_ClearParent();
	}

	public void _EnterForeground()
	{
		OnEnterForeground();
	}
	public void _ExitForeground()
	{
		OnExitForeground();
	}

	public override void Close(UiResult result = null)
	{
		if (result != null)
			_uiResultInternal = result;
		//if (result == null)
		//	result = (_defaultUiResult == null) ? _staticDefaultUiResult : _defaultUiResult;

		GuiManager.Instance.CloseUi(this, _uiResultInternal);
	}

	void OnClick()
	{
		if (_type == UiCtrlType.Popup
			&& (_touchCloseType == TouchCloseType.UseCollider || _touchCloseType == TouchCloseType.UseCollider) && (Time.unscaledTime - _initializedTime > _canTouchTime))
		{
			SoundManager.Instance.PlaySoundId(UISmartButton.DefaultButtonSoundId);
			Close();
		}
	}

	void _CloseChildren()
	{
		if (_childUiCtrls == null || _childUiCtrls.Count == 0)
			return;

		for (int i = _childUiCtrls.Count - 1; i >= 0; --i)
		{
			UiCtrlBase ui = _childUiCtrls[i] as UiCtrlBase;
			if (ui != null && GuiManager.Instance != null) GuiManager.Instance.CloseUi(ui);
		}
	}

	sealed public override bool HandleEscapeKey()
	{
		return OnEscapeKey();
	}

	public void SetResultCb<T>(UiCallbackType<T> cb)
	{
		_resultCbD = cb;
		if (_resultCbD == null)
			return;

		ExceptionUtil.Throw(typeof(T).IsAssignableFrom(GetResultType()), @"SetResultCb() - 콜백타입이 일치하지 않습니다. '" + this.GetType().ToString() + @"'의 ResultType은 '" + GetResultType() + @"'또는 Base class이여야 합니다.");
	}
	public void SetResultCb(Delegate del)
	{
		_resultCbD = del;

		if (del.Method.GetParameters().Length == 0 || !del.Method.GetParameters()[0].ParameterType.IsAssignableFrom(GetResultType()))
			ExceptionUtil.Throw(@"SetResultCb() - 콜백타입이 일치하지 않습니다. '" + this.GetType().ToString() + @"'의 ResultType은 '" + GetResultType() + @"'이거나 BaseClass이어야 합니다.");
	}

	public void SetNeedRefresh(int flags = Flags32.All)
	{
		_refreshFlags |= flags;

		List<UiCtrl> refreshListeners = BuildRefreshListenerUis();
		foreach (UiCtrl ui in refreshListeners)
			ui.SetNeedRefresh(flags);
	}

	// 강제로 OnRefresh를 호출한다. refreshFlag는 리셋된다.
	public void Refresh(int flags = Flags32.All)
	{
		if (_uiState < UiState.WillDestroy)
		{
			//FrDebug.Log("OnRefresh : " + name);
			_OnRefresh(flags);
			_refreshFlags &= ~flags;

			List<UiCtrl> refreshListeners = BuildRefreshListenerUis();
			foreach (UiCtrl ui in refreshListeners)
				ui.Refresh(flags);
		}
	}

	// refreshFlag가 있는 경우 UI를 Refresh한다.
	public void TryRefresh()
	{
		if (_refreshFlags != 0)
		{
			//FrDebug.Log("OnRefresh : " + name);
			_OnRefresh(_refreshFlags);
		}
		_refreshFlags = 0;
	}

#if UNITY_EDITOR
	int _prevRefreshFrame = -1;
	int _refreshDupCallCnt = 0;
	int _prevRefreshFlags = 0;
#endif
	void _OnRefresh(int flags)
	{
#if UNITY_EDITOR
		if (_prevRefreshFrame == Time.frameCount && _prevRefreshFlags == flags)
		{
			_refreshDupCallCnt++;
			Debug.Log("<color=orange>[" + this.name + "] 같은 TimeFrame내에서 Refresh가 " + _refreshDupCallCnt + "회 중복 호출되었습니다.</color>");
		}
		else
		{
			_prevRefreshFrame = Time.frameCount;
			_prevRefreshFlags = flags;
			_refreshDupCallCnt = 0;
		}
#endif
		OnRefresh(flags);
	}

	public void SetUiParam(UiParam uiParam)
	{
		_uiParamBase = uiParam;
		_RelayUiParam();
	}

	public virtual bool CanButtonClick(UISmartButton button)
	{
		if (SceneManager.Instance != null)
			if (!SceneManager.Instance.CanButtonClick(this, button))
				return false;

		return true;
	}

	void _ChangeUiState(UiState state)
	{
		FrDebug.Assert(_uiState != state);
		_uiState = state;

		_onUiStateChanged(this, state);
	}

	//void _SetCurrent()
	//{
	//	if (UiCtrl.current != null)
	//		UiCtrl.currentList.Push(UiCtrl.current);
	//	UiCtrl.current = this;
	//}
	//void _ClearCurrent()
	//{
	//	FrDebug.Assert(UiCtrl.current == this);
	//	UiCtrl.current = null;

	//	if (UiCtrl.currentList.Count > 0)
	//		UiCtrl.current = UiCtrl.currentList.Pop();
	//}

	
	/// <summary>
	/// RefreshFlags Bit테스트를 위한 유틸리티
	/// </summary>
	/// <typeparam name="T">int 또는 bit flag용도의 enum 타입</typeparam>
	public static bool MatchFlags<T>(int refreshFlags, T userFlags)
	{
		return (refreshFlags & userFlags.GetHashCode()) != 0; // 'refreshFlags & (int)userFlags'와 같은 동작
	}

	void _OnPressTooltipLike(GameObject go, bool state)
	{
		FrDebug.Assert(_touchCloseType == TouchCloseType.TooltipLike);

		if (_CanCloseAsTooltipUi(go))
			Close();
	}

	/// <summary>
	/// 툴팁 UI가 닫히는 조건을 테스트. 일반적으로 툴팁UI는 Press이벤트시 닫혀야 한다.
	/// </summary>
	protected bool _CanCloseAsTooltipUi(GameObject hitGo)
	{
		// 만약 이 패널보다 상단에 있는 다른 패널상의 위젯이 클릭된 경우라면 닫으면 안된다(메시지 박스, 툴팁위에 아이템 상세창 등등)
		if (hitGo.layer == Layers.UI || hitGo.layer == Layers.UI3D)
		{
			if (GetComponent<UIPanel>() != null)
			{
				int thisUiMaxDepth = _CalcMaxPanelDepth();
	
				UIPanel clickedPanel = hitGo.GetComponent<UIPanel>();
				if (clickedPanel == null)
				{
					UIWidget widget = hitGo.GetComponent<UIWidget>();
					if (widget != null)
						clickedPanel = widget.panel;
				}
				if (clickedPanel != null && clickedPanel.depth > thisUiMaxDepth)
					return false;
			}
		}

		// 이 UI내부의 위젯(버튼 등)이 클릭되었으면 닫히면 안된다.
		if (UICamera.currentTouch != null && FrUtil.IsAncestor(UICamera.currentTouch.current, this.gameObject))
			return false;

		return true;
	}

	protected UiResult _CreateDefaultResult()
	{
		if (GetResultType() == typeof(UiResult))
			return new UiResult();
		else
			return System.Activator.CreateInstance(GetResultType()) as UiResult;
			//return _resultType.GetConstructor(new System.Type[] { }).Invoke(new object[] { }) as UiResult;
	}

	int _CalcMaxPanelDepth()
	{
		int maxDepth = 0;
		UIPanel[] panels = GetComponentsInChildren<UIPanel>();
		for (int i = 0; i < panels.Length; i++)
			if (panels[i].depth > maxDepth)
				maxDepth = panels[i].depth;
		return maxDepth;
	}

	public void UpdateAllAnchors()
	{
		if (!_anchorsUpdated)
		{
			_anchorsUpdated = true;
			// 모든 ResolutionAnchor 업데이트
			gameObject.BroadcastMessage(@"UpdateResolutionAnchor", SendMessageOptions.DontRequireReceiver);
			// 모든 NGUI의 Anchor 업데이트
			gameObject.BroadcastMessage(@"ResetAndUpdateAnchors", SendMessageOptions.DontRequireReceiver);
		}
	}

	public void RefreshUiLabels()
	{
		UILabel[] labels = gameObject.GetComponentsInChildren<UILabel>();
		for (int i = 0; i < labels.Length; i++)
			labels[i].SetDirty();
	}

	public UISmartButton FindButton(string btId, bool includeInactive)
	{
		UISmartButton[] buttons = gameObject.GetComponentsInChildren<UISmartButton>(includeInactive);
		foreach (UISmartButton bt in buttons)
			if (bt._btId == btId)
				return bt;
		return null;
	}
	public UIWidget FindUIWidget(string goName, bool includeInactive)
	{
		UIWidget[] objects = gameObject.GetComponentsInChildren<UIWidget>(includeInactive);
		foreach (UIWidget obj in objects)
			if (obj.name == goName)
				return obj;
		return null;
	}

		public UiCtrl FindChildUi(UiId uiId)
	{
		if (_childUiCtrls != null)
		{
			for (int i = 0; i < _childUiCtrls.Count; i++)
			{
				UiCtrl ui = (UiCtrl)_childUiCtrls[i];
				if (!ui.hasCached && _childUiCtrls[i].uiId == uiId)
					return _childUiCtrls[i] as UiCtrl;
			}
		}
		return null;
	}
	
	void _TryChangeDashboardLayout(bool byUiPopping = false)
	{
		if (DashboardUi.Instance != null)
		{
			DashboardModification mod = OnModifyDashboard();
			if (mod == null)
			{
				// pop동작에 의한 경우 저장해 놓았던 mod로 복구시킨다.
				// pop동작이 아닌 경우 최근(상위스택UI)의 mod값을 승계받는다. 
				if (byUiPopping)
					mod = _inheritedDashboardMod;
				else
				{
					_inheritedDashboardMod = _recentDashboardModification;
					// UiPush.All에 의해 Dashboard가 꺼진 경우는 pop시 활성화시키면 안된다.
					_inheritedDashboardEnabling = DashboardUi.Instance.isActiveAndEnabled;
				}
			}

			if (mod != null && DashboardUi.Instance != null)
			{
				// 가장 최근의 dashboard mod를 저장.
				if(!byUiPopping)
					_recentDashboardModification = mod;

				// Dashboard mod적용.
				DashboardUi.Instance.ShowWithLayout(mod.layout, mod.backFrameType, mod.goodsTypeA, mod.goodsTypeC);
				if (mod.title != null)
					DashboardUi.Instance.SetTitle(mod.title);

				// Push시에 UiPush.All에 의해 Dashboard가 꺼진 경우는 pop시 활성화시키면 안된다.
				if (!_inheritedDashboardEnabling)
					DashboardUi.Instance.gameObject.SetActive(false);

				_isDashboardModified = true;
			}
		}
	}

	public void _DoModifyDashboard()
	{
		_TryChangeDashboardLayout();
	}


	public void Cache()
	{
		this.hasCached = true;
		_uiState = UiState.None;
		_isCreated = false;
		_inheritedDashboardMod = null;
		OnReuse();
	}

	public void Uncache()
	{
		gameObject.SetActive(true);
		this.hasCached = false;
	}

	public void RaiseDepth(int depthOffset, UIPanel[] panels = null)
	{
		if(panels == null)
			panels = GetComponentsInChildren<UIPanel>(true);

		_depthRaised = depthOffset;

		for (int i = 0; i < panels.Length; i++)
		{
			UIPanel panel = panels[i];
			//if (panel.renderQueue != UIPanel.RenderQueue.Automatic)
			{
				panel.depth += depthOffset + 1;
				panel.startingRenderQueue += depthOffset + 1;
			}
		}
		// DollModel의 renderQ도 같이 올려준다.
		//DollModel[] currUiDollModels = GetComponentsInChildren<DollModel>();
		//for (int i = 0; i < currUiDollModels.Length; i++)
		//{
		//	DollModel model = currUiDollModels[i];
		//	model.SetRenderQueue(model._renderQueue + depthOffset + 1);
		//}
		OnDepthRaised(depthOffset);
	}

	// 팝업UI는 배경 터치를 막기 위한 BoxCollider를 자동으로 붙인다.
	void _AttachBoxColliderForPopupUi()
	{
		if (_type == UiCtrlType.Popup
			&& (_touchCloseType == TouchCloseType.None || _touchCloseType == TouchCloseType.UseCollider)
			&& Application.isPlaying
			&& !_supressPopupCollider)
		{
			BoxCollider2D col = GetComponent<BoxCollider2D>();
			if (col == null)
			{
				col = gameObject.AddComponent<BoxCollider2D>();

				// 화면을 가득 채우되, 팝업이 구석에 뜨더라도 가려지게끔 2배정도 키운다.
				UIRoot root = UIRoot.list.Count > 0 ? UIRoot.list[0] : null;
				if (root != null)
					col.size = new Vector2(root.manualWidth * 2, root.manualHeight * 2);
				else
					col.size = new Vector2(1280 * 2, 1280 * 2);
			}
		}
	}

#if UNITY_EDITOR
	struct TestButtonCtx
	{
		public string name;
		public CallbackType cb;
		public TestButtonCtx(string name, CallbackType cb) { this.name = name; this.cb = cb; }
	}
	List<TestButtonCtx> _testButtonNames;
#endif
	protected void AddTestButton(string name, CallbackType cb)
	{
#if UNITY_EDITOR
		if (_testButtonNames == null)
			_testButtonNames = new List<TestButtonCtx>();
		_testButtonNames.Add(new TestButtonCtx(name, cb));
#endif
	}

#if UNITY_EDITOR
	void OnGUI()
	{
		if (_testButtonNames != null)
		{
			foreach (var ctx in _testButtonNames)
			{
				if (GUILayout.Button(ctx.name))
					ctx.cb();
				GUILayout.Space(5);
			}
		}
	}

	
#endif
}


public interface ISetResultCb
{
	void SetResultCb<T>(UiCallbackType<T> cb);
	void SetResultCb(Delegate del);
}