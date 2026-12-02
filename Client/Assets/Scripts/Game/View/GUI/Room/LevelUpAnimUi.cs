using Basis.CDB;
using Game.Entity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LevelUpAnimUi : UiCtrl
{
	public UILabel _rewards;
	public UILabel _rewardsOverlay;
	public UILabel _totalMoney;

	public TweenNumber _rwMoneyTweenNumber;
	public TweenNumber _myMoneyTweenNumber;

	[Header("[테스트 가능값들]")]
	public int _PlayerLv = 20;
	public long _PlayerMoney = 1000000000;

	bool _useTestValue = false;

	protected override void OnTest()
	{
		_useTestValue = true;
		
	}
	protected override void OnInit()
	{
		var ps = PlayerManager.Instance.PlayerStatus;
		if(!_useTestValue)
		{
			_PlayerLv = ps.Lv;
			_PlayerMoney = ps.Money;
		}

		LevelDef def = LevelCDB.Instance.GetDef(_PlayerLv);

		_rewards.text = NumberFormatter(def.Rewards);
		_rewardsOverlay.text = NumberFormatter(def.Rewards);
		_totalMoney.text = NumberFormatter(_PlayerMoney - def.Rewards);

		_rwMoneyTweenNumber.from = def.Rewards;
		_rwMoneyTweenNumber.to = 0;

		_myMoneyTweenNumber.from = _PlayerMoney - def.Rewards;
		_myMoneyTweenNumber.to = _PlayerMoney;

		_rwMoneyTweenNumber.NumberFormatter = NumberFormatter;
		_myMoneyTweenNumber.NumberFormatter = NumberFormatter;

	}

	public void ChangeToCenterPivot(UIWidget widget)
	{
		widget.pivot = UIWidget.Pivot.Center;
	}

	string NumberFormatter(long n)
	{
		return "$" + I18N.Number(n);
	}
	

	protected override void OnClose()
	{
	}
}
