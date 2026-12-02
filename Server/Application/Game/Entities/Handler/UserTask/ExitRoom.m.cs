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
using League;
using System.Diagnostics;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, ExitRoom msg)
		{
			OnMessage(notifier, msg, false);
		}

		public void ExitRoomByServer()
		{
			ExitRoom msg = new ExitRoom();
			TryLeagueResolveAndResponse(Client, msg, true, success => { });
		}

		public void OnMessage(INotifier notifier, ExitRoom msg, bool doNotify)
		{
			/// 룸ID가 있어야 함
			if (this.RoomUid == 0)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.YouAreNotInTheRoom);
				return;
			}
			BeginResponse();
			RoomRequest_Exit rr = new RoomRequest_Exit();
			rr.i_PlayerUid = this.Player.Id;
			rr.i_UserToken = this.RoomUserToken;
			rr.i_Nickname = this.Player.Nickname;
			rr.i_RoomUid = this.RoomUid;

			rr.DoRequest(this, () =>
			{
				if (rr.ErrorCode != 0)
				{
					Api.ReturnError(notifier, rr.ErrorCode, rr.ErrorDesc);
					EndResponse();
					return;
				}
				tryGetFriendsNoti(msg, () =>
				{
					TryLeagueResolveAndResponse(notifier, msg, doNotify, (success) =>
					{
						EndResponse();
					});
				});
			});
		}

		void tryGetFriendsNoti(ExitRoom msg, Callback cb)
		{
			if (!HasFriendRequest)
			{
				cb();
				return;
			}
			Queries.GetPlayerMiscQuery query = new Queries.GetPlayerMiscQuery();
			query.i_PlayerUid = Player.Id;
			query.ExecuteAsync(this, ()=>{
				Player.FriendsNoti = query.o_FriendsNoti;
				msg.FriendsNotiCnt = query.o_FriendsNoti;
				cb();
			});
		}

		void TryLeagueResolveAndResponse(INotifier notifier, ExitRoom msg, bool doNotify, System.Action<bool> onEnd)
		{
			
			this.RoomUid = 0;
			this.RoomUserToken = 0;
			msg.Money = Player.Money;

			// 룸참가중 정산이 끝나, 지금 Resolve가 필요함.
			if (this.NeedSendZoneStatus)
			{
				this.NeedSendZoneStatus = false;

				LeagueRequest_ZoneStatus req = new LeagueRequest_ZoneStatus() { i_PlayerUid = this.Player.Id };
				req.Send(() =>
				{
					if (req.o_Error != 0)
					{
						Api.ReturnError(notifier, req.o_Error);
						onEnd(false);
						return;
					}

					TryResolveLeagueData(req.o_LeagueDayNo, (leagueResult) =>
					{
						msg.ZoneStatus = req.o_ZoneStatus;
						msg.LeagueResult = leagueResult;
						if (doNotify)
							notifier.Notify(msg);
						else
							notifier.Response(msg);
						onEnd(true);
					});

				});
			}
			else
			{
				if (doNotify)
					notifier.Notify(msg);
				else
					notifier.Response(msg);
				onEnd(true);
			}
		}
	}
}