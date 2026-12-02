using UnityEngine;
using System.Collections;

public class DevOptionMenuEntryUi_InputBox : DevOptionMenuEntryUi
{
	public UILabel _caption;
	public UIInput _input;

	public void Setup(string caption, bool enabled, string value, System.Action<string> onChange)
	{
		_caption.text = caption;
		_input.value = value;
		_input.onSubmit.Clear();
		_input.onSubmit.Add(new EventDelegate(delegate()
			{
				onChange(_input.value);
			}));
		_input.onChange.Clear();
		_input.onChange.Add(new EventDelegate(delegate()
		{
			onChange(_input.value);
		}));
	}
}
