using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public class GuiManager : MonoBehaviour
{
	public static GuiManager Instance;

	static int _nextInstId = 1;

	public Transform _uiSlot;

	public Transform _sfxSlot;

	// WaitingUI등의 시스템 UI들의 Root. Push기능의 영향을 받지 않는다.
	public Transform _systemUiSlot;

	bool _yflip = false;

	public bool YFlip
	{
		get
		{
			return _yflip;
		}
		set
		{
			if (_yflip == value)
				return;
			_yflip = value;
			FlipAllUis();
		}
	}
	private UiCtrl _currMainUi = null;
	private UiCtrl _currInsantErrorUi = null;

	//private UiCtrl _currEventUi = null; // 현재 출력중인 EventUi
	private UiCtrl _currForegroundUi = null;

	List<UiStackFrame> _disabledUiStack = new List<UiStackFrame>();

	List<UiCtrl> _currPopupUis = new List<UiCtrl>();

	Dictionary<int, UiCtrl> _cachedUis = new Dictionary<int, UiCtrl>();

	public ExceptionMsgBoxUi _currExceptionMsgBox { get; private set; }
	public bool _uiPopEanbled { get; private set; }

	// 유저입력 막는 장치
	GameObject _userInputBlockPanelGo;
	int[] _userInputBlockRefCnts = new int[(int)UserInputLockReason.NumOfTypes];

	void Awake()
	{
		FrDebug.Assert(Instance == null); // MainFrame이 포함된 씬으로 전환되는 경우 발생 가능. 테스트를 시작하는 씬에 'MainFrame'이 포함되어있나 확인하세요!
		Instance = this;

		MainFrame.OnMainFrameFacilityCreated(MainFrameFacilityFlags.GuiMgr);

		//_rootUiCtrl._isRootUi = true;
		//UiCtrl._rootUiCtrl = _rootUiCtrl;
		_uiPopEanbled = true;

		_userInputBlockPanelGo = _CreateUserInputBlockPanel().gameObject;
		_userInputBlockPanelGo.SetActive(false);

		GameEvents.onLanguageChanged += _OnLanguageChanged;
	}

	void OnDestroy()
	{
		FrDebug.Assert(Instance != null);
		Instance = null;
	}

	void Start()
	{
		YFlip = I18N.CurrentLang == LangType.ARA;
	}

	void Update()
	{
		//if(_eventUiQ.Count > 0)
		//	_TryPopEventUi();
	}

	public bool HasStackedUi()
	{
		return _disabledUiStack.Count > 0 ? true : false;
	}

	public UiCtrl GetNextStackedMainUi()
	{
		return _disabledUiStack.Count == 0 ? null : _disabledUiStack[0].mainUi;
	}

	//public void DeferEventUi(UiId uiId, UiParam uiParam)
	//{
	//	EventUiInfo info = new EventUiInfo(uiId, uiParam);
	//	_eventUiQ.Enqueue(info);
	//}

	//public UiCtrl ShowInputBox(string title, string mainMsg, string subMsg)
	//{
	//	return _LoadUi(null, UiId.InputBoxUi, UiCtrlType.Popup, false, new InputBoxUiParam(title, mainMsg, subMsg));
	//}

	public UiCtrl ShowMsgBox(UiId uiId, UiParam param)
	{
		return _LoadUi(null, uiId, UiCtrlType.Popup, false, param);
	}
	public UiCtrl ShowMsgBox(UiCtrl parentUi, UiId uiId, UiParam param)
	{
		return _LoadUi(parentUi, uiId, UiCtrlType.Popup, false, param);
	}
	public UiCtrl ShowMsgBox(string title, string msg, MsgBoxType type = MsgBoxType.Ok, string[] custumBtLabels = null)
	{
		return ShowMsgBox(UiId.MsgBoxUi, new MsgBoxUiParam(title, msg, type, custumBtLabels));
	}

	public UiCtrl ShowMsgBox(UiCtrl parentUi, string title, string msg, MsgBoxType type = MsgBoxType.Ok, string[] custumBtLabels = null)
	{
		// 확인 버튼만을 가진 메시지 박스는 대부분 오류 출력용이며, 튜토리얼 중 발생하는 오류 박스는 튜토리얼중
		// 클릭을 가능하게 하기 위해 튜토리얼 레이어 보다 상위에 있는 SsytemMsgBox를 사용하게 한다.
		if (type == MsgBoxType.Ok /*&& TutorialManager.Instance.HasActiveTutorial()*/)
			return ShowSystemMsgBox(msg, type, custumBtLabels);

		return ShowMsgBox(parentUi, UiId.MsgBoxUi, new MsgBoxUiParam(title, msg, type, custumBtLabels));
	}

	public UiCtrl ShowSystemMsgBox(string title, string msg, MsgBoxType type = MsgBoxType.Ok, string[] custumBtLabels = null)
	{
		return ShowMsgBox(UiId.SystemMsgBoxUi, new MsgBoxUiParam(title, msg, type, custumBtLabels));
	}
	public UiCtrl ShowSystemMsgBox(string msg, MsgBoxType type = MsgBoxType.Ok, string[] custumBtLabels = null)
	{
		string transTitle = I18N.Translate("NOTICE");
		string transMsg = msg;

		return ShowMsgBox(UiId.SystemMsgBoxUi, new MsgBoxUiParam(transTitle, transMsg, type, custumBtLabels));
	}

	/// <summary>
	/// 에러 메시지 UI를 띄운다. 이 메시지는 1초정도 후에 자동으로 닫힌다.
	/// 'replaceNow'가 false면 기존 메시지가 닫히기 전엔 새 메시지는 출력되지 않는다.
	/// </summary>
	public void ShowInstantMsg(string msg, float timeout = 1, bool replaceNow = false)
	{
		FrDebug.Log(@"ShowInstantError: " + msg);

		if (replaceNow)
			HideInstantMsg();

		string transMsg = msg;
		_ShowInstantErrorUI(UiId.InstantMsgUi, transMsg, timeout);
	}

	/// <summary>
	/// README: Toggle 방식으로 On/Off(Show/Hide) 조작이 가능한 InstantError Box를 보여 줌. by jhlee
	/// </summary>
	//public UiCtrl ShowInstantError( string msg, bool toggle )
	//{
	//	if ( _currInsantErrorUi == null )
	//	{
	//		_currInsantErrorUi = _LoadUi(null, UiId.InstantErrorUi, UiCtrlType.Popup, false, new InstantErrorUiParam( msg, 1.0f, toggle ));
	//		_currInsantErrorUi.SetResultCb<UiResult>( result => _currInsantErrorUi = null );
	//	}
	//	return _currInsantErrorUi;
	//}

	private void _ShowInstantErrorUI(UiId id, string msg, float timeOut)
	{
		if (_currInsantErrorUi == null)
		{
			_currInsantErrorUi = _LoadUi(null, id, UiCtrlType.Popup, false, new InstantErrorUiParam(msg, timeOut));
			_currInsantErrorUi.SetResultCb<UiResult>(result => _currInsantErrorUi = null);
		}
	}

	public void HideInstantMsg()
	{
		if (_currInsantErrorUi != null)
		{
			_currInsantErrorUi.Close();
			_currInsantErrorUi = null;
		}
	}

	public UiCtrl ShowExceptionMsgBox(LogType logType, string msg, string stackTrace)
	{
		if (_currExceptionMsgBox != null && _currExceptionMsgBox.logType >= logType)
			return _currExceptionMsgBox;

		string title = (logType == LogType.Exception)
							? I18N.Translate("예외발생")
							: @"개발자 에러창[aaaaaa](이 창은 게임을 중단시키지 않음)[-]";

		_currExceptionMsgBox = ShowMsgBox(UiId.ExceptionMsgBoxUi, new ExceptionMsgBoxUiParam(logType, title, msg, stackTrace)) as ExceptionMsgBoxUi;

		return _currExceptionMsgBox;
	}

	public UiCtrl ShowPopup(UiId uiId, UiParam param, UiPush push = UiPush.None)
	{
		return _LoadUi(null, uiId, UiCtrlType.Popup, false, param, push);
	}

	public UiCtrl ShowPopup(UiCtrl parentUi, UiId uiId, UiParam param, UiPush push = UiPush.None)
	{
		return _LoadUi(parentUi, uiId, UiCtrlType.Popup, false, param, push);
	}

	public void ShowPopupWithSfx(string text, string sfxId, int xpos = 0, int ypos = 0)
	{
		//Sfx sfx = SfxManager.Instance.LoadSfxById(sfxId);

		//sfx.transform.localPosition = new Vector3(xpos, ypos, 0);

		//SfxLabelProperty prop = new SfxLabelProperty();
		//prop.text = text;
		//sfx.SetParam(0, prop);
	}

	//public UiCtrl ShowPopupR<R>(UiId uiId, UiParam param, UiCallbackType<R> resultCb) where R : UiResult
	//{
	//	UiCtrl uiCtrl = _LoadUi<R>(null, uiId, UiCtrlType.Popup, false, param, null);
	//	uiCtrl._resultCbD = resultCb;
	//	uiCtrl._resultType = typeof(R);
	//	//uiCtrl._defaultUiResult = default(R);

	//	return uiCtrl;
	//}

	public ISetResultCb ShowQueuedPopup(UiId uiId, UiParam param)
	{
		return _LoadUi(null, uiId, UiCtrlType.Popup, false, param);
	}

	public UiStackFrame PushUi(UiPush push)
	{
		return _PushUi(push);
	}

	/// <summary>
	/// 유저입력(터치 또는 백버튼)을 막는다. 
	/// 주의: RefCnt로 관리되므로 LockUserInput() 호출횟수 만큼 UnlockUserInput()를 호출해야 입력이 풀린다.
	/// </summary>
	public void LockUserInput()
	{
		_LockUserInput(UserInputLockReason.Contents, false);
	}

	/// <summary>
	/// 막았던 유저입력(터치 또는 백버튼)을 다시 허용한다.
	/// 주의: RefCnt로 관리되므로 LockUserInput() 호출횟수 만큼 UnlockUserInput()를 호출해야 입력이 풀린다.
	/// </summary>
	public void UnlockUserInput()
	{
		_UnlockUserInput(UserInputLockReason.Contents, false);
	}

	/// <summary>
	/// [프레임웍 내부호출용] 유저입력(터치 또는 백버튼)을 막는다.
	/// forcely를 켜면 RefCnt관계없이 강제로 작동한다.
	/// </summary>
	public void _LockUserInput(UserInputLockReason reason, bool forcely)
	{
		_userInputBlockRefCnts[(int)reason]++;

		if (_userInputBlockRefCnts[(int)reason] == 1 || forcely)
			_userInputBlockPanelGo.SetActive(true);
	}

	/// <summary>
	/// [프레임웍 내부호출용] 막았던 유저입력(터치 또는 백버튼)을 다시 허용한다.
	/// forcely를 켜면 RefCnt관계없이 강제로 작동한다.
	/// </summary>
	public void _UnlockUserInput(UserInputLockReason reason, bool forcely)
	{
		_userInputBlockRefCnts[(int)reason]--;

		if (_userInputBlockRefCnts[(int)reason] == 0 || forcely)
			_userInputBlockPanelGo.SetActive(false);
	}

	private UiStackFrame _PushUi(UiPush push)
	{
		if (push == UiPush.None)
			return null;

		List<GameObject> extraUis = _GetExtraUIsWithDeactived(push);

		if (_currMainUi == null && _currPopupUis.Count == 0 && extraUis == null)
			return null;

		if (_currMainUi != null && _currMainUi == _currForegroundUi)
		{
			_currForegroundUi._ExitForeground();
			_currForegroundUi = null;
		}

		// 현재 active UI들을 disabledUi 스택에 집어 넣고 disable시킨다.
			if (_currMainUi != null)
		{
			NGUITools.SetActive(_currMainUi.gameObject, false);
			// Scene의 MainUi인 경우는 SceneManager에게 Push되었음을 알린다.
			if (_currMainUi.isSceneMainUi)
				SceneManager.NotifySceneMainUiPushed(_currMainUi._sceneIdForMainUi, true);
		}

		UiCtrl sysMsgBoxUi = _currPopupUis.Find(ui => ui.uiId == UiId.SystemMsgBoxUi);

		_currPopupUis.ForEach(ui =>
	   {
		   if (ui != null && (ui._uiParamBase == null || !ui._uiParamBase.dontCloseOnSceneChange) && ui != _currInsantErrorUi && ui != sysMsgBoxUi)
			   NGUITools.SetActive(ui.gameObject, false);
	   });

		SceneId currSceneId = SceneLoadingManager.Instance == null ? SceneId.None : SceneLoadingManager.Instance.GetCurrSceneId();

		UiStackFrame ctx = new UiStackFrame(_currMainUi, _currPopupUis == null ? null : new List<UiCtrl>(_currPopupUis), extraUis, currSceneId);
		_disabledUiStack.Add(ctx);

		_currPopupUis.Clear();
		_currMainUi = null;
		
		return ctx;
	}

	private List<GameObject> _GetExtraUIsWithDeactived(UiPush pushType)
	{
		if (pushType != UiPush.PushAll)
			return null;

		UiCtrl sysMsgBox = _currPopupUis.Find(ui => ui.uiId == UiId.SystemMsgBoxUi);

		List<GameObject> extraUis = new List<GameObject>();
		foreach (Transform child in _uiSlot.transform)
		{
			if (child.gameObject.activeInHierarchy)
			{
				// InstantErrorUi는 UI푸시에서 제외.
				if (_currInsantErrorUi != null && _currInsantErrorUi.gameObject == child.gameObject)
					continue;
				// SystemMsgBox도 UI푸시에서 제외.
				if (sysMsgBox != null && sysMsgBox.gameObject == child.gameObject)
					continue;
				extraUis.Add(child.gameObject);
				NGUITools.SetActive(child.gameObject, false);
			}
		}

		return extraUis;
	}

	public void PopUi()
	{
		_PopUi();
	}

	public void EnableLastPushedUis()
	{

		_EnableTopStackFrame();
	}

	void _PopUi()
	{
		// 현재 활성화된 팝업UI가 없음을 확인.
		int popupUisCnt = 0;
		_currPopupUis.ForEach(i =>
		{
			if (i._touchCloseType != UiCtrl.TouchCloseType.TooltipLike && i._touchCloseType != UiCtrl.TouchCloseType.AutoClose) // 이 경우 스스로 닫히므로 제외.
				if (i.GetComponent<UIPanel>().depth < (int)GuiLayer.TutorialMainUi) // 튜토리얼 레이어 위는 상관없음.
					popupUisCnt++;
		});

		FrDebug.Assert(popupUisCnt == 0);

		_EnableTopStackFrame();
	}

	public bool isEnablingUiByPopping { get; private set; }

	void _EnableTopStackFrame()
	{
		if (_disabledUiStack.Count == 0)
			return;

		// stack된 UI들을 pop시키고 활성화 시킨다.
		UiStackFrame ctx = _disabledUiStack[_disabledUiStack.Count - 1];
		_disabledUiStack.RemoveAt(_disabledUiStack.Count - 1);

		FrDebug.Assert(_currMainUi == null);
		_currMainUi = ctx.mainUi;

		if (_currMainUi != null)
		{
			isEnablingUiByPopping = true;
			{
				NGUITools.SetActive(_currMainUi.gameObject, true);
			}
			isEnablingUiByPopping = false;

			// Scene의 MainUi인 경우는 SceneManager에게 Pop되었음을 알린다.
			if (_currMainUi.isSceneMainUi)
				SceneManager.NotifySceneMainUiPushed(_currMainUi._sceneIdForMainUi, false);
		}

		if (ctx.popupUis != null)
			_currPopupUis.AddRange(ctx.popupUis);

		isEnablingUiByPopping = true;
		{
			_currPopupUis.ForEach(popup => { if (popup != null) NGUITools.SetActive(popup.gameObject, true); });

			if (ctx.extraUis != null)
				ctx.extraUis.ForEach(ui => NGUITools.SetActive(ui, true));
		}
		isEnablingUiByPopping = false;
	}

	public UiCtrl LoadMainUi(UiId uiId, UiParam param, UiPush push = UiPush.None)
	{
		UiCtrl ui = _LoadUi(null, uiId, UiCtrlType.Main, false, param, push);

		AssetBundleLoadModule.Instance.OnMainUiLoadComplete();

		return ui;
	}

	/// <summary>
	/// Scene의 닫힘에 영향을 받지 않는 영구적인 UI로 로드한다. 
	/// (이와는 반대로 LoadMainUi() 또는 ShowPopup()로 로드된 UI는 Scene이 닫히면 함께 닫힌다)
	/// </summary>
	public UiCtrl LoadStaticUi(UiId uiId, UiParam param = null)
	{
		return _LoadUi(null, uiId, UiCtrlType.Child, false, param);
	}

	public UiCtrl LoadChildUi(UiCtrl parentUi, UiId uiId, UiParam param = null)
	{
		return _LoadUi(parentUi, uiId, UiCtrlType.Child, false, param);
	}

	public UiCtrl LoadChildUi(UiCtrl parentUi, string uiName, string assetPath, UiParam param = null)
	{
		return _LoadUi(parentUi, MakeInstantUiId(uiName), UiCtrlType.Child, false, param, UiPush.None, assetPath);
	}

	public UiId MakeInstantUiId(string uiName)
	{
		return (UiId)CRC32.GetHash(uiName);
	}

	void setCurrForegroundUi(UiCtrl ui)
	{
		if (_currForegroundUi == ui)
			return;
		if (_currForegroundUi != null)
			_currForegroundUi._ExitForeground();
		_currForegroundUi = ui;
		if(ui != null)
			ui._EnterForeground();
	}

	UiCtrl _LoadUi(UiCtrl parentUi, UiId uiId, UiCtrlType type, bool byQueue, UiParam param, UiPush push = UiPush.None, string manualAssetPath = null)
	{
		if (type == UiCtrlType.Main)
		{
			if (_currMainUi != null && _currMainUi.uiId == uiId)
				return _currMainUi;

			// 만약 같은 id가 push stack목록에 있으면 삭제한다.
			_TryRemoveUiAtStackedList(uiId);
		}

		UiStackFrame pushedStack = null;
		if (push != UiPush.None)
			pushedStack = _PushUi(push);

		if (type == UiCtrlType.Main && _currMainUi != null)
		{
			CloseUi(_currMainUi, null, false);
		}

		//if (type == UiCtrlType.Main &&
		//	!(uiId == UiId.DevTitleSceneMainUi || uiId == UiId.LiveTitleSceneMainUi))
		//{
		//	DashboardUi.Validate();
		//}

		if (MainFrame.isApplicationQuiting)
		{
			FrDebug.Log("Cannot load UI while application quiting.");
			return null;
		}
		FrDebug.Log(LogTags.DebugUI, "Load UI: " + uiId.ToString());

		if (parentUi == null)
			parentUi = UiCtrlT.rootUiCtrl;

		UiCtrl ctrl = _TryGetFromCache(uiId);
		if (ctrl == null)
			ctrl = GuiUtil.InstantiateUi(parentUi, uiId, parentUi._isRootUi ? _uiSlot.gameObject : parentUi.gameObject, manualAssetPath);
		if (_yflip)
			GuiUtil.FlipAllChildrenWidgets(ctrl.transform);

		//RbDebug.Log("Instantiated UI: " + uiId.ToString());
		ctrl._instId = _nextInstId++;
		ctrl._type = type;
		ctrl._pushType = push;
		ctrl.SetUiParam(param);

		ctrl._stackCtxToPop = pushedStack;

		//ctrl._resultCbD = resultCb;

		if (type == UiCtrlType.Main)
		{
			_currMainUi = ctrl;
			ctrl._isMainUi = true;
		}

		if (type == UiCtrlType.Popup)
		{
			_IncreasePopupDepth(parentUi, ctrl);
			_currPopupUis.Add(ctrl);
		}

		// 팝업창이 뜨는 경우, 누르고 있는 버튼은 취소되어야 한다.
		if (type == UiCtrlType.Popup)
		{
			if (UISmartButton.pressingButton != null)
				UISmartButton.pressingButton.ForceUnpress();


		}

		if (ctrl._uiState == UiState.None)
		{
			ctrl._Init();

			if ((type == UiCtrlType.Main || type == UiCtrlType.Popup) && _currPopupUis.IsNullOrEmpty() && ctrl._uiState == UiState.Inited && ctrl.isActiveAndEnabled)
			{
				setCurrForegroundUi(ctrl);
			}

		}

		
		// A를 Close후, B를 Load하는 경우의 공백현상을 없애기 위해 tasharen에서 제시한 방법이나 오류가 발생하여 쓰지 않고 보류한다.
		//NGUITools.ImmediatelyCreateDrawCalls(ctrl.gameObject);

		// 새로운 UI를 로딩 할 때 마다 잠금 기능을 확인한다.
		//IContentsLockManager_.Instance.KnockLockerRoom();

		//if (push == UiPush.PopLastPushed)
		//{
		//	StackCtx lastStackCtx = GetLastStackedCtx();
		//	if (lastStackCtx != null)
		//		_EnableLastStackCtx();
		//}
		//--HomeEventBroker.Instance._OnUiLoaded(type, uiId);

		return ctrl;
	}

	//static UiResult _defaultUiResult = new UiResult(ButtonId.Cancel);

	public void CloseUi(UiCtrlBase uiCtrlBase, UiResult result = null, bool allowPop = true)
	{
		UiCtrl uiCtrl = (UiCtrl)uiCtrlBase;
		if (uiCtrl == null)
			return;

		if (!_uiPopEanbled)
			uiCtrl._dontPopUiOrScene = true;

		if (uiCtrl._uiState == UiState.WillDestroy)
			return;

		// CurrMain, CurrPopup, Stack목록에서 참조를 찾아 삭제한다.
		if (_currMainUi == uiCtrl)
			_currMainUi = null;
		else
		{
			int iFound = _currPopupUis.IndexOf(uiCtrl);
			if (iFound != -1)
				_currPopupUis.RemoveAt(iFound);
			else
			{
				for (int i = 0; i < _disabledUiStack.Count; i++)
				{
					UiStackFrame ctx = _disabledUiStack[i];
					if (ctx.mainUi == uiCtrl)
					{
						ctx.mainUi = null;
						break;
					}
					iFound = ctx.popupUis.IndexOf(uiCtrl);
					if (iFound != -1)
					{
						ctx.popupUis.RemoveAt(iFound);
						break;
					}
				}
			}
		}

		bool needRestoreDashboard = uiCtrl._isDashboardModified;

		if (_currForegroundUi == uiCtrl)
			setCurrForegroundUi(null);

		uiCtrl._OnWillDestroy();

		uiCtrl._Deactivate();

		if(uiCtrl._type == UiCtrlType.Popup && _currPopupUis.Count==0 && _currMainUi != null && _currMainUi.isActiveAndEnabled && _currMainUi._uiState == UiState.Inited)
			setCurrForegroundUi(_currMainUi);

		bool cached = false;
		if (uiCtrl._useCache)
			if (_InsertIntoCache(uiCtrl))
				cached = true;

		if (!cached)
		{
			Destroy(uiCtrl.gameObject);
		}

		//TutorialManager.Instance._OnUiClose(uiCtrl.uiId);
		//HomeEventBroker.Instance.OnUiClose(uiCtrl.uiId);

		Delegate resultCbD = uiCtrl._resultCbD;
		uiCtrl._resultCbD = null;

		if (!MainFrame.isApplicationQuiting)
		{
			//// UiResult 객체 생성
			if (resultCbD != null)
			{
				if (result == null)
				{
					result = uiCtrl.uiResult;
					result.btId = ButtonId.Cancel;
				}
				else
				{
					if (result.GetType() != uiCtrl.GetResultType())
					{
						ExceptionUtil.Throw(@"ResultType must be '" + uiCtrl.GetResultType() + @"' not '" + result.GetType() + @"'.");
					}
				}
				result.uiCtrl = uiCtrl;
			}

			bool forcePopUi = false;
			bool needPopScene = false;

			//// Scene을 'pop'시킬 것인가의 여부와 stack된 ui의 강제 'pop여부를 판단한다.

			// 닫히는 UI가 MainUI이거나, Popup이면서 currMainUI가 없는 상황인 경우에 판단을 시작한다.
			if (!uiCtrl._dontPopUiOrScene
				&& _uiPopEanbled
				&& allowPop
				&& (
						// 팝업Ui는 Push에 의해 열린 경우만
						uiCtrl._type == UiCtrlType.Main
						|| (uiCtrl._type == UiCtrlType.Popup && uiCtrl._pushType != UiPush.None/* && _currMainUi == null && _currPopupUis.CountIf(popup=>popup._pushType != UiPush.None) == 0)*/))
					)
			{
				UiStackFrame lastStackCtx = GetLastStackedCtx();

				// 현재 닫히는 UI에 pop시켜야 하는 stackCtx가 연결되어 있지 않더라도 현재씬의 모든 MainUi가 닫혀 있으니 stack된 UI를 'pop'시킨다.
				if (lastStackCtx != null) // Stack된 UI가 존재하는가
				{
					//if(uiCtrl._stackCtxToPop == null)
					forcePopUi = true;

					// 'pop'되는 UI가 현재 씬과 다른 씬용 MainUI라면 Scene을 'Pop'시켜야 한다.
					SceneId currSceneId = SceneLoadingManager.Instance == null ? SceneId.None : SceneLoadingManager.Instance.GetCurrSceneId();
					if (lastStackCtx.sceneId != currSceneId && lastStackCtx.mainUi != null && SceneMainUiIds.IsSceneMainUi(lastStackCtx.mainUi.uiId))
						needPopScene = true;
				}
			}

			bool doPop = false;
			if (allowPop && _uiPopEanbled && !MainFrame.isApplicationQuiting && (forcePopUi/* || _CanPop(uiCtrl._stackCtxToPop)*/))
				doPop = true;

			if (needPopScene)
			{
				SceneLoadingManager.Instance.PopScene();
			}
			else
			{
				if (doPop)
					_PopUi();

				// close되는 popupUi에서 dashboard세팅을 바꾼 경우, 하단 UI가 pop되면 OnEnable에 의해 modifyDashboard가 자연스레 호출되나
				// pop되지 않는다면(이 경우는 popupUi를 Push.None옵션으로 연 경우이다으로 동작을 하지 않는 경우면 하단의 mainUi의 onEnable이 호출되지 않으므로
				// modifyDashboard를 강제로 해주어야 한다.
				if (needRestoreDashboard && !doPop && _currMainUi != null)
					_currMainUi._DoModifyDashboard();

				if (resultCbD != null && !MainFrame.isApplicationQuiting)
					resultCbD.DynamicInvoke(new object[] { result });
			}

			if (uiCtrl.uiId != UiId.Invalid)
			{
				if (_isGoingStackBack)
				{
					_closedUisWhileStackBack.Add(uiCtrl.uiId);
				}
				else
				{
					//--TutorialManager.Instance._OnUiClose(uiCtrl.uiId);
					//--HomeEventBroker.Instance.OnUiClose(uiCtrl.uiId);
				}
			}
		}

		// 스택되어 있던 UI가 스택에서 제거되는 경우에는 _LoadUi() 에서 [연맹전시작팝업창]을 표시할 수 없으므로
		// CloseUi()에서 팝업창 표시여부를 판단해야 함
		if (uiCtrl._type == UiCtrlType.Main)
		{
			// 스택되어 있던 UI가 스택에서 제거된 후 현재 UI의 종류를 파악
			UiId currMainUiId = GetCurrMainUiId();
			if (currMainUiId != UiId.Invalid)
			{
			}
		}
	}

	bool _CanPop(UiStackFrame stackCtxToOpen)
	{
		if (MainFrame.isApplicationQuiting)
			return false;
		if (_disabledUiStack.Count == 0)
			return false;

		//if (_disabledUiStack.Count == 1 && _disabledUiStack[0].mainUi != null && closedUiCtrl.IsSceneMainUi())
		//	return true;

		//if (stackCtxToOpen != null && stackCtxToOpen == _disabledUiStack[_disabledUiStack.Count - 1])
		//	return true;
		//return false;
		return true;
	}


	//UiCtrl FindUiCtrl(int instId)
	//{
	//	for (int i = 0; i < _uiCtrls.Count; i++)
	//	{
	//		UiCtrl uiCtrl = _uiCtrls[i];
	//		if (uiCtrl._instId == instId)
	//			return uiCtrl;
	//	}
	//	return null;
	//}

	// 기존팝업UI가 있으면 곂치지 않게 새로운 팝업UI의 depth를 증가시킨다.
	void _IncreasePopupDepth(UiCtrl parentUi, UiCtrl currUi)
	{
		UIPanel currUiPanel = currUi.GetComponent<UIPanel>();

		// 기존 최상위 팝업 UI와 그의 Panel. 새로운 팝업은 이 팝업UI위에 띄워야 한다.
		UiCtrl topmostUi = null;
		UIPanel topmostUiPanel = null;

		// 기존 최상위 팝업 UI를 찾아내기 위한 최대 Depth. 이 이하의 depth값을 지닌 UI들에서만 최상위 팝업UI를 찾는다.
		int topmostUiMaxDepth = 0;

		// 이 함수는 popupUi 및 MsgBoxUi 레이어에 대해서만 동작한다.
		if (currUiPanel.depth < (int)GuiLayer.PopupUi)// || currUiPanel.depth >= (int)GuiLayer.WaitingUi)
			return;


		if (parentUi != UiCtrl.rootUiCtrl)
		{
			topmostUiMaxDepth = (int)GuiLayer.MsgBoxUi - 1;
			// parent가 ChatUI면 기본적으로 topmostUi가 된다.
			topmostUi = parentUi;
			topmostUiPanel = parentUi.GetComponent<UIPanel>();
		}
		else
		{
			if (currUiPanel.depth < (int)GuiLayer.ChatUi)
				topmostUiMaxDepth = (int)GuiLayer.ChatUi - 1;
			else if (currUiPanel.depth < (int)GuiLayer.MsgBoxUi)
				topmostUiMaxDepth = (int)GuiLayer.MsgBoxUi - 1;
			else if (currUiPanel.depth < (int)GuiLayer.TutorialMainUi)
				topmostUiMaxDepth = (int)GuiLayer.TutorialMainUi - 1;
			else if (currUiPanel.depth < (int)GuiLayer.EventUi)
				topmostUiMaxDepth = (int)GuiLayer.EventUi - 1;
			else if (currUiPanel.depth < (int)GuiLayer.SystemMsgBoxUi)
				topmostUiMaxDepth = (int)GuiLayer.SystemMsgBoxUi - 1;
			else if (currUiPanel.depth < (int)GuiLayer.ExceptionMsgBoxUi)
				topmostUiMaxDepth = (int)GuiLayer.ExceptionMsgBoxUi - 1;
			else if (currUiPanel.depth < (int)GuiLayer._LastValue)
				topmostUiMaxDepth = (int)GuiLayer._LastValue - 1;
		}

		// 해당 레이어에서 가장 상위에 있는 uiCtrl을 찾는다.
		for (int i = _currPopupUis.Count - 1; i >= 0; i--)
		{
			UIPanel panel = _currPopupUis[i].GetComponent<UIPanel>();
			if (panel == null)
				continue;
			// 만약 채팅UI가 Parent면 그 밑의 Popup들은 무시한다.
			if (topmostUiPanel != null && panel.depth < topmostUiPanel.depth)
				continue;

			if (panel.depth < topmostUiMaxDepth)
			{
				topmostUi = _currPopupUis[i];
				break;
			}
		}

#if UNITY_EDITOR
		// 씬에 올려놓은 UI를 테스트하는 경우, 팝업레이어라도 _currMainUi로 등록되므로 topmostUi를 그 currMainUi로 대체한다.
		if (topmostUi == null && _currMainUi != null && _currMainUi.uiId == UiId.Invalid && _currMainUi.GetComponent<UIPanel>().depth >= (int)GuiLayer.PopupUi)
			topmostUi = _currMainUi;
#endif

		if (topmostUi == null)
			return;

		// 추가될 팝업UI의 뎁스를 얼마나 증가해야 하는지 알기위해 1차로 기존 최상단 UI에서의 가장 높은 depth를 찾는다.
		//
		int maxDepth = 0;
		int maxDepthPlus = 0;
		UIPanel panelMaxDepth = null;
		UIPanel[] panels = topmostUi.GetComponentsInChildren<UIPanel>();
		//--DollModel[] dollModels = topmostUi.GetComponentsInChildren<DollModel>();
		for (int i = 0; i < panels.Length; i++)
		{
			UIPanel panel = panels[i];
			if (maxDepth < panel.depth)
			{
				maxDepth = panel.depth;
				panelMaxDepth = panel;
			}
		}
		if (panelMaxDepth != null)
			maxDepthPlus = (panelMaxDepth.drawCalls.Count == 0 ? 100 : panelMaxDepth.drawCalls.Count);

		// DollModel도 고려
		//for (int i = 0; i < dollModels.Length; i++)
		//{
		//    DollModel model = dollModels[i];
		//    maxDepth = model._renderQueue;
		//    maxDepthPlus = 100;
		//}

		if (panelMaxDepth == null)
			return;

		int maxDepthNo = maxDepth + maxDepthPlus;

		int currUiMinRenderQ = int.MaxValue;
		int currMinDepth = int.MaxValue;

		// 이제 대상 팝업UI의 뎁스를 올려 최상위가 되게 하자.
		//

		// 뎁스를 얼마나 올려야 하는지 offset를 계산
		UIPanel headPanel = currUi.GetComponent<UIPanel>();
		panels = currUi.GetComponentsInChildren<UIPanel>(true);
		for (int i = 0; i < panels.Length; i++)
		{
			UIPanel panel = panels[i];
			if (panel.renderQueue == UIPanel.RenderQueue.Automatic)
				continue;
			// (간혹 disable된채 depth 3000으로 박혀있는 무의미한 패널을 걸러내기 위함)
			if (headPanel != null && (panel.depth - headPanel.depth) < -1000)
				continue;
			if (panel.startingRenderQueue < currUiMinRenderQ)
				currUiMinRenderQ = panel.startingRenderQueue;
			if (panel.depth < currMinDepth)
				currMinDepth = panel.depth;
		}

		if (maxDepthNo < currMinDepth)
			return;

		//int rqOffset = maxRenderQ - currUiMinRenderQ;
		int depthOffset = maxDepthNo - currMinDepth;

		currUi.RaiseDepth(depthOffset, panels);

		//currUi._depthRaised = depthOffset;

		//for (int i = 0; i < panels.Length; i++)
		//{
		//	UIPanel panel = panels[i];
		//	//if (panel.renderQueue != UIPanel.RenderQueue.Automatic)
		//	{
		//		panel.depth += depthOffset + 1;
		//		panel.startingRenderQueue += depthOffset + 1;
		//	}
		//}
		//// DollModel의 renderQ도 같이 올려준다.
		//DollModel[] currUiDollModels = currUi.GetComponentsInChildren<DollModel>();
		//for (int i = 0; i < currUiDollModels.Length; i++)
		//{
		//	DollModel model = currUiDollModels[i];
		//	model.SetRenderQueue(model._renderQueue + depthOffset + 1);
		//}
	}


	public UiId GetCurrMainUiId()
	{
		return _currMainUi == null ? UiId.Invalid : _currMainUi.uiId;
	}

	public UiCtrl GetCurrMainUi()
	{
		return _currMainUi;
	}


	//void _GetPopupMaxRenderQueue(int currMaxRenderQueue, UiCtrl parent, UiCtrl curr)
	//{
	//	List<UiCtrlBase> childs = parent.GetChildUis();
	//	for (int i = 0; i < childs.Count; i++)
	//	{
	//		UiCtrl child = childs[i] as UiCtrl;
	//		if (!child._isPopupUi)
	//			continue;

	//		child.gameObject.Get
	//	}
	//}

	public void CloseAll()
	{
		if (UiCtrl.rootUiCtrl != null)
		{
			List<UiCtrlBase> children = UiCtrl.rootUiCtrl.GetChildUis();
			if (children != null)
			{
				for (int i = children.Count - 1; i >= 0; i--)
				{
					CloseUi(children[i]);
				}
			}

			// GuiManager에 의해 관리되지 않은 UI들을 닫음
			UiCtrl[] uiCtrls = UiCtrl.rootUiCtrl.GetComponentsInChildren<UiCtrl>(true);
			for (int j = 0; j < uiCtrls.Length; j++)
			{
				if (uiCtrls[j]._isRootUi)
					continue;
				CloseUi(uiCtrls[j]);
			}
		}
	}

	public void ResetContent()
	{
		CloseAll();

		foreach (var entry in _cachedUis)
			Destroy(entry.Value.gameObject);
		_cachedUis.Clear();
	}

	public bool HandleEscapeKey()
	{
		if (_userInputBlockPanelGo.activeInHierarchy)
		{
			MainFrame.showQuitAppMsgBoxByEscapeKey = true;
			return true;
		}

		//--if (NetUtil.HandleEscapeKeyForWaitingUi())
		//--  return true;

		if (_currPopupUis.Count > 0)
		{
			UiCtrl topPopupUi = null;
			for (int i = _currPopupUis.Count - 1; i >= 0; i--)
			{
				UiCtrl ui = _currPopupUis[i] as UiCtrl;
				if (ui == null)
					continue;
				if (ui.uiId == UiId.InstantMsgUi)
					continue;
				if (!ui.isActiveAndEnabled)
					continue;
				topPopupUi = ui;
				break;
			}

			if (topPopupUi != null)
			{
				string uiName = topPopupUi.name;
				bool handled = topPopupUi.HandleEscapeKey();
				if (handled)
				{
					FrDebug.Log("EscapeKey has handled by PopupUi[" + uiName + "].");
					return handled;
				}
				if (!MainFrame.isEscapingByDashboardBackButton)
					return false;
			}
		}

		// Popup UI가 없다면 MainUi의 HandleEscapeKey()가 호출된다.
		if (_currMainUi != null && _currMainUi.isActiveAndEnabled)
		{
			string uiName = _currMainUi.name;
			bool handled = _currMainUi.HandleEscapeKey();
			if (handled)
			{
				FrDebug.Log("EscapeKey has handled by MainUi[" + uiName + "].");
				return true;
			}
		}

		return false;
	}

	public bool OnF5Key()
	{
		if (_currPopupUis.Count > 0)
		{
			UiCtrl ui = _currPopupUis[_currPopupUis.Count - 1];
			if (ui != null && ui.isActiveAndEnabled)
				return ui.OnF5Key();
			return false;
		}

		// Popup UI가 없다면 MainUi의 HandleEscapeKey()가 호출된다.
		if (_currMainUi != null && _currMainUi.isActiveAndEnabled)
		{
			return _currMainUi.OnF5Key();
		}
		return false;
	}

	//public void CloseAllEventUis()
	//{
	//	_eventUiQ.Clear(); // 잠재적인 Ui까지 모두 삭제한다.

	//	if (_currEventUi != null)
	//		_currEventUi.Close();
	//}

	//void _TryPopEventUi()
	//{
	//	if (_currEventUi != null) // 현재 출력중인 EventUi가 있음.
	//		return;
	//	if (_eventUiQ.Count == 0)
	//		return;

	//	// 씬로딩중일 땐 금지
	//	if (SceneLoadingManager.Instance.IsLoading())
	//		return;
	//	// Battle결과창이 떠있을 땐 금지
	//	//if (GetCurrMainUiId() == UiId.BattleResultMainUi)
	//	//	return;
	//	// 소탕창의 연출이 진행중일 땐 금지
	//	BattleRushResultPopupUi rushUi = FindCurrPopupUi(UiId.BattleRushResultPopupUi) as BattleRushResultPopupUi;
	//	if (rushUi != null && rushUi._state != BattleRushResultPopupUi.State.Idle)
	//		return;
	//	// 전투종료시점에 엔딩 연출중일 땐 금지
	//	BattleSceneManager battleSceneMgr = SceneManager.Instance as BattleSceneManager;
	//	if (battleSceneMgr != null && battleSceneMgr._state == BattleSceneManager.State.ShowEnding)
	//		return;

	//	MsgBoxUiCtrl msgbox = FindCurrPopupUi(UiId.MsgBoxUi) as MsgBoxUiCtrl;
	//	if (msgbox != null)
	//		return;

	//	// 용병 소환창이 떠있을 땐 금지
	//	if (GetCurrMainUiId() == UiId.SummonProgressUi)
	//		return;
	//	EventUiInfo info = _eventUiQ.Dequeue();
	//	_currEventUi = ShowPopup(info.uiId, info.uiParam);
	//	_currEventUi._isEventUi = true;
	//}


	/// <summary>
	/// targetUi 직전까지 스택프레임을 제거하여 targetUi를 노출시킨다.
	/// </summary>
	public void StackBackTo(UiId targetUiId, CallbackType onComplete = null)
	{
		StackBackTo(targetUiId, UiStackBackMode.KeepLastFrame, onComplete);
	}

	bool _isGoingStackBack = false;
	List<UiId> _closedUisWhileStackBack = new List<UiId>();

	/// <summary>
	/// targetUi직전까지(또는 포함하여) 스택프레임을 제거한다.
	/// mode설명:
	///	  UiStackBackMode.KeepLastFrame라면 targetUi가 있는 마지막 스택프레임 직전까지 제거한다 (결과적으로 마지막 스텍의 모든 UI들이 Enable되어 노출된다).
	///  UiStackBackMode.KeepLastFrameButClosePopupUis라면 targetUi가 있는 마지막 스택프레임의 팝업을 제거한다(결과적으로 마지막 스텍의 mainUI만 Enable되어 노출된다).
	///  UiStackBackMode.CloseLastFrameAllUis라면 targetUi가 있는 마지막 스택프레임까지 제거한다.
	/// </summary>
	public void StackBackTo(UiId targetUiId, UiStackBackMode mode, CallbackType onComplete = null)
	{
		_isGoingStackBack = true;
		_closedUisWhileStackBack.Clear();

		// targetUi가 현재 활성 UI들중 존재하는 경우
		//
		if ((_currMainUi != null && _currMainUi.uiId == targetUiId) || _currPopupUis.Find(ui => ui.uiId == targetUiId) != null)
		{
			if (mode == UiStackBackMode.KeepLastFrame)
			{
				_isGoingStackBack = false;
				if (onComplete != null)
					onComplete();
				return;
			}
			_uiPopEanbled = false;
			_currPopupUis.ForEach(ui =>
		   {
			   if (!(ui is MsgBoxUi))
			   {
				   if (ui != null) ui.Close();
			   }
		   });
			_uiPopEanbled = true;

			if (mode == UiStackBackMode.KeepLastFrameButClosePopupUis)
			{
				_isGoingStackBack = false;
				if (onComplete != null)
					onComplete();
				return;
			}
			if (_currMainUi != null)
				_currMainUi.Close();

			_isGoingStackBack = false;
			if (onComplete != null)
				onComplete();
			return;
		}

		// 이하 스택프레임들 안에서 찾는다.
		//

		// stack에 uiId가 있나 먼저 검사
		if (!IsStackedUi(targetUiId))
		{
			_isGoingStackBack = false;
			if (onComplete != null)
				onComplete();
			return;
		}

		_uiPopEanbled = false;

		// 활성 UI들은 닫아버린다.
		if (_currMainUi != null)
			_currMainUi.Close();

		_currPopupUis.ForEach(ui => { if (ui != null) ui.Close(); });

		for (int i = _disabledUiStack.Count - 1; i >= 0; i--)
		{
			UiStackFrame ctx = _disabledUiStack[i];

			// targetUiId가 나올때까지 StackCtx를 삭제한다.

			bool targetFound = ctx.Contains(targetUiId);

			if (targetFound && mode == UiStackBackMode.KeepLastFrame)
				break;

			// 현재 프레임의 팝업UI삭제
			if (ctx.popupUis != null)
			{
				for (int j = ctx.popupUis.Count - 1; j >= 0; j--)
				{
					MsgBoxUi msgBox = ctx.popupUis[j] as MsgBoxUi;
					if (msgBox != null)
						continue;
					CloseUi(ctx.popupUis[j]);
				}
			}

			if (targetFound && mode == UiStackBackMode.KeepLastFrameButClosePopupUis)
				break;

			// 현재 프레임의 MainUI삭제
			if (ctx.mainUi != null)
				CloseUi(ctx.mainUi);

			_disabledUiStack.RemoveAt(i);

			if (targetFound) //  mode == UiStackBackMode.CloseLastFrameAllUis 에 해당함.
				break;
		}

		// 필요한 경우 Scene Pop을 실행
		bool needPopScene = false;
		UiStackFrame lastStackCtx = GetLastStackedCtx();
		if (lastStackCtx != null && lastStackCtx.mainUi != null && SceneMainUiIds.IsSceneMainUi(lastStackCtx.mainUi.uiId))
		{
			SceneId currSceneId = SceneLoadingManager.Instance == null ? SceneId.None : SceneLoadingManager.Instance.GetCurrSceneId();
			if (lastStackCtx.sceneId != currSceneId)
				needPopScene = true;
		}

		// 씬 로딩이 일어나면 비동기로 onComplete 콜백호출
		if (needPopScene)
		{
			SceneLoadingManager.Instance.PopScene(null, null, delegate ()
			{
				_uiPopEanbled = true;
				if (onComplete != null)
					onComplete();
				_isGoingStackBack = false;
				foreach (UiId uiId in _closedUisWhileStackBack)
				{
					//--TutorialManager.Instance._OnUiClose(uiId);
					//--HomeEventBroker.Instance.OnUiClose(uiId);
				}
			});
		}
		else
		{
			_PopUi();

			_uiPopEanbled = true;
			if (onComplete != null)
				onComplete();
			_isGoingStackBack = false;
			foreach (UiId uiId in _closedUisWhileStackBack)
			{
				//--TutorialManager.Instance._OnUiClose(uiId);
				//--HomeEventBroker.Instance.OnUiClose(uiId);
			}
		}
	}

	/// <summary>
	/// Stack된 UI들을 모두 닫거나 특정 sceneId가 지정된 Stack들까지만 닫는다.
	/// </summary>
	/// <param name="withSceneId">sceneId와 관련된 Stack만 닫고 싶을 때 사용</param>
	public void CloseStackedUis(SceneId withSceneId = SceneId.None)
	{
		_uiPopEanbled = false;

		// 현재 Active상태인 모든 UI 닫기.
		//
		if (_currMainUi != null)
			_currMainUi.Close();
		_currMainUi = null;

		for (int i = _currPopupUis.Count - 1; i >= 0; i--)
		{
			if (_currPopupUis[i] != null && (_currPopupUis[i]._uiParamBase == null || !_currPopupUis[i]._uiParamBase.dontCloseOnSceneChange))
				_currPopupUis[i].Close();
		}

		// stack에 있는 모든 UI 닫기.
		//
		for (int i = _disabledUiStack.Count - 1; i >= 0; i--)
		{
			UiStackFrame ctx = _disabledUiStack[i];
			if (withSceneId != SceneId.None && withSceneId != ctx.sceneId) // 삭제하길 원하는 씬의 UI까지만 삭제한다.
				break;

			if (ctx.mainUi != null)
				CloseUi(ctx.mainUi);
			if (ctx.popupUis != null)
			{
				for (int j = ctx.popupUis.Count - 1; j >= 0; j--)
					CloseUi(ctx.popupUis[j]);
			}
			_disabledUiStack.RemoveAt(i);
		}

		_uiPopEanbled = true;
	}

	public void _SetAsMainUi(UiCtrl uiCtrl)
	{
		//FrDebug.Assert(_currMainUi == null, "MainUi has already assigned.");
		_currMainUi = uiCtrl;
		//DashboardUi.Validate();
	}

	void _TryRemoveUiAtStackedList(UiId uiId)
	{
		_uiPopEanbled = false;
		for (int i = _disabledUiStack.Count - 1; i >= 0; i--)
		{
			UiStackFrame ctx = _disabledUiStack[i];
			if (ctx.mainUi != null && ctx.mainUi.uiId == uiId)
			{
				FrDebug.Log("Remove Duplicated MainUi:" + uiId);
				CloseUi(ctx.mainUi);
				if (ctx.popupUis != null)
				{
					for (int j = ctx.popupUis.Count - 1; j >= 0; j--)
						CloseUi(ctx.popupUis[j]);
				}
				_disabledUiStack.RemoveAt(i);
			}
		}
		_uiPopEanbled = true;
	}

	// 최상위 팝업UI를 리턴한다.
	public UiCtrl GetTopMostPopupUi()
	{
		if (_currPopupUis.Count > 0)
			return _currPopupUis[_currPopupUis.Count - 1];
		return null;
	}

	public UiCtrl GetTopMostPopupUiExceptInstMsg()
	{
		for (int i = _currPopupUis.Count - 1; i >= 0; --i)
		{
			UiCtrl ui = _currPopupUis[i];
			if (ui == _currInsantErrorUi)
				continue;
			return ui;
		}
		return null;
	}

	// 현재 active 되어있는 팝업 ui를 찾는다.
	public UiCtrl FindCurrPopupUi(UiId uiId)
	{
		UiCtrl uiCtrl = null;

		_currPopupUis.TrueForAll(ui =>
	   {
		   if (ui != null && ui.uiId == uiId)
		   {
			   uiCtrl = ui;
			   return false;
		   }
		   return true;
	   });

		return uiCtrl;
	}

	public UiCtrl FindCurrPopupUi(string uiIdString)
	{
		UiCtrl uiCtrl = null;

		_currPopupUis.TrueForAll(ui =>
		{
			if (ui != null && ui.uiId.ToString() == uiIdString)
			{
				uiCtrl = ui;
				return false;
			}
			return true;
		});

		return uiCtrl;
	}

	public bool IsPopUpUiActivate()
	{
		if (_currPopupUis.Count > 0)
			return true;

		return false;
	}

	/*--
    /// <summary>
    /// 튜토리얼시스템에서의 포커싱을 위한 버튼 검색. 최상단 UI에서만 검색한다.
    /// </summary>
    /// <param name="findType">찾는 유형</param>
    /// <param name="id">버튼ID 또는 캐릭터 이름 등등</param>
    /// <param name="retPos">버튼의 월드 포지션</param>
    /// <param name="doFocus">ListView인 경우 포커싱을 위해 스크롤을 시도할 것인가</param>
    /// <returns>검색 성공시 true</returns>
    public bool FindButtonForTutorial(ButtonFindParam param)
    {
        if (DashboardUi.Instance != null)
            if (DashboardUi.Instance.FindButtonForTutorial(param))
                return true;

        if (_currPopupUis.Count > 0)
        {
            // 팝업최상위 팝업UI에서만 찾는다.
            for (int i = _currPopupUis.Count - 1; i >= 0; i--)
            {
                UiCtrl popupUi = _currPopupUis[i];
                if (popupUi.uiId == UiId.SystemMsgBoxUi || popupUi.uiId == UiId.ExceptionMsgBoxUi || popupUi.uiId == UiId.InstantErrorUi || popupUi.uiId == UiId.InstantErrorUi2 || popupUi.uiId == UiId.SkillTooltipUi)
                    continue;
                return popupUi.FindButtonForTutorial(param);
            }
        }
        if (_currMainUi != null)
            return _currMainUi.FindButtonForTutorial(param);
        return false;
    }
    --*/

	/// <summary>
	/// UiId를 이용하여 ui를 찾되, deactivate된 UI까지 포함하여 찾는다.
	/// </summary>
	public UiCtrl FindUi(UiId uiId)
	{
		// 활성 PopupUI들에서 검색
		UiCtrl ui = FindCurrPopupUi(uiId);
		if (ui != null)
			return ui;

		// 활성 MainUi에서 검색
		if (_currMainUi != null)
		{
			if (_currMainUi.uiId == uiId)
				return _currMainUi;
			UiCtrl childUi = _currMainUi.FindChildUi(uiId);
			if (childUi != null)
				return childUi;
		}

		// StaticUi 검색
		{
			UiCtrl childUi = UiCtrlT.rootUiCtrl.FindChildUi(uiId);
			if (childUi != null)
				return childUi;
		}

		// 스택에서 검색
		for (int i = _disabledUiStack.Count - 1; i >= 0; i--)
		{
			UiStackFrame ctx = _disabledUiStack[i];
			if (ctx.mainUi != null)
			{
				if (ctx.mainUi.uiId == uiId)
					return ctx.mainUi;
				UiCtrl childUi = ctx.mainUi.FindChildUi(uiId);
				if (childUi != null)
					return childUi;
			}
			if (ctx.popupUis != null)
			{
				for (int j = ctx.popupUis.Count - 1; j >= 0; j--)
					if (ctx.popupUis[j] != null)
					{
						if (ctx.popupUis[j].uiId == uiId)
							return ctx.popupUis[j];
						UiCtrl childUi = ctx.popupUis[j].FindChildUi(uiId);
						if (childUi != null)
							return childUi;
					}
			}
		}
		return null;
	}

	/// <summary>
	/// 씬 로딩 시작시 호출된다. scenePush옵션에 따라
	/// </summary>
	/// <param name="scenePush"></param>
	public void _OnSceneLoadingStart(ScenePush scenePush)
	{
		if (scenePush == ScenePush.Push)
		{
			// 씬로딩시, Push로 열면 기존 uiStack은 남겨놓되, 씬의 가장 밑에 있는 SceneMainUi만 닫는다.
			//if (_disabledUiStack.Count > 0)
			//{
			//	SceneId sceneId = SceneBoundUiIds.FindSceneIdBoundUiId(_disabledUiStack[0].mainUi.uiId);
			//	if (sceneId == SceneId.None)
			//	{
			//		FrDebug.Assert(false, "스택의 바닥에 SceneMainUi가 있을 것으로 예상되지만 존재하지 않음.");
			//		return;
			//	}
			//	CloseUi(_disabledUiStack[0].mainUi);
			//}
			PushUi(UiPush.Push);
		}
		else if (scenePush == ScenePush.None)
			CloseStackedUis();
	}

	public UiStackFrame GetLastStackedCtx()
	{
		if (_disabledUiStack.Count > 0)
			return _disabledUiStack[_disabledUiStack.Count - 1];
		return null;
	}

	public bool IsStackedUi(UiId uiId)
	{
		bool uiExists = false;
		for (int i = 0; !uiExists && i < _disabledUiStack.Count; i++)
		{
			UiStackFrame ctx = _disabledUiStack[i];
			if (ctx.mainUi != null && ctx.mainUi.uiId == uiId)
			{
				return true;
			}
			for (int j = 0; j < ctx.popupUis.Count; j++)
			{
				if (ctx.popupUis[j] != null && ctx.popupUis[j].uiId == uiId)
				{
					return true;
				}
			}
		}
		return false;
	}

	public void RemoveStackByMainUiId(UiId uiId)
	{
		for (int i = _disabledUiStack.Count - 1; i >= 0; i--)
		{
			UiStackFrame ctx = _disabledUiStack[i];
			if (ctx.mainUi != null && ctx.mainUi.uiId == uiId)
			{
				CloseUi(ctx.mainUi, null, false);
				for (int j = ctx.popupUis.Count - 1; j >= 0; j--)
					if (ctx.popupUis[j] != null)
						CloseUi(ctx.popupUis[j], null, false);
				_disabledUiStack.RemoveAt(i);
				return;
			}
		}
	}


	void _OnLanguageChanged()
	{
		foreach (UiCtrl ui in _currPopupUis)
		{
			if (ui._isDashboardModified)
			{
				ui._DoModifyDashboard();
				return;
			}
		}

		if (_currMainUi != null && _currMainUi._isDashboardModified)
			_currMainUi._DoModifyDashboard();
	}

	bool _InsertIntoCache(UiCtrl ui)
	{
		if (ui.uiId == UiId.Invalid)
			return false;

		UiCtrl cachedUi;
		// 이미 같은 id로 등록되어 있으면 중복등록하진 않는다.
		if (_cachedUis.TryGetValue((int)ui.uiId, out cachedUi) && cachedUi != null)
			return false;

		ui.Cache();


		_cachedUis[(int)ui.uiId] = ui;
		FrDebug.Log("[UI CACHE] UI Has Cached: " + ui.uiId.ToString());
		return true;
	}

	UiCtrl _TryGetFromCache(UiId uiId)
	{
		if (uiId == UiId.Invalid)
			return null;

		UiCtrl cachedUi;
		if (_cachedUis.TryGetValue((int)uiId, out cachedUi) && cachedUi != null)
		{
			FrDebug.Log("[UI CACHE] UI Reused: " + uiId.ToString());

			cachedUi.Uncache();
			_cachedUis.Remove((int)uiId);
			return cachedUi;
		}
		return null;
	}

	UIPanel _CreateUserInputBlockPanel()
	{
		GameObject panelGo = NGUITools.AddChild(gameObject, false, Layers.UI);
		panelGo.name = "BigCollider";
		//panelGo.layer = Layers.UI;
		UIPanel panel = panelGo.AddComponent<UIPanel>();
		panel.renderQueue = UIPanel.RenderQueue.StartAt;
		panel.startingRenderQueue = (int)GuiLayer.UserInputBlockPanel;
		panel.depth = (int)GuiLayer.UserInputBlockPanel;
		GameObject widgetGo = NGUITools.AddChild(panelGo, false, Layers.UI);
        //widgetGo.layer = Layers.UI;
        UIWidget widget = widgetGo.AddComponent<UIWidget>();
        widget.name = "Widget";
		widget.width = 1282;
		widget.height = 1282;
		BoxCollider2D collider = widgetGo.AddComponent<BoxCollider2D>();
		collider.size = widget.CalculateBounds().size;
		return panel;
	}

	public static void SetActive(GameObject _obj, bool _active)
	{
		try
		{
			if (null != _obj)
			{
				if (_obj.activeSelf != _active)
				{
					_obj.SetActive(_active);
				}
			}
		}
		catch (Exception) { }
	}

	public void FlipAllUis()
	{
		flipAllUisForRoot(_uiSlot);
		flipAllUisForRoot(_sfxSlot);
		flipAllUisForRoot(_systemUiSlot);
	}

	public void flipAllUisForRoot(Transform root)
	{
		root.localScale = _yflip ? new Vector3(-1, 1, 1) : Vector3.one;

		GuiUtil.FlipAllChildrenWidgets(root);
	}
}
