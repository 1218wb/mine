using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Entity
{
	public class FriendsManager
	{
		static FriendsManager _instance;
		public static FriendsManager Instance
		{
			get
			{
				if (_instance == null)
					_instance = new FriendsManager();
				return _instance;
			}
		}

		public int NotiCnt { get { return Status.NotiCnt; }  }

		public FriendsStatus Status { get; private set; }

		private int _friendReqCntHint = 0;

		public FriendsManager()
		{
			Status = new Protocol.Entities.FriendsStatus() {  };
		}

		public void OnLogin(Protocol.Actions.Login msg)
		{
			Status = msg.FriendsStatus;
		}

		public void OnResp_ExitRoom(Protocol.Actions.ExitRoom msg)
		{
			if (msg.FriendsNotiCnt != 0)
				_friendReqCntHint = msg.FriendsNotiCnt;
		}

		public int GetExpectedFriendsRequests()
		{
			if (Status.FriendsReqRecv.Count > 0)
				return Status.FriendsReqRecv.Count;
			return _friendReqCntHint;
		}

		public void OnRespFriendStatus(Protocol.Actions.GetFriendsStatus msg)
		{
			this.Status = msg.Status;
			_friendReqCntHint = 0;
			GameEvents.OnFriendsModified();
		}

		public void OnResp_FriendOperation(FriendOpTypes type, int friendId)
		{
			// 친구요청.
			if(type == FriendOpTypes.Request)
			{
				//int idx = Status.FriendsReqSent.FindIndex(x => x.PlayerUid == friendId);
				//if (idx == -1)
				//	Status.FriendsReqSent.Add(new FriendInfo() { PlayerUid = friendId, Nickname = nicknameHint, State = (int)FriendStates.Pending });
			}
			// 친구허락
			if(type == FriendOpTypes.Accept || type == FriendOpTypes.AddNow)
			{
				int idx = Status.Friends.FindIndex(x => x.PlayerUid == friendId); // 친구목록에 이미 있을리는 없지만 확인.
				if (idx == -1)
				{
					var friend = Status.FriendsReqRecv.Find(f => f.PlayerUid == friendId);
					if (friend != null)
					{
						Status.Friends.Add(friend);
						Status.FriendsReqRecv.Remove(friend);
						Status.NotiCnt = Math.Max(0, Status.NotiCnt - 1);
					}
				}
			}
			// 친구거절
			if (type == FriendOpTypes.Decline)
			{
				var friend = Status.FriendsReqRecv.Find(f => f.PlayerUid == friendId);
				if (friend != null)
				{
					Status.FriendsReqRecv.Remove(friend);
					Status.NotiCnt = Math.Max(0, Status.NotiCnt - 1);
				}
			}
			// 친구신청 취소
			if(type == FriendOpTypes.Cancel)
			{
				var friend = Status.FriendsReqSent.Find(f => f.PlayerUid == friendId);
				if (friend != null)
					Status.FriendsReqSent.Remove(friend);
			}
			// 친구삭제
			if (type == FriendOpTypes.Remove || type == FriendOpTypes.RemoveNow)
			{
				Status.Friends.RemoveAll(f => f.PlayerUid == friendId);
				Status.FriendsReqRecv.RemoveAll(f => f.PlayerUid == friendId);
				Status.FriendsReqSent.RemoveAll(f => f.PlayerUid == friendId);
			}
			GameEvents.OnFriendsModified();
		}


		public void OnRespExchangeGifts(Protocol.Actions.ExchangeFriendsGifts msg)
		{
			int notiRemoveCnt = 0;
			foreach(var result in msg.Results)
			{
				notiRemoveCnt += result.TakeCnt;
				var friend = Status.Friends.Find(f => f.PlayerUid == result.FriendId);
				if (friend == null)
					continue;
				if (result.DoGive)
					friend.GiftTime = ServerClock.Time.Ticks;
				if (result.TakeCnt > 0)
					friend.Gifts = System.Math.Max(0, friend.Gifts - result.TakeCnt);
			}
			Status.NotiCnt = System.Math.Max(0, Status.NotiCnt - notiRemoveCnt);
			Status.GiftsRecv = msg.NewGiftsRecv;
			Status.GiftsRecvDay = msg.NewGiftsRecvDay;
			GameEvents.OnFriendsModified();
		}
	}
}
