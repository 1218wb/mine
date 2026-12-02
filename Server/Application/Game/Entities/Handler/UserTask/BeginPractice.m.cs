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
		// (룸이 비어있는 경우) 연습모드를 시작한다.
		public void OnMessage(INotifier notifier, BeginPractice msg)
		{
			if (this.RoomUid == 0)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.YouAreNotInTheRoom);
				return;
			}

			BeginResponse();

			var rr = new RoomRequest_BeginPractice();
			rr.i_RoomUid = this.RoomUid;
			rr.i_PlayerUid = this.Player.Id;
			rr.i_UserToken = this.RoomUserToken;

			rr.DoRequest(this, () =>
			{
				if (rr.o_ErrorCode == Protocol.ErrorCode.HandActionNoEffect)
				{
					msg.ErrorCode = Protocol.ErrorCode.HandActionNoEffect;
					notifier.Response(msg);
					EndResponse();
					return;
				}
				if (rr.o_ErrorCode != Protocol.ErrorCode.None)
				{
					Game.Api.ReturnError(notifier, rr.o_ErrorCode);
					EndResponse();
					return;
				}

				msg.RoomStatus = rr.o_RoomStatus;
				notifier.Response(msg);
				EndResponse();
			});

			
		}

	}
}