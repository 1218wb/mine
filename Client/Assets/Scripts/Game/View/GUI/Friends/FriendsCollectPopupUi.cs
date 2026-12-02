using Game.Entity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FriendsCollectPopupUi : UiCtrlT<FriendsCollectPopupUiParam>
{
	public UILabel _basicRewards;

	public UILabel _totalMoney;

	public TweenNumber _rwMoneyTweenNumber;
	public TweenNumber _myMoneyTweenNumber;

	[Header("[테스트 가능값들]")]
	public long _testBasicReward = 1234567;
	public long _PlayerMoney = 1000000000;

	bool _useTestValue = false;

	protected override void OnTest()
	{
		_useTestValue = true;
		_uiParam = new FriendsCollectPopupUiParam() { BasicReward = _testBasicReward };
	}
	protected override void OnInit()
	{
		if (!_useTestValue)
		{
			_PlayerMoney = PlayerManager.Instance.PlayerStatus.Money;
		}

		_basicRewards.text = NumberFormatter(_uiParam.BasicReward);
		_totalMoney.text = NumberFormatter(_PlayerMoney - _uiParam.BasicReward);

		_rwMoneyTweenNumber.from = _uiParam.BasicReward;
		_rwMoneyTweenNumber.to = 0;

		_myMoneyTweenNumber.from = _PlayerMoney - _uiParam.BasicReward;
		_myMoneyTweenNumber.to = _PlayerMoney;

		_rwMoneyTweenNumber.NumberFormatter = NumberFormatter;
		_myMoneyTweenNumber.NumberFormatter = NumberFormatter;
	}

	string NumberFormatter(long n)
	{
		return "$" + I18N.Number(n);
	}

}


public class FriendsCollectPopupUiParam : UiParam
{
	public long BasicReward;
}