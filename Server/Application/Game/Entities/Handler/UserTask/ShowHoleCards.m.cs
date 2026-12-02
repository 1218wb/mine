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
		// 폴드 후 내 카드 공개
		public void OnMessage(INotifier notifier, ShowHoleCards msg)
		{
			if (this.RoomUid == 0)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.YouAreNotInTheRoom);
				return;
			}

			RoomRequest_GetHoleCards rr = new RoomRequest_GetHoleCards() { i_PlayerUid = Player.Id, i_RoomUid = RoomUid, i_UserToken = RoomUserToken };
			rr.DoRequest(this, () =>
			{
				if (rr.ErrorCode != 0 && rr.ErrorCode != Protocol.ErrorCode.HandActionNoEffect)
				{
					Api.ReturnError(notifier, rr.ErrorCode, rr.ErrorDesc);
					return;
				}
				notifier.Response(msg);

				// 전체통지
				if (rr.ErrorCode != Protocol.ErrorCode.HandActionNoEffect)
				{
					Protocol.Sync.ShowHoleCards syncMsg = new Protocol.Sync.ShowHoleCards() { PlayerUid = Player.Id, HoleCard0 = rr.o_HoleCard0, HoleCard1 = rr.o_HoleCard1 };

					foreach (int uid in rr.o_UidList)
					{
						if (uid == Player.Id)
							continue;
						var tcp = UserTask.FindLoginUser(uid);
						if (tcp != null)
							tcp.Response(syncMsg);
					}
				}
			});
		}

	}
}