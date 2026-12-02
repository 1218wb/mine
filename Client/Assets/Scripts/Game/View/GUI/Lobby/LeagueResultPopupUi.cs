using Basis.CDB;
using Game.Entity;
using Protocol.Entities;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LeagueResultPopupUi : UiCtrlT<LeagueResultPopupUiParam>
{
	public UILabel _rank;
	public UILabel _state;
	public UILabel _prize;
	public UILabel _oldLeagueName;
	public UILabel _newLeagueName;
	
	public UILabel _totalMoney;
	public TweenNumber _rwMoneyTweenNumber;
	public TweenNumber _myMoneyTweenNumber;

	public GameObject[] _trophies;


	protected override void OnTest()
	{
		_uiParam = new LeagueResultPopupUiParam();
		_uiParam.LeagueResult = new LeagueResult() { Tier = 1, NextTier = 1, Prize = 12345678, Rank = 0 };
	}
	protected override void OnInit()
	{
		var result = _uiParam.LeagueResult;
		_rank.text = result.Rank==0 ? "-" : result.Rank.DisplayWithOrdinalSuffix();
		_state.text = result.NextTier > result.Tier ? I18N.Translate(LC.LEAGUE_PROMOTION) : result.NextTier == result.Tier ? I18N.Translate(LC.LEAGUE_SAFE) : I18N.Translate(LC.LEAGUE_RELEGATION);
		

		var leagueDef = LeagueCDB.Instance.GetDef(result.NextTier);
		_newLeagueName.text = leagueDef.Name;

		for(int i=0; i<_trophies.Length; i++)
			_trophies[i].SetActiveEx(i==result.NextTier-1);

		long playerMoney = PlayerManager.Instance == null ? 1000000 : PlayerManager.Instance.PlayerStatus.Money;

		_prize.text = NumberFormatter(result.Prize);
		_totalMoney.text = NumberFormatter(playerMoney - result.Prize);

		_rwMoneyTweenNumber.from = result.Prize;
		_rwMoneyTweenNumber.to = 0;

		_myMoneyTweenNumber.from = playerMoney - result.Prize;
		_myMoneyTweenNumber.to = playerMoney;

		_rwMoneyTweenNumber.NumberFormatter = NumberFormatter;
		_myMoneyTweenNumber.NumberFormatter = NumberFormatter;
	}

	string NumberFormatter(long n)
	{
		return "$" + I18N.Number(n);
	}
}


public class LeagueResultPopupUiParam : UiParam
{
	public LeagueResult LeagueResult;
}