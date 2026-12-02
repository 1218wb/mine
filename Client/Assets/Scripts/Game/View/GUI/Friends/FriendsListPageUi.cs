using Basis.CDB;
using Facebook.Unity;
using Framework.Utils;
using Game.Entity;
using Game.Util;
using Protocol.Entities;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class FriendsListPageUi : UiCtrl
	{
		public UIListView _listView;
		public UILabel _countDesc;

		FriendsStatus _status;

		protected override void OnInit()
		{
			_status = FriendsManager.Instance.Status;

			_listView.Init(_status.FriendsReqRecv.Count + _status.Friends.Count, onUpdateListEntryUi, null, onClickListEntryUi, false);
			refreshCountDesc();
		}

		protected override void OnEnableUI()
		{
			refreshCountDesc();
		}

		protected override void OnRefresh(int flags)
		{
			_status = FriendsManager.Instance.Status;
			_listView.Init(_status.FriendsReqRecv.Count + _status.Friends.Count, onUpdateListEntryUi, null, onClickListEntryUi, true);
			refreshCountDesc();
		}

		void onUpdateListEntryUi(GameObject go, int index)
		{
			FriendsCombinedEntryUi entryUi = go.GetComponent<FriendsCombinedEntryUi>();

			if (index < _status.FriendsReqRecv.Count)
			{
				entryUi.Setup(FriendStates.Pending, _status.FriendsReqRecv[index]);
			}
			else
			{
				int index2 = index - _status.FriendsReqRecv.Count;
				entryUi.Setup(FriendStates.Accepted, _status.Friends[index2]);
			}
		}

		void onClickListEntryUi(GameObject go, int index)
		{
			var friendList = (index >= _status.FriendsReqRecv.Count) ? _status.Friends : _status.FriendsReqRecv;
			int index2 = (index >= _status.FriendsReqRecv.Count) ? (index - _status.FriendsReqRecv.Count) : index;

			switch (UISmartButton.current._btId)
			{
				case "Profile":
					ViewHelper.ShowUserPopupUiDefered(friendList[index2].PlayerUid, true);
					break;
				case "Unfriend":
					MsgBoxUi.Show(null, string.Format(I18N.Translate("REMOVE_FRIEND_CONFIRM"), friendList[index2].Nickname), MsgBoxType.YesNo).SetResultCb<UiResult>(uiResult =>
					{
						if(uiResult.btId == ButtonId.OK)
						{
							NetFriendOperation netRemove = new NetFriendOperation(FriendOpTypes.Remove, friendList[index2].PlayerUid);
							netRemove.Send(() => { ((FriendsPopupUi)_parentUiCtrl).RefreshAllPages(); });
						}
					});
					break;
				case "Accept":
					NetFriendOperation netAccept = new NetFriendOperation(FriendOpTypes.Accept, friendList[index2].PlayerUid);
					netAccept.Send(() => { ((FriendsPopupUi)_parentUiCtrl).RefreshAllPages(); });
					break;
				case "Refuse":
					NetFriendOperation netDecline = new NetFriendOperation(FriendOpTypes.Decline, friendList[index2].PlayerUid);
					netDecline.Send(() => { ((FriendsPopupUi)_parentUiCtrl).RefreshAllPages(); });
					break;

			}
		}

		public void OnClickShareLink()
		{
			string title = I18N.Translate(LC.SHARE_LINK_TITLE);
			string userCode = PlayerUtil.IdToCode(PlayerManager.Instance.PlayerStatus.Uid);
			string shareLink = string.Format(MiscCDB.Instance.ShareLinkUrl_Google, userCode);
			GeneralShare.ShareText(title, shareLink);
			Tracking.OnShareLink();
		}

		public void OnClickFbInvite()
		{
			string title = I18N.Translate(LC.SHARE_LINK_TITLE);
			string caption = "INVITE FRIENDS";
			FB.AppRequest(title, null, null, null, null, string.Empty, caption, null);
			//FB.ShareLink(new Uri("https://developers.facebook.com/"),callback: ShareCallback
		}

		void refreshCountDesc()
		{
			_countDesc.text = $"{_status.Friends.Count}/{MiscCDB.Instance.MaxFriends}";
		}

	}

}