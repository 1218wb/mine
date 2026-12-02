using Basis.CDB;
using Game.Entity;
using Game.View;
using Protocol.Actions;
using Protocol.Entities;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FriendsGiftsPageUi : UiCtrl
{
	public UIListView _listView;
	public UILabel _countDesc;
	public UISmartButton _collectAllBt;

	public StateButtonShape _btShapeForSend;
	public StateButtonShape _btShapeForCollect;
	public StateButtonShape _btShapeForSendCollect;

	[System.Serializable]
	public class StateButtonShape
	{
		public string SmallBtSprite;
		public Color SmallLbColor;
		public string BigBtSprite;
		public Color BigLbColor;
	}

	FriendsStatus _status;

	class ValidFriendInfo
	{
		public FriendInfo Friend;
		public bool CanSend;
		public bool CanCollect;
	}

	List<ValidFriendInfo> _validFriends = new List<ValidFriendInfo>();
	string COLLECT;
	string SEND_AND_COLLECT;
	string SEND;
	string COLLECT_ALL;
	string SEND_ALL;
	string SEND_AND_COLLECT_ALL;

	protected override void OnInit()
	{
		SEND = I18N.Translate(LC.SEND);
		COLLECT = I18N.Translate(LC.COLLECT);
		SEND_AND_COLLECT = I18N.Translate(LC.SEND_AND_COLLECT);
		SEND_ALL = I18N.Translate(LC.SEND_ALL);
		COLLECT_ALL = I18N.Translate(LC.COLLECT_ALL);
		SEND_AND_COLLECT_ALL = I18N.Translate(LC.SEND_AND_COLLECT_ALL);

		_status = FriendsManager.Instance.Status;
		
		Refresh(0);
		GameEvents.OnLeagueModified += onLeagueModified;

	}

	protected override void OnClose()
	{
		GameEvents.OnLeagueModified -= onLeagueModified;
	}

	void onLeagueModified()
	{
		SetNeedRefresh();
	}

	protected override void OnEnableUI()
	{
		refreshCountDesc();
	}

	protected override void OnRefresh(int flags)
	{
		_status = FriendsManager.Instance.Status;
		_validFriends.Clear();

		int canCollectCnt = 0;
		int canSendCnt = 0;
		foreach(var friend in _status.Friends)
		{
			bool canCollect = friend.Gifts > 0;
			bool canSend = friend.GiftTime + System.TimeSpan.TicksPerDay < ServerClock.Time.Ticks;
			if (canCollect || canSend)
				_validFriends.Add(new ValidFriendInfo() { Friend = friend, CanCollect = canCollect, CanSend = canSend });
			if (canCollect)
				canCollectCnt++;
			if (canSend)
				canSendCnt++;
		}
		string btSprite = _btShapeForCollect.BigBtSprite;
		Color lbColor = _btShapeForCollect.BigLbColor;
		string btLabel = COLLECT_ALL;

		if (canCollectCnt > 0 && canSendCnt > 0)
		{
			btSprite = _btShapeForSendCollect.BigBtSprite;
			lbColor = _btShapeForSendCollect.BigLbColor;
			btLabel = SEND_AND_COLLECT_ALL;
		}
		else if(canSendCnt > 0)
		{
			btSprite = _btShapeForSend.BigBtSprite;
			lbColor = _btShapeForSend.BigLbColor;
			btLabel = SEND_ALL;
		}
		_collectAllBt.buttonEnabled = canCollectCnt > 0 || canSendCnt > 0;
		_collectAllBt._label.text = btLabel;
		_collectAllBt._label.color = lbColor;
		_collectAllBt._frame.spriteName = btSprite;

		_listView.Init(_validFriends.Count, onUpdateListEntryUi, null, onClickListEntryUi, flags!=0);
		refreshCountDesc();
	}

	void onUpdateListEntryUi(GameObject go, int index)
	{
		FriendsEntryUi entryUi = go.GetComponent<FriendsEntryUi>();
		var vf = _validFriends[index];

		string btLabel = COLLECT;
		string btSprite = _btShapeForCollect.SmallBtSprite;
		Color lbColor = _btShapeForCollect.SmallLbColor;

		if (vf.CanSend && vf.CanCollect)
		{
			btLabel = SEND_AND_COLLECT;
			btSprite = _btShapeForSendCollect.SmallBtSprite;
			lbColor = _btShapeForSendCollect.SmallLbColor;
		}
		else if (vf.CanSend)
		{
			btLabel = SEND;
			btSprite = _btShapeForSend.SmallBtSprite;
			lbColor = _btShapeForSend.SmallLbColor;
		}

		entryUi.Setup(vf.Friend, btSprite, btLabel);
		entryUi._collectBt._label.color = lbColor;
	}

	void onClickListEntryUi(GameObject go, int index)
	{
		switch (UISmartButton.current._btId)
		{
			case "Profile":
				ViewHelper.ShowUserPopupUiDefered(_status.Friends[index].PlayerUid);
				break;
			case "Exchange":
				List<ValidFriendInfo> vfriends = new List<ValidFriendInfo>();
				vfriends.Add(_validFriends[index]);

				checkAndSendNetExchangeGifts(vfriends);
				break;
		}
	}
	public void OnClickExchangeAll()
	{
		checkAndSendNetExchangeGifts(_validFriends);
	}

	void checkAndSendNetExchangeGifts(IList<ValidFriendInfo> vfriends)
	{
		List<ExchangeFriendsGifts.Types.Entry> entries = new List<ExchangeFriendsGifts.Types.Entry>();
		foreach (var vfriend in vfriends)
		{
			if (vfriend.CanSend || vfriend.Friend.Gifts > 0)
			{
				ExchangeFriendsGifts.Types.Entry entry = new ExchangeFriendsGifts.Types.Entry()
					{ FriendId = vfriend.Friend.PlayerUid, DoGive = vfriend.CanSend, TakeCnt = vfriend.Friend.Gifts };
				entries.Add(entry);
			}
		}

		if (entries.Count > 0)
		{
			NetExchangeGifts net = new NetExchangeGifts(entries);
			net.Send(() =>
			{
				((FriendsPopupUi)_parentUiCtrl).RefreshAllPages();

				if (net.msg.TotalRewards > 0)
				{
					SoundManager.Instance.PlaySoundId("Friend_SendCollect");
					GuiManager.Instance.ShowPopup(UiId.FriendsCollectPopupUi, new FriendsCollectPopupUiParam() { BasicReward = net.msg.TotalRewards });
				}
			});
		}
	}

	void refreshCountDesc()
	{
		// 친구수
		//_countDesc.text = $"{_status.Friends.Count}/{MiscCDB.Instance.MaxFriends}";

		// 오늘 수집 수
		int recv = FriendsManager.Instance.Status.GiftsRecv;
		if (FriendsManager.Instance.Status.GiftsRecvDay != ServerClock.ContentTime.DayOfYear)
			recv = 0;
		int recvLimit = MiscCDB.Instance.FriendsGiftsLimit[LeagueManager.Instance.ZoneStatus.TierNo - 1];
		if (recv > recvLimit)
			recv = recvLimit;

		_countDesc.text = string.Format(I18N.Translate(LC.COLLECTED_A_OF_B), recv, recvLimit);
	}
}
