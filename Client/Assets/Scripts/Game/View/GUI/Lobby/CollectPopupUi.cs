using Game.Entity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CollectPopupUi : UiCtrlT<CollectPopupUiParam>
{
	public UILabel _basicRewards;
	public UILabel _basicRewardsOverlay;
	public UILabel _bonusRewards;
	public UILabel _totalMoney;
	public UIWidget _rewardBonusRoot;
	public TweenNumber _rewardMoneyTweenNumber;
	public TweenNumber _bonusMoneyTweenNumber;
	public TweenNumber _myMoneyTweenNumber;

	[Header("[테스트 가능값들]")]
	public long _testBasicReward = 1234567;
	public long _testBonusReward = 123123;
	public long _PlayerMoney = 1000000000;

	bool _useTestValue = false;

	protected override void OnTest()
	{
		_useTestValue = true;
		_uiParam = new CollectPopupUiParam() { BasicReward = _testBasicReward, BonusReward = _testBonusReward };
	}
	protected override void OnInit()
	{
		if (!_useTestValue)
		{
			_PlayerMoney = PlayerManager.Instance.PlayerStatus.Money;
		}

		_basicRewards.text = NumberFormatter(_uiParam.BasicReward);
		_basicRewardsOverlay.text = NumberFormatter(_uiParam.BasicReward);

		//if (_uiParam.BonusReward == 0)
		//	_rewardBonusRoot.alpha = 0;

		_bonusRewards.text = "+" + NumberFormatter(_uiParam.BonusReward);

		_totalMoney.text = NumberFormatter(_PlayerMoney - _uiParam.BasicReward - _uiParam.BonusReward);

		_rewardMoneyTweenNumber.from = _uiParam.BasicReward;
		_rewardMoneyTweenNumber.to = 0;

		_bonusMoneyTweenNumber.from = _uiParam.BonusReward;
		_bonusMoneyTweenNumber.to = 0;

		_myMoneyTweenNumber.from = _PlayerMoney - _uiParam.BasicReward - _uiParam.BonusReward;
		_myMoneyTweenNumber.to = _PlayerMoney;

		_rewardMoneyTweenNumber.NumberFormatter = NumberFormatter;
		_bonusMoneyTweenNumber.NumberFormatter = NumberFormatter;
		_myMoneyTweenNumber.NumberFormatter = NumberFormatter;
	}

	string NumberFormatter(long n)
	{
		return "$" + I18N.Number(n);
	}

}


public class CollectPopupUiParam : UiParam
{
	public long BasicReward;
	public long BonusReward;
}