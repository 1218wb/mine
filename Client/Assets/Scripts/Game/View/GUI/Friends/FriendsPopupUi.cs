using Basis.CDB;
using Game.Entity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FriendsPopupUi : UiCtrl
{
	public UISmartTab _tab;
	public UILabel[] _notiCnts;
	public UILabel _bonusGuide;
	
	protected override void OnInit()
	{
		_tab.Entries[0].onActive = (state) =>
		{
		};

		if(FriendsManager.Instance.GetExpectedFriendsRequests() > 0)
			_tab.ChangeTab(0);
		else
			_tab.ChangeTab(1);

		Refresh();
		GameEvents.OnLeagueModified += onLeagueModified;
	}

	protected override void OnClose()
	{
		GameEvents.OnLeagueModified -= onLeagueModified;
	}

	void onLeagueModified()
	{
		refreshBonusGuide();
	}

	protected override void OnRefresh(int flags)
	{
		var status = FriendsManager.Instance.Status;

		// 받은 친구요청 수
		int expectedReqCnt = FriendsManager.Instance.GetExpectedFriendsRequests();
		_notiCnts[0].SetActiveEx(expectedReqCnt > 0);
		_notiCnts[0].text = expectedReqCnt.ToString();
		// 받은 선물 수
		int gifts = 0;
		foreach (var friend in status.Friends)
			gifts += friend.Gifts;
		_notiCnts[1].SetActiveEx(gifts > 0);
		_notiCnts[1].text = System.Math.Min(99, gifts).ToString();
		// 보낸 친구요청 수
		_notiCnts[2].SetActiveEx(status.FriendsReqSent.Count > 0);
		_notiCnts[2].text = status.FriendsReqSent.Count.ToString();

		refreshBonusGuide();
	}

	void refreshBonusGuide()
	{
		int tierNo = LeagueManager.Instance.ZoneStatus.TierNo;
		string leagueTitle = LeagueCDB.Instance.GetDef(tierNo).Name;
		int bonus = MiscCDB.Instance.FriendsGiftBonusPercent[tierNo - 1];
		int giftLimit = MiscCDB.Instance.FriendsGiftsLimit[tierNo - 1];
		_bonusGuide.text = string.Format(I18N.Translate(LC.FRIENDS_GIFT_BONUS_GUIDE), leagueTitle, bonus, giftLimit);
	}

	public void RefreshAllPages()
	{
		foreach (var entry in _tab.Entries)
			entry.PageUi.SetNeedRefresh();

		SetNeedRefresh();
	}

}
