#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;
using System.Text.RegularExpressions;

public class ExceptionMsgBoxUi : UiCtrlT<ExceptionMsgBoxUiParam>
{
	public UIWidget _smallFrameRoot;
	public UIWidget _bigFrameRoot;

	public UILabel _title;
	public UILabel _title2; // big frame용
	public UILabel _msg;
	public UILabel _msg2; // big frame용
	public UILabel _stackTrace;
	public UIScrollView _scrollView;
	public UISmartButton[] _supressMsgBt;

	bool _supressSameErrorMsg = false; // true시 다음부턴 같은 에러 메시지를 띄우지 않는다. (예외메시지는 항상 띄움)

	public LogType logType
	{
		get
		{
			return _uiParam.logType;
		}
	}
	override protected void OnTest()
	{
		_uiParam = new ExceptionMsgBoxUiParam(LogType.Exception, "Test", "Msg", "Stack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\nStack\n");
	}

	override protected void OnInit()
	{
		_smallFrameRoot.gameObject.SetActive(true);
		_bigFrameRoot.gameObject.SetActive(false);

		if (_uiParam.logType == LogType.Error)
		{
			_bigFrameRoot.color = _smallFrameRoot.color = new Color(255, 255, 0);
			_supressMsgBt[0].Select(false);
			_supressMsgBt[1].Select(false);
			_supressMsgBt[0].gameObject.SetActive(true);
			_supressMsgBt[1].gameObject.SetActive(true);
		}
		else
		{
			_supressMsgBt[0].gameObject.SetActive(false);
			_supressMsgBt[1].gameObject.SetActive(false);
		}

		_title.text = _title2.text = _uiParam.title;
		_msg.text = _msg2.text = Regex.Unescape(_uiParam.msg);
		_stackTrace.color = Color.white;

		// 텍스트가 오른쪽으로 넘치니 File이름부분을 다음 라인으로 넘기고 컬러 추가.
		//
		string newStackTrace = _uiParam.stackTrace.Replace('[', '<').Replace(']', '>'); // 번지수 표현은 ngui가 컬러로 인식하지 않게 기호바꿈

		newStackTrace = newStackTrace.Replace("\n", "[-]\r\n");
		newStackTrace = newStackTrace.Replace(" (at ", "\r\n[CCCCCC]    (at "); // 메시지영역과 파일경로 사이를 \n로 구분
		newStackTrace = newStackTrace.Replace(" in ", "\r\n[CCCCCC]    in ");// at이 아니라 in으로 구분되는 경우도 있음

		newStackTrace = newStackTrace.Replace('\\', '/');

		_stackTrace.text = newStackTrace;
		_scrollView.ResetPosition();
		if(_scrollView.verticalScrollBar)
			_scrollView.verticalScrollBar.value = 0;
	}

	public void OnClickDetailBt()
	{
		_smallFrameRoot.gameObject.SetActive(false);
		_bigFrameRoot.gameObject.SetActive(true);
	}

	public void OnClickCopy()
	{
		string newStackTrace = _uiParam.stackTrace.Replace("\n", "\r\n");

		ClipboardUtil.clipboard = _uiParam.msg + "\r\n\r\n" + newStackTrace;
		GuiManager.Instance.ShowInstantMsg(I18N.Translate("클립보드_복사"));
	}
	public void OnClickSupressMsg()
	{
		_supressSameErrorMsg = !_supressSameErrorMsg;
		for (int i = 0; i < _supressMsgBt.Length; i++)
			_supressMsgBt[i].Select(_supressSameErrorMsg);
	}

	protected override void OnClose()
	{
		if (_supressSameErrorMsg)
			ExceptionUtil.SupressErrorMsg(_uiParam.msg);
	}
}

public class ExceptionMsgBoxUiParam : UiParam
{
	public LogType logType;
	public string title;
	public string msg;
	public string stackTrace;

	public ExceptionMsgBoxUiParam(LogType logType, string title, string msg, string stackTrace)
	{
		this.logType = logType;
		this.title = title;
		this.msg = msg;
		this.stackTrace = stackTrace;
	}
}
