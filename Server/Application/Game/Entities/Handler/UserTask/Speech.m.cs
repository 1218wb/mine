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

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, Speech msg)
		{
			if (this.RoomUid == 0)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.YouAreNotInTheRoom);
				return;
			}

			RoomRequest_RoomUserList rr = new RoomRequest_RoomUserList() { i_RoomUid = this.RoomUid };
			rr.DoRequest(this, () =>
			{
				if (rr.ErrorCode != 0)
				{
					Api.ReturnError(notifier, rr.ErrorCode, rr.ErrorDesc);
					return;
				}
				notifier.Response(msg);
				Protocol.Sync.Speech syncMsg = new Protocol.Sync.Speech() { PlayerUid = Player.Id, MacroId = msg.MacroId, Message = msg.Message };
				foreach(int uid in rr.o_UidList)
				{
					if (uid == Player.Id)
						continue;
					var tcp = UserTask.FindLoginUser(uid);
					if (tcp != null)
						tcp.Response(syncMsg);
				}
			});
		}

	}
}