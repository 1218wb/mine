#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;

public enum DevOptionMenuType
{
	CheckBox
}

public class DevOptionMainUi : UiCtrl
{
	public DevOptionMenuEntryUi_CheckBox _checkBoxTempl;
	public DevOptionMenuEntryUi_DropList _dropListTempl;
	public DevOptionMenuEntryUi_Radio _radioTempl;
	public DevOptionMenuEntryUi_OneButton _oneButtonTempl;
	public DevOptionMenuEntryUi_InputBox _inputBoxTempl;
	public DevOptionMenuEntryUi_Label _labelTempl;

	public UISmartTab _tab;

	protected override void OnTest()
	{
	}

	protected override void OnInit()
	{
		_tab.currIdx = _currTab;
	}

	static int _currTab = 0;

	protected override void OnClose()
	{
		_currTab = _tab.currIdx;
		base.OnClose();
	}
}
