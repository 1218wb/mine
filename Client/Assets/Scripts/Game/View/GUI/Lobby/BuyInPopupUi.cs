using Basis.CDB;
using Game.Entity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{

	public class BuyInPopupUi : UiCtrlT<BuyInPopupUiParam, BuyInPopupUiResult>
	{
		public UILabel _stakes;
		public UILabel _buyInRange;
		public UILabel _amount;
		public UISlider _slider;
		public Color _sliderGreenColor = Color.green;
		public Color _sliderRedColor = Color.red;
		public UILabel[] _gradationLabels;
		long _amountVal = 0;

		List<long> _snapList =new List<long>();
		long _myMoney = 0;
		int _myMaxStepIndex = 0;
		int _curStep = 0;
		bool _allowDragSound = false;

		protected override void OnTest()
		{
			_uiParam = new BuyInPopupUiParam();
			_uiParam.MinBuyIn = 100;
			_uiParam.MaxBuyIn = 2000;
			_uiParam.SB = 50;
		}

		protected override void OnInit()
		{
			long BB = _uiParam.SB * 2;
			_stakes.text = $@"${I18N.ToMoneyStringKMBT(_uiParam.SB)}/${I18N.ToMoneyStringKMBT(BB)}";
			_buyInRange.text = $@"${I18N.ToMoneyStringKMBT(_uiParam.MinBuyIn)}/${I18N.ToMoneyStringKMBT(_uiParam.MaxBuyIn)}";
			_amountVal = _uiParam.MinBuyIn;

			_myMoney = PlayerManager.Instance.PlayerStatus.Money;

			for (long i = _uiParam.MinBuyIn; i <= _uiParam.MaxBuyIn; i += BB)
				_snapList.Add(i);
			if (_snapList[_snapList.Count - 1] != _uiParam.MaxBuyIn)
				_snapList.Add(_uiParam.MaxBuyIn);

			_gradationLabels[0].text = "$" + MoneySliderUtil.DetermineSliderGradationLabel(_snapList, 0f, BB);
			_gradationLabels[1].text = "$" + MoneySliderUtil.DetermineSliderGradationLabel(_snapList, 0.5f, BB);
			_gradationLabels[2].text = "$" + MoneySliderUtil.DetermineSliderGradationLabel(_snapList, 1f, BB);
			
			_slider.numberOfSteps = _snapList.Count;

			for (int i = 0; i < _snapList.Count; i++)
			{
				if (_myMoney >= _snapList[i])
					_myMaxStepIndex = i;
			}

			_curStep = _myMaxStepIndex;

			_slider.value = MoneySliderUtil.SnapIndexToSliderValue(_snapList, _curStep);

			updateAmount();

			if (_uiParam.ShowShopIfNoMoney && _myMoney < _uiParam.MinBuyIn)
			{
				NetGetShopStatus net = new NetGetShopStatus();
				net.Send(() =>
				{
					GuiManager.Instance.ShowPopup(UiId.ShopPopupUi, new ShopPopupUiParam(net.msg.LgTierNo));
				});
			}
			
		}

		protected override void OnUpdate()
		{
			_allowDragSound = true;
		}

		public void OnChangeSlider()
		{
			_curStep = MoneySliderUtil.SliderValueToSnapIndex(_snapList, _slider.value);

			if(_allowDragSound)
				SoundManager.Instance.PlaySoundClip(CachedSounds.Stage_Slide.Clip);
			//if (_curStep > _myMaxStepIndex)
			//{
			//	GuiManager.Instance.ShowInstantError(I18N.Translate(LC.CANNOT_EXCEED_YOUR_MONEY));
			//	_curStep = _myMaxStepIndex;
			//	_slider.value = (float)_curStep / STEP;
			//}
			updateAmount();
		}

		public void OnClickMinus()
		{
			if(_curStep > 0)
			{
				--_curStep;
				_slider.value = MoneySliderUtil.SnapIndexToSliderValue(_snapList, _curStep);
				updateAmount();
			}
		}

		public void OnClickPlus()
		{
			if (_curStep < _snapList.Count - 1)
			{
				_curStep++;

				_slider.value = MoneySliderUtil.SnapIndexToSliderValue(_snapList, _curStep);
				updateAmount();
			}
		}

		public void OnClickOK()
		{
			if(_amountVal > _myMoney)
			{
				NetGetShopStatus net = new NetGetShopStatus();
				net.Send(() =>
				{
					Close(new BuyInPopupUiResult() { btId = ButtonId.Cancel });

					GuiManager.Instance.ShowPopup(UiId.ShopPopupUi, new ShopPopupUiParam(net.msg.LgTierNo));
				});
			}
			else
			{
				Close(new BuyInPopupUiResult() { btId = ButtonId.OK, BuyInAmount = _amountVal });
			}
		}

		void updateAmount()
		{
			_amountVal = _snapList[_curStep];
			_amount.text = $@"${I18N.ToMoneyStringKMBT(_amountVal)}";

			Color color = (_amountVal > _myMoney) ? _sliderRedColor : _sliderGreenColor;
			_slider.foregroundWidget.color = color;
			_amount.color = color;
		}
	}

	public class BuyInPopupUiParam : UiParam
	{
		public long SB;
		public long MinBuyIn;
		public long MaxBuyIn;
		public bool ShowShopIfNoMoney;
	}
	public class BuyInPopupUiResult : UiResult
	{
		public long BuyInAmount;
	}

}