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
		public void OnMessage(INotifier notifier, RoomBuyIn msg)
		{
			if (msg.Chips > Player.Money)
			{
				OnError(Protocol.ErrorCode.NotEnoughMoney, null, null);
				return;
			}
			if (RoomUid == 0)
			{
				OnError(Protocol.ErrorCode.YouAreNotInTheRoom, null, null);
				return;
			}

			RoomRequest_BuyIn rr = new RoomRequest_BuyIn() { i_PlayerUid = Player.Id, i_RoomUid = RoomUid,
				i_UserToken = RoomUserToken, i_PlayerCurMoney = Player.Money, i_Chips = msg.Chips, i_IsSitting = msg.IsSitting };
			rr.DoRequest(this, () =>
			{
				if (rr.o_Error != 0)
				{
					OnError(rr.o_Error, null, null);
					return;
				}
				msg.SeatIdx = rr.o_SeatIdx;
				msg.ResultChips = rr.o_ResultChips;
				notifier.Response(msg);
			});
		}

	}
}