using Basis.Data.Models;
using Engine.Database;
using Engine.Framework;
using Protocol.Entities;
using Protocol.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RoomServer;
using RoomServer.HoldemLogic;
using Application.Game.Queries;
using Basis.CDB;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, FriendOperation msg)
		{
			if(msg.FriendId == this.Player.Id)
			{
				OnError(Protocol.ErrorCode.InvalidRequest, null, null);
				return;
			}
			FriendOperationQuery query = new FriendOperationQuery() {
				i_ActionType = (Const.FriendOpTypes)msg.Type,
				i_PlayerUid = Player.Id,
				i_FriendUid = msg.FriendId,
				i_curTime = ServerClock.Time,
				i_MaxFriendCnt = MiscCDB.Instance.MaxFriends,
				i_MaxRequestCnt = MiscCDB.Instance.MaxFriendRequests
			};
			query.ExecuteAsync(this, () =>
			{
				msg.Result = (int)query.o_Result;
				notifier.Response(msg);

				if(msg.Type == (int)Const.FriendOpTypes.Request)
				{
					UserTask friend = null;
					lock (_loginUsers)
					{
						if (_loginUsers.TryGetValue(query.i_FriendUid, out TcpAgent agent))
							friend = agent._userTask;
					}
					if (friend != null)
						friend.HasFriendRequest = true;
				}
			});
		}
	}
}