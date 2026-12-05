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
		// [임시 값] 채팅 메시지 최대 길이(문자 수). 기획 확정 전 임시. 금칙어 필터는 아직 없음.
		const int SpeechMaxLength = 100;

		public void OnMessage(INotifier notifier, Speech msg)
		{
			if (msg.Message != null && msg.Message.Length > SpeechMaxLength)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.InvalidRequest, "Message too long");
				return;
			}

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