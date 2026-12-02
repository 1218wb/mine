using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetFriendOperation : NetMessage<Protocol.Actions.FriendOperation>
	{
		public NetFriendOperation(FriendOpTypes type, int friendId)
		{
			_msg.Type = (int)type;
			_msg.FriendId = friendId;

			
		}

		protected override bool OnResp()
		{
			if (_msg.Result == (int)FriendOpResult.Failed)
			{
				MsgBoxUi.Show(null, I18N.Translate(LC.YOUR_REQUEST_FAILED));
				return false;
			}
			if (_msg.Result == (int)FriendOpResult.YourFriendsLimitReached)
			{
				MsgBoxUi.Show(null, I18N.Translate(LC.YOU_CANNOT_ADD_MORE_FRIENDS));
				return false;
			}
			if (_msg.Result == (int)FriendOpResult.TheUserFriendsLimitReached)
			{
				MsgBoxUi.Show(null, I18N.Translate(LC.THE_USER_CANNOT_ADD_MORE_FRIENDS));
				return false;
			}
			if (_msg.Result == (int)FriendOpResult.YourRequestSendLimitReached)
			{
				MsgBoxUi.Show(null, I18N.Translate(LC.YOU_CANNOT_SEND_MORE_FRIEND_REQUEST));
				return false;
			}

			if (_msg.Result != 0)
			{
				MsgBoxUi.Show(null, I18N.Translate(LC.YOUR_REQUEST_FAILED));
				return false;
			}

			FriendsManager.Instance.OnResp_FriendOperation((FriendOpTypes)_msg.Type, _msg.FriendId);
			return true;
		}
	}
}