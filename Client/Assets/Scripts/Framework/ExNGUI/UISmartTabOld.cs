using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class OldTabDef
{
	public string label;
	public string spName;

	public delegate string GetLabelCb();
	public GetLabelCb labelCb;

	public OldTabDef(string label, string spName = null)
	{
		this.label = label;
		this.spName = spName;
	}
	public OldTabDef(GetLabelCb labelCb, string spName = null)
	{
		this.labelCb = labelCb;

		if(labelCb != null)
			this.label = labelCb();
		this.spName = spName;
	}
}

public class UISmartTabOld : UiCtrlT
{
	public UISmartButton[] _buttons;
	public GameObject[] _splitters;

	public List<EventDelegate> onTabChanged = new List<EventDelegate>();

	public bool _useColor = true;
	public Color _selectedColor = Color.white;
	public Color _normalColor = Color.gray;
	public bool _rightAlign = false;

	static public UISmartTabOld current;

	int _tabIdx = -1;
	OldTabDef[] _tabDefs; // Setup()에 의해 지정된 경우

	bool _rightAlignHasSetup = false;
	Vector3 _button0Pos; // rightAlign용
	float _buttonXInterval; // rightAlign용

	public System.Action<int, UISmartButton> _OnSmartTabUpdateDelegate;

	public int tabIdx
	{
		get
		{
			return _tabIdx;
		}
	}

	public int count
	{
		get { return _tabDefs == null ? _buttons.Length : _tabDefs.Length; }
	}

	protected override void OnInit()
	{
		if (_buttons != null && _buttons.Length > 0)
		{
			for (int i = 0; i < _buttons.Length; i++)
			{
				UISmartButton bt = _buttons[i];
				if (bt == null)
					continue;
				bt.SetClickHandler(OnButtonClick);
			}

			if (_tabIdx == -1)
			{
				//_tabIdx = 0;
				//_OnChangeTab();
			}
		}
		else
			_tabIdx = -1;

		GameEvents.onLanguageChanged += _OnLanguageChanged;
	}

	protected override void OnClose()
	{
		GameEvents.onLanguageChanged -= _OnLanguageChanged;
	}
	protected override void OnUpdate()
	{
		if (_OnSmartTabUpdateDelegate == null)
			return;

		int index = 0;
		_buttons.ForEach(b => _OnSmartTabUpdateDelegate(index++, b) );
	}

	/// <summary>
	/// 탭 초기화.
	/// </summary>
	/// <param name="tabIdx">처음 열릴 탭 지정.</param>
	/// <param name="overrideChangeCb">인스펙터에서 지정하는 대신 스크립트에서 지정하는 Tab Change 콜뱁.</param>
	/// <param name="notifyInitialChange">Setup에 의해 발생한 Tab Change콜백을 동작시킬것인가</param>
	public void Setup(int tabIdx, EventDelegate.Callback overrideChangeCb = null, bool notifyInitialChange = false)
	{
		if (overrideChangeCb != null)
		{
			onTabChanged.Clear();
			onTabChanged.Add(new EventDelegate(overrideChangeCb));
		}
		SetTabIdx(tabIdx, notifyInitialChange);
	}

	/// <summary>
	/// 탭 초기화.
	/// </summary>
	/// <param name="tabIdx">처음 열릴 탭 지정.</param>
	/// /// <param name="defs">스크립트에 의한 탭 정의.</param>
	/// <param name="overrideChangeCb">인스펙터에서 지정하는 대신 스크립트에서 지정하는 Tab Change 콜뱁.</param>
	/// <param name="notifyInitialChange">Setup에 의해 발생한 Tab Change콜백을 동작시킬것인가</param>
	public void Setup(int tabIdx, OldTabDef[] defs, EventDelegate.Callback overrideChangeCb = null, bool notifyInitialChange = false)
	{
		_tabDefs = defs;
		int tabDefCnt = (_tabDefs == null) ? 0 : _tabDefs.Length;

		for (int i = 0; i < _buttons.Length; i++)
		{
			bool activate = (i < tabDefCnt);
			_buttons[i].gameObject.SetActive(activate);
			if (activate)
			{
				if (_buttons[i]._frame != null && defs[i].spName != null)
					_buttons[i]._frame.spriteName = defs[i].spName;
				if (defs[i].label != null)
					_buttons[i].SetText(defs[i].label);
			}
		}

		if (_splitters != null)
		{
			for (int i = 0; i < _splitters.Length; i++)
			{
				bool activate = (i < tabDefCnt - 1);
				_splitters[i].SetActive(activate);
			}
		}

		if (!_rightAlignHasSetup)
			_SetupRightAlignContext();

		if (_rightAlign && _buttonXInterval > 0)
		{
			for (int i = 0; i < _buttons.Length; i++)
			{
				float xOffset = (_buttons.Length - tabDefCnt + i) * _buttonXInterval;
				_buttons[i].transform.localPosition = _button0Pos + new Vector3(xOffset, 0, 0);
			}
		}

		if (overrideChangeCb != null)
		{
			onTabChanged.Clear();
			onTabChanged.Add(new EventDelegate(overrideChangeCb));
		}

		SetTabIdx(tabIdx, notifyInitialChange);
	}

	void _OnChangeTab(bool notify = true)
	{
		for (int i = 0; i < _buttons.Length; i++)
		{
			UISmartButton bt = _buttons[i];
			if (bt == null)
				continue;
			if (i == _tabIdx)
			{
				if(_useColor)
					bt.SetColor(_selectedColor);
				bt.Select(true);
			}
			else
			{
				if(_useColor)
					bt.SetColor(_normalColor);
				bt.Select(false);
			}
		}

		if (notify)
		{
			current = this;
			try
			{
				EventDelegate.Execute(onTabChanged);
			}
			finally
			{
				current = null;
			}
		}
	}

	void OnButtonClick()
	{
		int idx = ArrayUtil.IndexOf(_buttons, UISmartButton.current);
		if (idx == -1)
		{
			FrDebug.Assert(false);
			return;
		}
		
		_tabIdx = idx;
		
		_OnChangeTab();
	}

	public void SetTabIdx(int idx, bool notifyThisChange = true)
	{
		if (_buttons == null || idx < 0 || _buttons.Length <= idx)
		{
			FrDebug.Assert(false);
			return;
		}

		_tabIdx = idx;

		_OnChangeTab(notifyThisChange);
	}

	void _SetupRightAlignContext()
	{
		_rightAlignHasSetup = true;

		if (_rightAlign && _buttons.Length >= 2 && _buttons[0] != null && _buttons[1] != null)
		{
			_button0Pos = _buttons[0].transform.localPosition;
			_buttonXInterval = _buttons[1].transform.localPosition.x - _button0Pos.x;
		}
	}

	void _OnLanguageChanged()
	{
		_RefreshLabels();
	}

	void _RefreshLabels()
	{
		int tabDefCnt = (_tabDefs == null) ? 0 : _tabDefs.Length;

		for (int i = 0; i < _buttons.Length; i++)
		{
			if (i < tabDefCnt)
			{
				if (_tabDefs[i].labelCb != null)
				{
					_tabDefs[i].label = _tabDefs[i].labelCb();
					_buttons[i].SetText(_tabDefs[i].label);
				}
					
			}
		}

	}

}
