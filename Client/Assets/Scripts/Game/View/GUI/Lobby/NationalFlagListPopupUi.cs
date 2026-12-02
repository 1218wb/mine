using Basis.CDB;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{

	public class NationalFlagListPopupUi : UiCtrlT<NationalFlagListPopupUiParam, NationalFlagListPopupUiResult>
	{
		public UIListView _listView;

		int _selectedNo;

		CountryCodeDef[] _countryCodeDefs;

		protected override void OnInit()
		{
			_selectedNo = _uiParam.currCountryNo;

			_countryCodeDefs = CountryCodeCDB.Instance.GetAllDefs();

			_countryCodeDefs.Sort((a, b) =>
			{
				return a.Code.CompareTo(b.Code);
			});

			_listView.Init(_countryCodeDefs.Length, onUpdateEntryUi, null, onClickEntryUi, false);
		}

		void onUpdateEntryUi(GameObject go, int index)
		{
			NationalFlagEntryUi entryUi = go.GetComponent<NationalFlagEntryUi>();
			entryUi.Setup(_countryCodeDefs[index].Id);
		}

		void onClickEntryUi(GameObject go, int index)
		{
			_selectedNo = _countryCodeDefs[index].Id;

			Close(new NationalFlagListPopupUiResult() { btId = ButtonId.OK, SelectedCountryNo = _selectedNo });
		}

	}

	public class NationalFlagListPopupUiParam : UiParam
	{
		public int currCountryNo;
	}
	public class NationalFlagListPopupUiResult : UiResult
	{
		public int SelectedCountryNo;
	}

}