using UnityEngine;
using System.Collections;
using System;

public class InputBoxUiCtrl : UiCtrlT<InputBoxUiParam, InputBoxUiResult>
{
	public GameObject _okBt;
	public GameObject _cancelBt;
	public UILabel _title;
	public UILabel _mainMsg;
	public UILabel _subMsg;
	public UIInput _input;

	string _inputText = string.Empty;

	override protected void OnInit()
	{
		//_uiParam = _param as MsgBoxUiParam;

		if (_uiParam != null)
		{
			if (_uiParam.title != null && _title != null)
				_title.text = _uiParam.title;
			_mainMsg.text = _uiParam.mainMsg;
			_subMsg.text = _uiParam.subMsg;
		}
	}

	public void OnClickOK()
	{
		_inputText = _input.value;
		Close(new InputBoxUiResult(ButtonId.OK, _inputText));
	}

	public void OnSummitInput()
	{
		_inputText = _input.value;
	}
}

public class InputBoxUiParam : UiParam
{
	public MsgBoxType msgBoxType;
	public string title;
	public string mainMsg;
	public string subMsg;

	public InputBoxUiParam(string title, string mainMsg, string subMsg)
	{
		this.title = title;
		this.mainMsg = mainMsg;
		this.subMsg = subMsg;
	}
}

public class InputBoxUiResult : UiResult
{
	public string inputText;

	public InputBoxUiResult()
	{
	}

	public InputBoxUiResult(string btId, string inputText)
		:base(btId)
	{
		this.inputText = inputText;
	}
}
