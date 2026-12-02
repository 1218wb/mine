using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{

	public class NationalFlagEntryUi : UIListEntry
	{
		public UISprite _flag;

		public void Setup(int code)
		{
			_flag.spriteName = code.ToString();
		}
	}

}