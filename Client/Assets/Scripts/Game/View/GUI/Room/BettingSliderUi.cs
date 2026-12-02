using Game.View.GUI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BettingSliderUi : UiCtrlT<BettingSliderUiParam, BettingSliderUiResult>
{
	public UISlider _slider;
	public UISlider _shortcutButtonSlider;
	public UILabel _curMoney;
	public UILabel[] _gradations; // 8분의 2, 5, 8 지점
	public UISmartButton _allInBt;
	public UISmartButton[] _shortcutButtons;

	long _money;
	List<long> _snapList;
	bool _isFistUpdate = true;

	protected override void OnTest()
	{
		_uiParam = new BettingSliderUiParam()
		{
			MaxMoney = 1234567890123456789,
			MinMoney = 100,
		};
		_uiParam.BetButtonInfos = new List<BetButtonInfo>();
		_uiParam.BetButtonInfos.Add(new BetButtonInfo() { Type = BetButtonType.X2, Label = "RAISE 2X", Amount = 300000000000000000 });
		_uiParam.BetButtonInfos.Add(new BetButtonInfo() { Type = BetButtonType.X4, Label = "RAISE 4X", Amount = 600000000000000000 });
		_uiParam.BetButtonInfos.Add(new BetButtonInfo() { Type = BetButtonType.AllIn, Label = "ALL IN", Amount = 600000000000000000 });
	}

	protected override void OnUpdate()
	{
		if(_isFistUpdate)
		{
			_isFistUpdate = false;
			_shortcutButtonSlider.thumb.GetComponentsInChildren<UIEventListener>().ForEach(l  => Object.Destroy(l)); // 슬라이드 기능 끔.
		}
	}

	protected override void OnInit()
	{
		_money = _uiParam.MinMoney;
		refreshCurMoneyLb();

		_snapList = MoneySliderUtil.BuildSnapList(_uiParam.BigBlind, _uiParam.MinMoney, _uiParam.MaxMoney);
		for (int i = 0; i < _uiParam.BetButtonInfos.Count - 1; i++)// 마지막 인덱스는 AllIn이므로 제외
		{
			var bbi = _uiParam.BetButtonInfos[i];
			if (_snapList.IndexOf(bbi.Amount) == -1)
				sortedInsert(_snapList, bbi.Amount);
		}

		_slider.value = 0;
		_slider.numberOfSteps = _snapList.Count; // ex) 0, 1, 2, 3, 4, 5

		_gradations[0].text = MoneySliderUtil.DetermineSliderGradationLabel(_snapList, 0.25f, _uiParam.BigBlind);
		_gradations[1].text = MoneySliderUtil.DetermineSliderGradationLabel(_snapList, 5f / 8, _uiParam.BigBlind);
		_gradations[2].text = MoneySliderUtil.DetermineSliderGradationLabel(_snapList, 1f, _uiParam.BigBlind);

		int shortcutIdx = 0;
		for (int i = 0; i < _uiParam.BetButtonInfos.Count-1; i++) // 마지막 인덱스는 AllIn이므로 제외
		{
			var bbi = _uiParam.BetButtonInfos[i];
			
			if(shortcutIdx == 0)
			{
				var slider = _shortcutButtonSlider;
				slider.value = MoneySliderUtil.MoneyToSliderValue(_snapList, bbi.Amount);
			}
			var thumbBt = _shortcutButtons[shortcutIdx];
			thumbBt._label.text = bbi.Label;
			shortcutIdx++;
		}
		for (int i = shortcutIdx; i < _shortcutButtons.Length; i++)
			_shortcutButtons[i].SetActiveEx(false);
	}

	void sortedInsert(List<long> list, long val)
	{
		for (int i = 0; i < list.Count; i++)
			if (list[i] > val)
			{
				list.Insert(i, val);
				return;
			}
		list.Insert(list.Count, val);
	}

	public void CloseWithMoney()
	{
		BetButtonType betBtType = BetButtonType.None;
		for (int i = 0; i < _uiParam.BetButtonInfos.Count; i++)
		{
			if (_uiParam.BetButtonInfos[i].Amount == _money)
				betBtType = _uiParam.BetButtonInfos[i].Type;
		}

		var result = new BettingSliderUiResult() { btId = ButtonId.OK, Money = _money, BetBtType = betBtType };
		Close(result);
	}


	public void OnClickAllIn()
	{
		_slider.value = 1;
	}

	public void OnClickShortcut()
	{
		int idx = _shortcutButtons.IndexOf(UISmartButton.current);
		if(idx != -1)
		{
			long money = _uiParam.BetButtonInfos[idx].Amount;
			_slider.value = MoneySliderUtil.MoneyToSliderValue(_snapList, money);
		}
	}

	public void OnChangeSlider()
	{
		if (!_isFistUpdate)
			SoundManager.Instance.PlaySoundClip(CachedSounds.Stage_Slide.Clip);

		_money = MoneySliderUtil.SliderValueToMoney(_snapList, _slider.value);
		refreshCurMoneyLb();
	}

	public void OnClickUp()
	{
		int index = MoneySliderUtil.SliderValueToSnapIndex(_snapList, _slider.value);
		if (index < _snapList.Count)
			index++;
		_slider.value = MoneySliderUtil.SnapIndexToSliderValue(_snapList, index);
	}

	public void OnClickDown()
	{
		int index = MoneySliderUtil.SliderValueToSnapIndex(_snapList, _slider.value);
		if (index > 0)
			index--;
		_slider.value = MoneySliderUtil.SnapIndexToSliderValue(_snapList, index);
	}

	void refreshCurMoneyLb()
	{
		_curMoney.text = "$" + _money.ToMoneyStringKMBT();
	}
}

public class BettingSliderUiParam : UiParam
{
	public long MaxMoney;
	public long MinMoney;
	public long BigBlind;
	public List<BetButtonInfo> BetButtonInfos;
}

public class BettingSliderUiResult : UiResult
{
	public BetButtonType BetBtType = BetButtonType.None;
	public long Money;

}