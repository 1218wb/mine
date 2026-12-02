using UnityEngine;
using System.Collections;

public class DevOptionMenuEntryUi_DropList : DevOptionMenuEntryUi
{
	public UISmartButton _button;
	public UILabel _caption;
	public UIPopupList _popupList;
	public UILabel _value;

	System.Action<string> _onValueChange;

	public void Setup(string caption, bool enabled, string[] items, string selected, System.Action<string> onValueChange)
	{
		_caption.text = caption;

		foreach (string item in items)
			_popupList.AddItem(item);

		_button.buttonEnabled = enabled;
		_button.SetClickHandler(new EventDelegate.Callback(delegate()
			{
				_popupList.Show();
			}));

		_popupList.value = selected;
		_value.text = selected;

		_onValueChange = onValueChange;

		_popupList.onChange.Clear();
		_popupList.onChange.Add(new EventDelegate(delegate()
			{
				_value.text = _popupList.value;
				_onValueChange(_popupList.value);
			}));
		
	}
}
