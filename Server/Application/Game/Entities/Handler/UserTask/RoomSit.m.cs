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
		public void OnMessage(INotifier notifier, RoomSit msg)
		{
			if (RoomUid == 0)
			{
				OnError(Protocol.ErrorCode.YouAreNotInTheRoom, null, null);
				return;
			}

			RoomRequest_Sit rr = new RoomRequest_Sit() { i_PlayerUid = Player.Id, i_RoomUid = RoomUid, i_UserToken = RoomUserToken, i_BuyInOptional = msg.BuyIn };
			rr.DoRequest(this, () =>
			{
				//if (rr.o_ErrorCode != 0)
				//{
				//	OnError(rr.o_Error, null, null);
				//	return;
				//}
				msg.SeatIdx = rr.o_SeatIdx;
				msg.Success = (rr.o_ErrorCode == 0);
				notifier.Response(msg);
			});
		}

	}
}