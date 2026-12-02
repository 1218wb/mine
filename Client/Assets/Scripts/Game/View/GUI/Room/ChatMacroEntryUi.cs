using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{

	public class ChatMacroEntryUi : UIListEntry
	{
		public UILabel _label;

		public void Setup(string label)
		{
			_label.text = label;
		}
	}

}