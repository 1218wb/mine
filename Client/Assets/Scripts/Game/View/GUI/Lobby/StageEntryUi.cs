using Basis.CDB;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class StageEntryUi : UIListEntry
	{
		public UILabel _title;
		public UILabel _minBuyIn;
		public GameObject _stakesRoot;
		public UILabel _stakes;
		public GameObject _recommandRoot;
		public GameObject _lockerRoot;
		[Header("[잠금시 컬러 - SmartButton의 darkTweenTarget 오브젝트들만 적용됨]")]
		public Color _colorOnLock;
		public UILabel _minLv;
		public GameObject _flash;
		public UISprite[] _tableSprites;

		UISmartButton _button;

		private void Awake()
		{
			_button = GetComponent<UISmartButton>();
		}

		public void Setup(StageDef stageDef, bool isRecommanded, bool isLocked)
		{
			string tableSpriteName = "Table" + stageDef.Id;
			foreach (UISprite sp in _tableSprites)
				sp.spriteName = tableSpriteName;

			_title.text = stageDef.Name;

			_minBuyIn.text = "$" + I18N.ToMoneyStringKMBT(stageDef.MinBuyIn);

			_stakesRoot.SetActiveEx(!isLocked);
			_stakes.text = $"${I18N.ToMoneyStringKMBT(stageDef.SmallBlind)}/${I18N.ToMoneyStringKMBT(stageDef.SmallBlind * 2)}";

			_recommandRoot.SetActiveEx(isRecommanded);
			_flash.SetActiveEx(isRecommanded);

			_lockerRoot.SetActiveEx(isLocked);

			if (isLocked)
			{
				_button.DoDarken(_colorOnLock);
				_button.buttonEnabled = false;
			}
			else
			{
				_button.DoLighten();
				_button.buttonEnabled = true;
			}
			_minLv.text = "Lv. " + stageDef.MinLv;
		}
	}
}