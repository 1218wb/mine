using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Object = UnityEngine.Object;

/// <summary>
/// 일반적인 버튼의 기능을 통합해 놓은 버튼.
/// </summary>
[ExecuteInEditMode]
[AddComponentMenu("FR NGUI/Smart Button")]
public class UISmartButton : MonoBehaviour, IRedmarkable
{
	static public UISmartButton current;

	///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// Prefab 인터페이스

	// 핸들러에서 버튼을 구분할 수 있는 ID. 선 정의된 ID(ButtonId 참고)이외에 자유롭게 정의 가능.
	[HideInInspector] public string _btId = string.Empty;

	// 버튼종류별로 핸들링을 통제할 경우 사용되는 필터.  쉼표로 구분.
	[HideInInspector] public string _btFilter = string.Empty;

	[HideInInspector] public ButtonSoundType _soundType = ButtonSoundType.General;
	[HideInInspector] public UISprite _frame;
	[HideInInspector] public UILabel _label;
	[HideInInspector]	public UISprite _redMark;
	[HideInInspector]	public UISprite _greenMark;
	//[HideInInspector] public Locker _locker;

	public enum DarkenTweenOp
	{ 
		None, // Click시 어두워 지지 않음.
		General, // 가장 일반적인 동작. 정확히 Push 상태에만 어두워 짐.
		LongDarken, // Click이후에도 얼마 동안 어두운 상태를 유지함.
		DeferredClick // 얼마 동안 어두운 상태를 유지 후 Click 신호를 발생함.
	}

	[HideInInspector] public DarkenTweenOp _darkenTween = DarkenTweenOp.General;

	// DarkenTween의 영향을 받는 Child그룹을 지정하고 싶을 때 사용. 지정되지 않으면 Go의 모든 Chlid 위젯들이 어두워진다.
	[HideInInspector] public GameObject _darkenTweenTarget = null;

	[HideInInspector] public Color _darkColor = new Color(0.6f, 0.6f, 0.6f);

	[HideInInspector] public GameObject _selectedGo;
	[HideInInspector] public GameObject _unselectedGo;

	[HideInInspector] public UICustomSpriteAnimation _customAni;

	[HideInInspector] public bool _useLongTouch = false;
	//[HideInInspector] public bool _usePress = false;
	[HideInInspector] public float _longTouchTime = 1f;

	[HideInInspector] public List<EventDelegate> onClick = new List<EventDelegate>();
	[HideInInspector] public List<EventDelegate> onLongTouch = null;// = new List<EventDelegate>();
	//[HideInInspector] public List<EventDelegate> onPress = new List<EventDelegate>();

	[HideInInspector] public bool _enabled = true;

	///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// 구현

	// 버튼을 터치중일 때 반복적으로 호출되는 이벤트. 호출 타이밍은 buttonAccelInfos에 의해 가속된다.
	public ButtonPressingRepeat.OnPressing onPressing { get { return _pressingRepeat.onPressing; } set { _pressingRepeat.onPressing = value; } }

	// OnPressing이벤트를 발생시키는 가속정보. 별도 지정되지 않으면 표준값이 적용된다.
	public ButtonAccelInfo[] customAccelInfos { get { return _pressingRepeat._customAccelInfos; } set { _pressingRepeat._customAccelInfos = value; } }

	// disable된 버튼을 클릭시 멘트.
	string _clickMsgForDiabledState = null;

	/// <summary>
	/// UISmartButton의 일반 클릭 처리를 인터럽트(또는 선처리)할 수 있는 콜백.
	/// CommonHandler구현시 주의점:
	///		일반 클릭 처리를 계속하려면 false를, 막으려면 true를 콜백cb를 통해 다시 전달해 주어야 한다.
	/// </summary>
	public delegate void CommonHandler(BoolCallbackType cb);
	public static CommonHandler commonHandler;

	public static bool showBoxCollider = false; // 테스트용
	// ydkang
	// 이 플래그는 정상 버튼으로 동작하지만 표시만 darken 상태로 유지한다.
	public bool _darkButton = false;
	public bool darkButton
	{
		get { return _darkButton; }
		set
		{
			if (_darkButton != value)
			{
				_darkButton = value;
				Select(_darkButton);

				if (_darkButton)
					DoDarken();
				else
					DoLighten();
			}
		}
	}

	float _darkenTimer = 0;
	int _unpressTimeTick = 0;
	bool _hasDarken = false;
	float _pressedTime = 0;
	bool _pressed = false;
	bool _hasDeferredClicked = false;
	bool _needDoLighten = false;
	bool _dragStarted = false;
	bool _selected = false;
	bool _isPressing = false;

	ButtonPressingRepeat _pressingRepeat;

	enum LongTouchState
	{
		None,
		WaitLongTouch,
		Triggerred,
		SupressClickHandle,
	}
	LongTouchState _longTouchState = LongTouchState.None;


	public enum PressState
	{
		None,
		Touch,
		Hold,
		Release,
	}

	PressState _pressState = PressState.None;

	public PressState pressState
	{
		get { return _pressState; }
	}
	
	public void SetClickHandler(EventDelegate.Callback cb)
	{
		onClick.Clear();
		onClick.Add(new EventDelegate(cb));
	}
	public void SetLongTouchHandler(EventDelegate.Callback cb)
	{
		onLongTouch.Clear();
		onLongTouch.Add(new EventDelegate(cb));
	}

	public void SetClickHandler(MonoBehaviour target, string methodName)
	{
		var eventBtn = new EventDelegate(target, methodName);
		eventBtn.parameters[0] = MakeParameter(gameObject, typeof (GameObject));
		eventBtn.parameters[1] = MakeParameter(this, typeof (UISmartButton));
		EventDelegate.Add(onClick, eventBtn);
	}

	private EventDelegate.Parameter MakeParameter(Object value, System.Type type)
	{
		return new EventDelegate.Parameter { obj = value, expectedType = type };
	}

	//public void SetPressHandler(EventDelegate.Callback cb)
	//{
	//	onPress.Clear();
	//	onPress.Add(new EventDelegate(cb));
	//}

	void OnClick()
	{
		FrDebug.Log("OnClick:" + name);
		if (!_enabled || !isActiveAndEnabled)
		{
			if (_clickMsgForDiabledState != null)
				GuiManager.Instance.ShowInstantMsg(_clickMsgForDiabledState);
			return;
		}

		_CleanEventDelegates();

        /*----------------------
		Locker locker = _locker;

		if(locker == null)
		{
			Transform lockerTr = this.transform.Find(@"Locker");
			if (lockerTr != null)
				locker = lockerTr.GetComponent<Locker>();
		}

		if (locker != null && locker.isActiveAndEnabled && locker._isLocked == true)
		{
			ConstraintDef def = IContentsLockManager_.Instance.GetConstraintDef((int)locker._buttonType);
			if (def != null)
				GuiManager.Instance.ShowInstantError(def.Desc);
			return;
		}
        --------------------*/

		if (_darkButton)
		{
			_SendClick();
			return;
		}

		switch(_darkenTween)
		{
			case DarkenTweenOp.None:
			case DarkenTweenOp.General:
				DoLighten();
				_SendClick();
				break;
			case DarkenTweenOp.LongDarken:
				// pause된 경우
				if (Time.deltaTime == 0)
				{
					_SendClick();
					break;
				}
				DoDarken();
				
				_SendClick();
				//StartCoroutine(_SendClickOnNextFrame());
				
				break;
			case DarkenTweenOp.DeferredClick:
				// pause된 경우
				if (Time.deltaTime == 0)
				{
					_SendClick();
					break;
				}
				DoDarken();
				_hasDeferredClicked = true;
				break;
		}

		// 원래 _darkenTimer값은 OnPress(false)에서 지정되지만 클릭 후, 다른 collider가 덮음으로써 
		// OnPress(false)가 호출되지 않는 경우가 있으므로 - 버튼이 다시 밝아지지 않는 현상 발생 - 
		// 충분한 값을 지정해 놓는다.
		if (!_enabled)
			return;

		if (_darkenTween != DarkenTweenOp.None && _enabled && !_darkButton)
			_darkenTimer = 0.1f;
	}

	void OnDisable()
	{
		if (_darkenTween == DarkenTweenOp.LongDarken)
			DoLighten();
	}
	void OnEnable()
	{
		if (_needDoLighten)
			DoLighten();
	}

	void OnDragStart()
	{
		_dragStarted = true;
	}

	public bool pressed { get { return _pressed; } }

	public static UISmartButton pressingButton { get; private set; }
	
	void OnPress(bool pressed)
	{
		_pressed = pressed;
		_isPressing = pressed;
		_dragStarted = false;
		pressingButton = pressed ? this : null;

		if (!isActiveAndEnabled || !_enabled)
			return;

		if (_darkButton)
			return;

		_CleanEventDelegates();

		// pressed상태면 Darken동작이 시작된다.
		if (_pressed && _darkenTween != DarkenTweenOp.None)
			DoDarken();

		//if (!_pressed && _darkenTween != DarkenTweenOp.DeferredClick && _darkenTween != DarkenTweenOp.LongDarken)
		//{
		//	if (_darkenTween != DarkenTweenOp.None)
		//	{
		//		_needDoLighten = true;
		//		FrUtil.WaitForEndOfFrame(this, delegate() { DoLighten(); });
		//	}
		//	else
		//		DoLighten();
		//}
		if (!_pressed)
		{
			_unpressTimeTick = Time.renderedFrameCount;

			switch (_darkenTween)
			{
				case DarkenTweenOp.General:
					// 'General'타입이라 하더라도 lighten동작을 일부러 한프레임을 지연시킨다. 
					// 이는 GuiManager에서 UI를 1프레임 지연시켜 Destroy하기 때문에(이 이유는 GuiManager를 참고)
					// Close버튼 등이 unpress로 다시 밝아진 뒤 UI가 사라지는 시각적 오류를 없애기 위함이다.
					_darkenTimer = 0.001f;
					break;
				case DarkenTweenOp.LongDarken:
					_darkenTimer = 0.2f;
					break;
				case DarkenTweenOp.DeferredClick:
					_darkenTimer = 0.1f;
					break;
			}

		}

		
	
		if (onLongTouch != null && onLongTouch.Count > 0)
		{
			if (pressed)
			{
				_pressedTime = Time.unscaledTime; 
				_longTouchState = LongTouchState.WaitLongTouch;
				//--LongTouchGlobalState.triggered = false;
			}
			else
			{
			//	if (_longTouchState == LongTouchState.Triggerred)
			//	{
			//		// 버튼이 복수개의 콜백을 가지는 것을 지양하려 한다. 일단 첫번째 delegate를 제외하고 제거.
			//		for (int i = 1; i < onClick.Count; i++)
			//			onLongTouch[i] = null;

			//		current = this;
			//		try
			//		{
			//			EventDelegate.Execute(onLongTouch);
			//		}
			//		finally
			//		{
			//			current = null;
			//			_longTouchState = LongTouchState.SupressClickHandle;
			//		}
			//	}
			//	else
			//	{
			//		_longTouchState = LongTouchState.None;
			//	}
			}
		}

		if (pressed)
		{
			_pressState = PressState.Touch;
		}
		else
		{
			_pressState = PressState.Release;
			_pressingRepeat.Reset();
		}

		if (pressed)
		{
			current = this;
			try
			{
				_pressingRepeat.OnFirstPress(this);
			}
			finally
			{
				current = null;
			}
		}
	}

	public void ForceUnpress()
	{
		OnPress(false);
	}

	void Update()
	{
		if (_darkenTween != DarkenTweenOp.None && _unpressTimeTick != Time.renderedFrameCount && _darkenTimer > 0)
		{
			_darkenTimer = Mathf.Max(0, _darkenTimer - Time.unscaledDeltaTime);
			if (_darkenTimer == 0)
			{
				if (_darkenTween == DarkenTweenOp.DeferredClick && _hasDeferredClicked)
				{
					_SendClick();

					// DefferedClick타입인 경우 DoLighten을 한 프레임 늦게 호출하는 이유:
					// GuiManager에서 UI를 닫을시 한 프레임 늦게 닫고 있으므로(이유는 GuiManager참고) 다음과 같은 연출이 된다.
					// 만약 Close버튼 -> DoLighten호출 -> 다음 프레임에서 비로소 UI를 닫음
					// 따라서 Close버튼이 다시 밝아진 뒤 UI가 닫히게 되어 시각적으로 안좋아진다.
					if (isActiveAndEnabled)
					{
						_needDoLighten = true;
						FrUtil.WaitForEndOfFrame(this, delegate()
						{
							if (_enabled)
								DoLighten();
						});
					}
					else
					{
						if (_enabled)
							DoLighten();
					}
				}
				else
				{
					if (_enabled)
						DoLighten();
				}
			}
		}

		if (onLongTouch != null && onLongTouch.Count > 0)
		{
			if (_longTouchState == LongTouchState.WaitLongTouch && Time.unscaledTime - _pressedTime > _longTouchTime)
			{
				_longTouchState = LongTouchState.Triggerred;
				//--LongTouchGlobalState.triggered = true;

				if (!_dragStarted)
				{
					current = this;
					try
					{
						EventDelegate.Execute(onLongTouch);
					}
					finally
					{
						current = null;
					}
				}
			}
		}

		if (_isPressing == true)
		{
			// onpress에서 강제로 touch count 가 0 을 체크하여 해제 시킴 
			// onpress중에 다른 popup ui가 떠서 가려버리면 release 이벤트가 영원히 들어오지 않는다.
			if (UICamera.CountInputSources() <= 0)
			{
				OnPress(false);
			}
			else
			{
				_pressState = PressState.Hold;

				// onPressing 이벤트
				//
				if (onPressing != null)
				{
					current = this;
					try
					{
						_pressingRepeat.OnUpdate(this);
					}
					finally
					{
						current = null;
					}
				}

				//--Debug.Log(" touch count : " + UICamera.CountInputSources());
			}
		}
	}

	void OnApplicationFocus(bool focusStatus)
	{
		if (!focusStatus)
			_isPressing = false;
	}

	void _SendClick()
	{
		_hasDeferredClicked = false;

		if (_longTouchState == LongTouchState.Triggerred || _longTouchState == LongTouchState.SupressClickHandle)
			return;
		_longTouchState = LongTouchState.None;
		//--LongTouchGlobalState.triggered = false;

		if(Time.deltaTime==0) // 시간이 Pause 된 경우
			_darkenTimer = 0;

		_PlayClickSound();

		if (current != null) return;

		string forceCloseBtId = null;

		if (onClick.Count == 0)
		{
			// Ok, Cancel, Close ID를 가진 버튼이라면 click콜백이 지정되지 않은 경우
			// 자동으로 해당 ID를 이용하여 UI를 Close시킨다.
			
			if (_btId.Equals(ButtonId.OK, System.StringComparison.OrdinalIgnoreCase))
				forceCloseBtId = ButtonId.OK;
			else if (_btId.Equals(ButtonId.Cancel, System.StringComparison.OrdinalIgnoreCase))
				forceCloseBtId = ButtonId.Cancel;
			else if(_btId.Equals(ButtonId.Close, System.StringComparison.OrdinalIgnoreCase))
				forceCloseBtId = ButtonId.Close;
			else
			{
				//--if(onPressing == null)
				//--	GameViewUtil.ShowMsg_NotImplemented();
				return;
			}
		}

		UiCtrl ui = NGUITools.FindInParents<UiCtrl>(gameObject);
		if (ui != null && !ui.CanButtonClick(this))
			return;

		if (onClick.Count > 0 && onClick[0] != null)
		{
			// 버튼이 복수개의 콜백을 가지는 것을 지양하려 한다. 일단 첫번째 delegate를 제외하고 제거.
			//for (int i = 1; i < onClick.Count; i++)
			//	onClick[i] = null;
			
			if (commonHandler == null)
			{
				try
				{
					current = this;
					EventDelegate.Execute(onClick);
				}
				finally
				{
					current = null;
				}
			}
			else
			{
				_ExecuteCommonHandlerByChain(delegate(bool handled)
				{
					if (!handled)
					{
						try
						{
							current = this;
							EventDelegate.Execute(onClick);
						}
						finally
						{
							current = null;
						}
					}
				});
			}
		}
		else if(forceCloseBtId != null && ui != null)
		{
			ui.uiResult.btId = forceCloseBtId;

			ui.Close();
		}
		//FrDebug.Log("SendClick");
	}

	IEnumerator _SendClickOnNextFrame()
	{
		yield return null;
		_SendClick();
	}

	Color[] _backupWidgetColors = null;

	public void DoDarken()
	{
		DoDarken(_darkColor);
	}

	public void DoDarken(Color color)
	{
		if (_hasDarken && _darkColor == color)
			return;
		bool reuseBackupColor = _hasDarken;
		_hasDarken = true;
		_needDoLighten = false;

		GameObject target = _darkenTweenTarget;
		if (target == null)
			target = gameObject;
		
		UIWidget[] widgets = target.GetComponentsInChildren<UIWidget>(true);
		Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);


		_backupWidgetColors = _backupWidgetColors.Resize(widgets.Length + renderers.Length);

		_DoDarkenWidgets(widgets, renderers, color, reuseBackupColor);
	}

	bool _IsDarkenSkipObj(UIWidget widget)
	{
		// Locker, RedMark, GreenMark 세 위젯은 Darken 적용안함.
		//if ((_locker != null && widget.gameObject == _locker.gameObject) || widget == _redMark || widget == _greenMark)
		//	return true;
		return false;
	}

	void _DoDarkenWidgets(UIWidget[] widgets, Renderer[] renderers, Color darkColor, bool reuseBackupColor)
	{
		for (int i = 0; i < widgets.Length; i++)
		{
			//if (widgets[i].syncColor == true)
			if(_IsDarkenSkipObj(widgets[i]))
				continue;
			
			Color c = widgets[i].color;
			if (reuseBackupColor)
				c = _backupWidgetColors[i]; 
			else
				_backupWidgetColors[i] = c;
			widgets[i].color = new Color(c.r * darkColor.r, c.g * darkColor.g, c.b * darkColor.b, c.a * darkColor.a);
#if UNITY_EDITOR
			if (!Application.isPlaying)
				FrUtil.SetDirty(widgets[i]);
#endif
		}
		for (int i = 0; i < renderers.Length; i++)
		{
			// renderer의 material을 접근할 때 주의점
			// 1. 스크립트에서 동적생성한 material을 다시 접근(renderer.material)하려는 경우, 인스턴스가 생성되어 버린다(이후엔 원본material을 컨트롤하는 동작이 무효하게 됨).
			// 2. 표준 Color속성이 없는 material에서 color를 그냥 접근하려는 경우 경고가 발생하고, 역시 인스턴스가 생성되어 버린다.
			Color c = Color.clear;
			DynamicMaterial dynMaterial = renderers[i].GetComponent<DynamicMaterial>();
			Material m = (dynMaterial != null) ? dynMaterial.materialInstance : renderers[i].material;
			if (m != null)
			{
				c = m.HasProperty("_Color") ? renderers[i].material.color : Color.clear;
				if (c != Color.clear)
					m.color = new Color(c.r * darkColor.r, c.g * darkColor.g, c.b * darkColor.b, c.a * darkColor.a);
			}
			_backupWidgetColors[widgets.Length + i] = c;
		}
	}

	public void DoLighten()
	{
		GameObject target = _darkenTweenTarget;
		if (target == null)
			target = gameObject;


		if (Application.isPlaying && !_hasDarken/* || !_buttonEnabled*/)
			return;

		_hasDarken = false;
		_needDoLighten = false;

		if (_backupWidgetColors != null)
		{
			UIWidget[] widgets = target.GetComponentsInChildren<UIWidget>(true);
			Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);

			for (int i = 0; i < widgets.Length; i++)
			{
				if (i >= _backupWidgetColors.Length)
					break;
				//if (widgets[i].syncColor == true)
				if (_IsDarkenSkipObj(widgets[i]))
					continue;
				widgets[i].color = _backupWidgetColors[i];
#if UNITY_EDITOR
				if (!Application.isPlaying)
					FrUtil.SetDirty(widgets[i]);
#endif
			}
			for (int i = 0; i < renderers.Length; i++)
			{
				if (widgets.Length + i >= _backupWidgetColors.Length)
					break;
				Color c = _backupWidgetColors[widgets.Length + i];
				if (c != Color.clear)
					renderers[i].material.color = _backupWidgetColors[widgets.Length + i];
			}
		}
		else
		{
			// 에디터에서 임의로 'buttonEnabled'를 끈 뒤, prefab으로 저장이 되었가가 다시 에디터에서 킨 경우에 해당.
			// _backupWidgetColors값은 저장되어 있지 않으므로 원래의 색상을 알 수 없다. 따라서 White로 지정한다.
#if UNITY_EDITOR
			if (!Application.isPlaying)
			{
				// 컬러백업 정보가 없으면 white로.
				UIWidget[] widgets = target.GetComponentsInChildren<UIWidget>(true);
				for (int i = 0; i < widgets.Length; i++)
				{
					//if (widgets[i].syncColor == true)
					if (_IsDarkenSkipObj(widgets[i]))
						continue;

					widgets[i].color = Color.white;
					FrUtil.SetDirty(widgets[i]);
				}
			}
#endif
		}
	}

	public void SetColor(Color color)
	{
		GameObject target = _darkenTweenTarget;
		if (target == null)
			target = gameObject;

		UIWidget[] widgets = target.GetComponentsInChildren<UIWidget>(true);

		for (int i = 0; i < widgets.Length; i++)
		{
			//if (widgets[i].syncColor == true)
			if (_IsDarkenSkipObj(widgets[i]))
				continue;
			
			widgets[i].color = color;
		}
	}

	public void Select(bool select)
	{
		_selected = select;

		if (_selectedGo != null)
			NGUITools.SetActive(_selectedGo, select);
		if(_unselectedGo != null)
			NGUITools.SetActive(_unselectedGo, !select);
		if(_customAni != null)
		{
			if(select)
			{
				_customAni.CustomAniPlay();
			}
			else
			{
				_customAni.CustomAniStop();
			}
		}
	}

	public bool IsSelected()
	{
		return _selected;
	}

	//bool _buttonEnabled = true;
	public readonly static string DefaultButtonSoundId = "Common_Button";

	void _PlayClickSound()
	{
		string soundId = DefaultButtonSoundId;

		//switch (_soundType)
		//{
		//	case ButtonSoundType.Close: // 닫기, 뒤로가기
		//		soundId = @"UI_button_2";
		//		break;
		//	case ButtonSoundType.DashboardGoods: // 대시보드 재화 버튼
		//		soundId = @"UI_button_7";
		//		break;
		//	case ButtonSoundType.DialogNext: // 대사 터치, 스킵
		//		soundId = @"UI_button_3";
		//		break;
		//	case ButtonSoundType.QuestNpc: // 퀘스트 NPC 클릭
		//		soundId = @"UI_button_6";
		//		break;
		//	case ButtonSoundType.NavigationArrow: // 좌우 네비게이션 화살표
		//		soundId = @"UI_button_4";
		//		break;
		//	case ButtonSoundType.ShopProduct: // 상품 클릭
		//		soundId = @"UI_Button";
		//		break;

		//}
		SoundManager.Instance.PlaySoundId(soundId);
	}

	public bool buttonEnabled
	{
		get { return _enabled; }
		set
		{
			if (_enabled != value)
			{
				_enabled = value;
				Select(_enabled);

				if (_enabled)
					DoLighten();
				else
					DoDarken();
			}
		}
	}

	// 트윈에서 호출용.
	public void EnableButton()
	{
		this.buttonEnabled = true;
	}
	// 트윈에서 호출용.
	public void DisableButton()
	{
		this.buttonEnabled = false;
	}

	public void SetText(string text)
	{
		if (_label != null)
			_label.text = text;
		else
		{
			UILabel[] labels = gameObject.GetComponentsInChildren<UILabel>(true);
			for (int i = 0; i < labels.Length; i++)
				labels[i].text = text;
		}
	}

	public void ShowRedMark(bool show)
	{
		//if (_locker != null && _locker._isLocked)
		//	show = false;

		if (_redMark != null)
		{
			_redMark.gameObject.SetActive(show);
		}
	}

	public void ShowGreenMark(bool show)
	{
		if (_greenMark != null)
			_greenMark.gameObject.SetActive(show);
	}

	public void SetClickMsgForDiabledState(string msgOnClick)
	{
		_clickMsgForDiabledState = msgOnClick;
	}


	void _CleanEventDelegates()
	{
		// 인스펙터상에 delegate가 비어있지만 값이 들어있는 경우(다른 UI에서 복사해온 경우) 정상동작을 방해한다.
		if (onClick != null && onClick.Count > 0 && (onClick[0] == null || !onClick[0].isValid)) 
			onClick.Clear();

		if (onLongTouch != null && onLongTouch.Count > 0 && (onLongTouch[0] == null || !onLongTouch[0].isValid))
			onLongTouch.Clear();

		//if (onPress != null && onPress.Count > 0 && (onPress[0] == null || !onPress[0].isValid))
		//	onPress.Clear();
	}

	//--ulong _redmarkFlags = 0;
	//void IRedmarkable.SetRedmark(RedmarkContentType contentType, bool state)
	//{
	//	if (state)
	//		LongBitFlags.SetFlagIndex(ref _redmarkFlags, (int)contentType);
	//	else
	//		LongBitFlags.ClearFlagIndex(ref _redmarkFlags, (int)contentType);

	//	if (_locker != null)
	//		_locker.redmarkableObj = this;

	//	ShowRedMark(_redmarkFlags != 0 && (_locker==null || !_locker._isLocked));
	//}

	void IRedmarkable.SetRedmark(string index, bool state)
	{
		//if (state)
		//	LongBitFlags.SetFlagIndex(ref _redmarkFlags, (int)index);
		//else
		//	LongBitFlags.ClearFlagIndex(ref _redmarkFlags, (int)index);

		//if (_locker != null)
		//	_locker.redmarkableObj = this;

		//ShowRedMark(_redmarkFlags != 0 && (_locker == null || !_locker._isLocked));
	}

	void IRedmarkable.RefreshRedmark()
	{
		//ShowRedMark(_redmarkFlags != 0 && (_locker==null || !_locker._isLocked));
	}

	public void AddFilter(string name)
	{
		if (string.IsNullOrEmpty(_btFilter))
			_btFilter = name;
		else
			_btFilter += @"," + name;
	}
	public bool HasFilter(string name)
	{
		if(string.IsNullOrEmpty(_btFilter))
			return false;
		string[] fragments = _btFilter.Split(new char[] { ',', ' ' });
		for (int i = 0; i < fragments.Length; i++)
			if (fragments[i] == name)
				return true;
		return false;
	}

	void _ExecuteCommonHandlerByChain(BoolCallbackType onEnd)
	{
		// commonHandler의 delegate목록을 순서대로 호출하되, true(처리됨)가 리턴되어 오면 곧바로 onEnd(true)로 리턴시킨다.
		if(commonHandler == null)
		{
			onEnd(false);
			return;
		}
		Delegate[] delagates = ((MulticastDelegate)commonHandler).GetInvocationList();
		if(delagates.IsNullOrEmpty())
		{
			onEnd(false);
			return;
		}
		_ExecuteCommonHandlerOfIdx(delagates, 0, onEnd);
	}

	void _ExecuteCommonHandlerOfIdx(Delegate[] delegates, int idx, BoolCallbackType onEnd)
	{
		// 해당인덱스의 delegate를 호출 후 비동기로 콜백을 기다린 후,
		// 1. 콜백이 handled=true로 반환되면 chain동작 중지하고 true로 콜백리턴(처리됨, 더이상 처리하지 말것)
		// 2. 콜백 handled=false로 반환되면 
		//		2.1 마지막 인덱스면 false로 콜백리턴(처리되지 않음)
		//		2.2 그렇지 않으면 인덱스 증가 후, 다음 delegate 호출
		//            (recursive하게 반복)
		Debug.Log("[" + name + "] delLen:" + delegates.Length + " idx:" + idx);
		Delegate del = delegates[idx];
		if (del == null)
		{
			onEnd(false);
			return;
		}
		CommonHandler ch = (CommonHandler)del;

		current = this;
		try
		{
			ch(delegate(bool handled)
			{
				if (handled)
				{
					onEnd(true);
				}
				else
				{
					idx++;
					if (idx > delegates.Length)
					{
#if UNITY_EDITOR
						ExceptionUtil.Throw("구현오류: commonHandler에 연결된 핸들러 구현에서 리턴콜백을 두번 이상 호출한 것 같습니다.");
#endif
					}
					else if (idx == delegates.Length)
					{
						onEnd(false);
					}
					else
					{
						_ExecuteCommonHandlerOfIdx(delegates, idx, onEnd);
					}
				}
			});
		}
		finally
		{
			current = null;
		}
	}

	static Texture2D debugTex = null;

	void OnGUI()
	{
		if (showBoxCollider)
		{
			if (debugTex == null)
			{
				debugTex = new Texture2D(16, 16);
				debugTex.hideFlags = HideFlags.DontSave;
				Color color = Color.magenta;
				color.a = 0.5f;
				for (int y = 0; y < 16; ++y) for (int x = 0; x < 16; ++x) debugTex.SetPixel(x, y, color);
				debugTex.Apply();
				debugTex.filterMode = FilterMode.Point;
			}
			if(UICamera.list.size == 0)
				return;
			UICamera uiCam = UICamera.list.buffer[0];
			BoxCollider2D[] colliders = gameObject.GetComponentsInChildren<BoxCollider2D>();
			foreach (BoxCollider2D collider in colliders)
			{
				Vector3 center = new Vector3(collider.offset.x, collider.offset.y);
				Vector3 topLeft = new Vector3(center.x - collider.size.x*0.5f, center.y + collider.size.y*0.5f);
				Vector3 bottomRight = new Vector3(center.x + collider.size.x*0.5f, center.y - collider.size.y*0.5f);
				topLeft = transform.localToWorldMatrix.MultiplyPoint(topLeft);
				bottomRight = transform.localToWorldMatrix.MultiplyPoint(bottomRight);
				
				Camera cam = uiCam.GetComponent<Camera>();
				topLeft = cam.WorldToScreenPoint(topLeft);
				bottomRight = cam.WorldToScreenPoint(bottomRight);
				Vector3 size = new Vector3(bottomRight.x - topLeft.x, topLeft.y - bottomRight.y);
				topLeft.y = (float)Screen.height - topLeft.y;
				Rect rc = new Rect(topLeft, size);
				GUI.DrawTexture(rc, debugTex, ScaleMode.StretchToFill, true);
			}
		}
	}

#if UNITY_EDITOR
	/// <summary>
	/// NestedPrefab 교체작업시 호출된다.
	/// </summary>
	public void OnNestedPrefabPreserveValues(UISmartButton old)
	{
		_btId = old._btId;
		_btFilter = old._btFilter;
	}
#endif


}
