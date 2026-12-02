using UnityEngine;
using System.Collections;

public class MsgBoxUi : UiCtrlT<MsgBoxUiParam>
{
	public GameObject _okBt;
	public GameObject _cancelBt;
	public GameObject _okBt2;
    public GameObject _closeBt;
	public UILabel _titleLb;
	public UILabel _msgLb;
	public UILabel _okLb;
	public UILabel _okLb2;
	public UILabel _cancelLb;
	public UILabel _autoRetryMsg; // SystemMsgBox에만 존재.
	public UIScrollView _msgScrollView; // 일부 MsgBox만 존재.

	[System.NonSerialized]
	public System.Action<LazyUpdateType, UILabel> onLazyUpdate;
	float _autoRetryTimer = 0;

	public static MsgBoxUi Show(string msg, MsgBoxType type = MsgBoxType.Ok, string[] custumBtLabels = null)
	{
		return GuiManager.Instance.ShowMsgBox(I18N.Translate("NOTICE"), msg, type, custumBtLabels) as MsgBoxUi;
	}
	public static MsgBoxUi Show(string title, string msg, MsgBoxType type = MsgBoxType.Ok, string[] custumBtLabels = null)
	{
		return GuiManager.Instance.ShowMsgBox(title, msg, type, custumBtLabels) as MsgBoxUi;
	}

	override protected void OnInit()
	{
		_ShowOrHideTutorialSkipButton(false);

		//_uiParam = _param as MsgBoxUiParam;
		if (_uiParam != null)
		{
			if((_uiParam.msgBoxType & MsgBoxType.Ok) != 0)
			{
				NGUITools.SetActive(_okBt, false);
				NGUITools.SetActive(_cancelBt, false);
				NGUITools.SetActive(_okBt2, true);
				if (_uiParam.custumBtLabels != null)
					_okLb2.text = _uiParam.custumBtLabels[0];
			}
			else if((_uiParam.msgBoxType & MsgBoxType.OkCancel) != 0)
			{
				NGUITools.SetActive(_okBt, true);
				NGUITools.SetActive(_cancelBt, true);
				NGUITools.SetActive(_okBt2, false);

				if (_uiParam.custumBtLabels != null)
				{
					_okLb.text = _uiParam.custumBtLabels[0];
					_cancelLb.text = _uiParam.custumBtLabels[1];
				}
			}
			else if((_uiParam.msgBoxType & MsgBoxType.YesNo) != 0)
			{
				NGUITools.SetActive(_okBt, true);
				NGUITools.SetActive(_cancelBt, true);
				NGUITools.SetActive(_okBt2, false);
				_okLb.localizeKey = I18N.Translate("YES");
				_cancelLb.localizeKey = I18N.Translate("NO");

				if (_uiParam.custumBtLabels != null)
				{	
					_okLb.text = _uiParam.custumBtLabels[0];
					_cancelLb.text = _uiParam.custumBtLabels[1];
				}
			}
			else if ((_uiParam.msgBoxType & MsgBoxType.Bt1Bt2) != 0)
			{
				NGUITools.SetActive(_okBt, true);
				NGUITools.SetActive(_cancelBt, true);
				NGUITools.SetActive(_okBt2, false);
				_okLb.localizeKey = I18N.Translate("YES");
				_cancelLb.localizeKey = I18N.Translate("NO");

				if (_uiParam.custumBtLabels != null)
				{
					_okLb.text = _uiParam.custumBtLabels[0];
					_cancelLb.text = _uiParam.custumBtLabels[1];
				}
			}

			if ((_uiParam.msgBoxType & MsgBoxType.LeftAlign) != 0)
			{
				_msgLb.alignment = NGUIText.Alignment.Left;
			}

			FrUtil.SetActive(_closeBt, (_uiParam.msgBoxType & MsgBoxType.CloseButton) != 0);

			if (_uiParam.title != null && _titleLb != null)
				_titleLb.text = _uiParam.title;

			_msgLb.text = _uiParam.msg;

			if (_msgScrollView != null)
			{
				//_msgScrollView.ResetPosition();
				//_msgScrollView.preventDangling
			}
		}
	}

	protected override void OnClose()
	{
		_ShowOrHideTutorialSkipButton(true);
	}

	protected override void OnUpdate()
	{
		if (_autoRetryTimer != 0)
		{
			_autoRetryTimer = Mathf.Max(0, _autoRetryTimer - RealTime.deltaTime);
			if (_autoRetryMsg)
			{
				_autoRetryMsg.gameObject.SetActive(true);
				_autoRetryMsg.text = string.Format(I18N.Translate("RETRY_SECONDS"), Mathf.CeilToInt(_autoRetryTimer));
			}
			if (_autoRetryTimer == 0)
				OnClickOK();
		}
	}

	protected override void OnLazyUpdate(LazyUpdateType lazyType)
	{
		if (onLazyUpdate != null)
			onLazyUpdate(lazyType, _msgLb);
	}
	public void OnClickOK()
	{
		Close(new UiResult(ButtonId.OK));
	}

	public void OnClickCancel()
	{
		Close(new UiResult(ButtonId.Cancel));
	}


	public void SetAutoRetry(float timeout)
	{
		_autoRetryTimer = timeout;
	}

	protected override bool OnEscapeKey()
	{
		// 팝업의 EscapeKey기본처리는 'Close', 'Cancel'버튼이 있는 경우 Cancel동작으로 Ui를 Close시키는 것이나
		// IgnoreEscapeKey옵션이 있는 경우 처리하지 않는다.
		if ((_uiParam.msgBoxType & MsgBoxType.IgnoreEscapeKey) != 0)
		{
			MainFrame.showQuitAppMsgBoxByEscapeKey = true;
			return true;
		}
		
		//return base.OnEscapeKey();
		// msgbox type 이 ok 이면 escape 시킨다.
		if(_uiParam.msgBoxType == MsgBoxType.Ok)
		{
			Close();
			return true;
		}

		// msgbox type이 ok , cacel 이면 cancel 로 escape 시킨다.
		if (_uiParam.msgBoxType == MsgBoxType.OkCancel)
		{
			Close(new UiResult(ButtonId.Cancel));
			return true;
		}

		// msgbox type이 yes, no 이면 cancel 로 escape 시킨다
		if (_uiParam.msgBoxType == MsgBoxType.YesNo)
		{
			Close(new UiResult(ButtonId.Cancel));
			return true;
		}

		// msgbox type이 bt1bt2 이면 bt1은 ok로 bt2는 cancel로 처리하기 때문에
		// Close 로 escape 시킨다
		if ((_uiParam.msgBoxType & MsgBoxType.Bt1Bt2) != 0)
		{
			Close(new UiResult(ButtonId.Close));
			return true;
		}

		return false;
	}

	// 튜토리얼이 진행중이라면 MsgBox가 뜰땐 Skip버튼을 감춘다.
	// Skip시 꼬이는 걸 방지하는 차원이다.
	void _ShowOrHideTutorialSkipButton(bool show)
	{
		//TutorialManager mgr = TutorialManager.Instance;
		//if (mgr == null || !mgr.HasActiveTutorial())
		//	return;

		//if (mgr._mainUi != null)
		//	mgr._mainUi.ShowOrHideSkipBt(show);
	}
}

public class MsgBoxUiParam : UiParam
{
	public MsgBoxType msgBoxType;
	public string title;
	public string msg;
	public string[] custumBtLabels;

	public MsgBoxUiParam(string title, string msg, MsgBoxType type, string[] custumBtLabels = null)
	{
		msgBoxType = type;
		this.title = title;
		this.msg = msg;
		this.custumBtLabels = custumBtLabels;
	}

	public MsgBoxUiParam(string msg, MsgBoxType type, string[] custumBtLabels = null)
	{
		msgBoxType = type;
		this.title = null;
		this.msg = msg;
		this.custumBtLabels = custumBtLabels;
	}
}
