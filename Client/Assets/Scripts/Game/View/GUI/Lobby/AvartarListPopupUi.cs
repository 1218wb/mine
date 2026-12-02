using Basis.CDB;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class AvartarListPopupUi : UiCtrlT<AvartarListPopupUiParam, AvartarListPopupUiResult>
	{
		public UIListView _avartarListView;
		int _selectedNo = 0;

		protected override void OnInit()
		{
			_selectedNo = _uiParam.currAvartarNo;

			_avartarListView.Init(MiscCDB.Instance.NumOfPortraits, onUpdateAvartarEntryUi, null, onClickAvartarEntryUi, false);
		}
		protected override void OnClose()
		{
		}

		void onUpdateAvartarEntryUi(GameObject go, int index)
		{
			int avartarNo = index + 1;
			AvartarEntryUi entryUi = go.GetComponent<AvartarEntryUi>();

			entryUi.Setup(ResourcesPath.PortraitRootDir + "Avartar " + avartarNo, avartarNo == _selectedNo);
		}

		void onClickAvartarEntryUi(GameObject go, int index)
		{
			_selectedNo = index + 1;
			_avartarListView.Refresh();

			OnClickSave();
		}

		public void OnClickSave()
		{
			Close(new AvartarListPopupUiResult() { btId = ButtonId.OK, SelectedAvartarNo = _selectedNo });
		}
	}


	public class AvartarListPopupUiParam : UiParam
	{
		public int currAvartarNo;
	}

	public class AvartarListPopupUiResult : UiResult
	{
		public int SelectedAvartarNo;
	}
}