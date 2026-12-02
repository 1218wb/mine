using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DevOptionMenuEntryUi_Label : DevOptionMenuEntryUi
{
	public UILabel _caption;

	public UILabel Setup(string caption)
	{
		_caption.text = caption;
		return _caption;
		
	}
}
