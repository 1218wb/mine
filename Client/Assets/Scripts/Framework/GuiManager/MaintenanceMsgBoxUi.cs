#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;
using System.Text.RegularExpressions;

public class MaintenanceMsgBoxUi : UiCtrlT<MaintenanceMsgBoxUiParam>
{
	public UILabel _timeRange;
	public UILabel _detailMsg;
	public UIScrollView _scrollView;

	override protected void OnTest()
	{
		_uiParam = new MaintenanceMsgBoxUiParam(0, 0, "MESSAGE\nMESSAGE\nMESSAGE\nMESSAGE\nMESSAGE\nMESSAGE\nMESSAGE\nMESSAGE\nMESSAGE\nMESSAGE\nMESSAGE\n");
	}

	override protected void OnInit()
	{
		_timeRange.text = DateUtil.FormatTime_HHMM(_uiParam.timeFrom)
									+ " ~ " + DateUtil.FormatTime_HHMM(_uiParam.timeTo);

		_detailMsg.text = _uiParam.detailMsg;
		_scrollView.ResetPosition();
		if (_scrollView.verticalScrollBar)
			_scrollView.verticalScrollBar.value = 0;
	}

	public void OnClickShowCafe()
	{
	}
}

public class MaintenanceMsgBoxUiParam : UiParam
{
	public long timeFrom;
	public long timeTo;
	public string detailMsg;

	public MaintenanceMsgBoxUiParam(long timeFrom, long timeTo, string detailMsg)
	{
		this.timeFrom = timeFrom;
		this.timeTo = timeTo;
		this.detailMsg = detailMsg;
	}
}
