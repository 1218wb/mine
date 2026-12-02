using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{

	public class AvartarEntryUi : UIListEntry
	{
		public UITexture _picture;
		public GameObject _selected;

		public void Setup(string resPath, bool selected)
		{
			_picture.Load(resPath);
			_selected.SetActiveEx(selected);
		}
	}

}