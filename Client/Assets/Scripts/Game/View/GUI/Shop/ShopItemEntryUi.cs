using Basis.CDB;
using Game.Entity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class ShopItemEntryUi : UIListEntry
	{
		public GameObject _hotMark;
		public GameObject _bestMark;

		public UILabel _price;
		public UILabel _rewards;
		public GameObject _bonusRoot;
		public UILabel _bonusRewards;
		public UITexture _itemImage;
		public EventIndicator _eventIndicator;

		public void Setup(ShopDef shopDef, Eventplan_ShopBonus shopEvent, int leagueTierNo)
		{
			PurchaseManager mgr = PurchaseManager.Instance;

			UISmartButton button = GetComponent<UISmartButton>();
			if (!PurchaseManager.Instance.IsReady())
				button.buttonEnabled = false;

				_hotMark.SetActiveEx(shopDef.Recommend == ShopRecommendType.Hot);
			_bestMark.SetActiveEx(shopDef.Recommend == ShopRecommendType.Best);

			//_price.text = "USD " + I18N.Number(shopDef.Price);
			_price.text = mgr.GetLocalizedPriceString(shopDef.ProductId);

			_rewards.text = shopDef.Rewards.ToMoneyStringKMBT();

			long bonus = shopDef.Rewards * shopDef.BonusRewardsPercent[leagueTierNo - 1] / 100;

			_bonusRoot.SetActiveEx(bonus > 0);
			_bonusRewards.text = "$" + bonus.ToMoneyStringKMBT();

			_itemImage.Load(ResourcesPath.ShopImageRootDir + shopDef.IconName);

			_eventIndicator.SetActiveEx(shopEvent != null && shopEvent.MenuIds.Contains(shopDef.Id));
			if(_eventIndicator.isActiveAndEnabled)
				_eventIndicator.Label.text = string.Format(I18N.Translate("EVENT_{0}X"), shopEvent.Multiple);
		}
	}

}