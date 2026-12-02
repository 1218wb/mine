using UnityEngine;
using System.Collections;

public class DevOptionMenuEntryUi_OneButton : DevOptionMenuEntryUi
{
	public UISmartButton _button;
	public UILabel _caption;
	
	public void Setup(string caption, bool enabled, CallbackType onClick)
	{
		_caption.text = caption;
		_button.buttonEnabled = enabled;
		_button.SetClickHandler(new EventDelegate.Callback(onClick));
	}
}
