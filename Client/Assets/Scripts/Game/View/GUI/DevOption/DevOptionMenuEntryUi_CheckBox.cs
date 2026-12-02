using UnityEngine;
using System.Collections;

public class DevOptionMenuEntryUi_CheckBox : DevOptionMenuEntryUi
{
	public UISmartButton _button;
	public UILabel _caption;

	System.Action<bool> _onValueChange;

	public void Setup(string caption, bool enable, bool value, System.Action<bool> onValueChange)
	{
		_caption.text = caption;
		_button.buttonEnabled = enable;
		_button.Select(value);

		_onValueChange = onValueChange;

		_button.SetClickHandler(new EventDelegate.Callback(OnClickBt));
	}

	void OnClickBt()
	{
		UISmartButton.current.Select(!UISmartButton.current.IsSelected());

		_onValueChange(UISmartButton.current.IsSelected());
	}
}
