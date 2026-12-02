using Protocol.Entities;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class FriendsCombinedEntryUi : UIListEntry
	{
		public FriendsEntryUi _friendUi;
		public FriendsEntryUi _requestUi;

		public void Setup(FriendStates state, FriendInfo info)
		{
			_friendUi.SetActiveEx(state == FriendStates.Accepted);
			_requestUi.SetActiveEx(state == FriendStates.Pending);
			if (state == FriendStates.Accepted)
				_friendUi.Setup(info);
			else
				_requestUi.Setup(info);

		}

	}
}