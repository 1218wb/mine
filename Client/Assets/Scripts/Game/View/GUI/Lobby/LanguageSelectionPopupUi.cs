using Basis.CDB;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	/// <summary>
	/// 언어선택창. 언어 변경 후 확인을 터치시 타이틀 창으로 이동한다.
	/// </summary>
	public class LanguageSelectionPopupUi : UiCtrl
	{
		public LanguageSelectionButton[] _langButtons;

		LangType[] _langTypes = new LangType[] { LangType.ENG, LangType.KOR, LangType.ARA };
		LangType _selectedLang = LangType.ENG;

		protected override void OnInit()
		{
			for (int i = 0; i < _langTypes.Length; i++)
			{
				var button = _langButtons[i];
				button._caption.text = LangTypeS.values[(int)_langTypes[i]];
				button._button.SetClickHandler(OnClickLangButtons);
			}

			LangType curLang = DeviceConfig.Instance.Lang;
			if (!_langTypes.Contains(curLang))
			{
				curLang = LangType.ENG;
			}

			_selectedLang = curLang;

			updateButtons();
		}

		void updateButtons()
		{
			for (int i = 0; i < _langTypes.Length; i++)
			{
				bool isCurLang = (_langTypes[i] == _selectedLang);
				var button = _langButtons[i];
				
				button._button.Select(isCurLang);
			}
		}

		void OnClickLangButtons()
		{
			int btIdx = _langButtons.FindIndex(b => b._button == UISmartButton.current);
			if (btIdx == -1)
				return;
			
			if(_selectedLang != _langTypes[btIdx])
			{
				_selectedLang = _langTypes[btIdx];
				updateButtons();
			}
		}

		public void OnClickOK()
		{
			Close();

			if(_selectedLang != DeviceConfig.Instance.Lang)
			{
				DeviceConfig.Instance.Lang = _selectedLang;
				DeviceConfig.Save();
				I18N.ChangeLanguage(_selectedLang);
				MainFrame.Instance.MoveToTitleScene();
			}
		}
	}

}