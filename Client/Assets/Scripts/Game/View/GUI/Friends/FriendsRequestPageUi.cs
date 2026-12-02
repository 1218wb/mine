using Basis.CDB;
using Game.Entity;
using Game.View;
using Protocol.Entities;
using UnityEngine;

public class FriendsRequestPageUi : UiCtrl
{
	public UIListView _listView;
	public UILabel _countDesc;

	FriendsStatus _status;

	protected override void OnInit()
	{
		_status = FriendsManager.Instance.Status;
		_listView.Init(_status.FriendsReqSent.Count, onUpdateListEntryUi, null, onClickListEntryUi, false);
		refreshCountDesc();
	}

	protected override void OnEnableUI()
	{
		refreshCountDesc();
	}

	protected override void OnRefresh(int flags)
	{
		_status = FriendsManager.Instance.Status;
		_listView.Init(_status.FriendsReqSent.Count, onUpdateListEntryUi, null, onClickListEntryUi, true);
		refreshCountDesc();
	}

	void onUpdateListEntryUi(GameObject go, int index)
	{
		FriendsEntryUi entryUi = go.GetComponent<FriendsEntryUi>();
		entryUi.Setup(_status.FriendsReqSent[index]);
	}

	void onClickListEntryUi(GameObject go, int index)
	{
		switch (UISmartButton.current._btId)
		{
			case "Profile":
				ViewHelper.ShowUserPopupUiDefered(_status.FriendsReqSent[index].PlayerUid, true);
				break;
			case "Cancel":
				var friendInfo = _status.FriendsReqSent[index];
				NetFriendOperation net = new NetFriendOperation(FriendOpTypes.Cancel, friendInfo.PlayerUid);
				net.Send(() =>
				{
					((FriendsPopupUi)_parentUiCtrl).RefreshAllPages();
				});
				break;
		}
	}

	void refreshCountDesc()
	{
		_countDesc.text = $"{_status.FriendsReqSent.Count}/{MiscCDB.Instance.MaxFriendRequests}";
	}

}
