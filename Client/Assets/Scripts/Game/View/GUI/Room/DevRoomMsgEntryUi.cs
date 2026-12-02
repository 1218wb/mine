using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DevRoomMsgEntryUi : UIListEntry
{

	public UILabel _msgLabel;

	public void Setup(string msg)
	{
		_msgLabel.text = msg;
	}
}
