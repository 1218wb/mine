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
using Basis.CDB;
using Application.Game.Queries;

namespace Application.Game.Entities
{
	public enum DeveloperCmdTypes
	{
		None = 0,
		RemoveAIs = 1000,
		AddAiType1 = 1001,
		AddAiType2 = 1002,

	}

	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, DeveloperCmd msg)
		{
			if(Engine.Framework.Api.ServiceType == ServiceTypes.Live)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.NoPermission);
				return;
			}
			


			if (msg.Cmd == "RemoveAIs" || msg.Cmd == "RemoveAI")
			{
				// 룸ID가 있어야 함
				if (this.RoomUid == 0)
				{
					Api.ReturnError(notifier, Protocol.ErrorCode.Fail);
					return;
				}

				RoomRequest_GetStatus reqStatus = new RoomRequest_GetStatus() { i_RoomUid = this.RoomUid };
				reqStatus.DoRequest(this, () =>
				{
					if (reqStatus.ErrorCode != 0)
					{
						Api.ReturnError(notifier, reqStatus.ErrorCode, reqStatus.ErrorDesc);
						return;
					}
					List<int> AIs = new List<int>();
					foreach (var seat in reqStatus.o_RoomStatus.Seats)
					{
						if (seat.PlayerUid < 0) // 일반유저
							AIs.Add(seat.PlayerUid);
					}
					if (msg.Cmd == "RemoveAIs")
					{
						foreach (int id in AIs)
						{
							RoomRequest_Exit reqExit = new RoomRequest_Exit() { i_RoomUid = this.RoomUid, i_PlayerUid = id };
							reqExit.DoRequest(this, () =>
							{ });
						}
					}
					else if (msg.Cmd == "RemoveAI")
					{
						int seatIdx = int.Parse(msg.Args[0]);
						
						RoomRequest_Exit reqExit = new RoomRequest_Exit() { i_RoomUid = this.RoomUid, i_PlayerUid = -(seatIdx+1) };
						reqExit.DoRequest(this, () =>
						{ });
					}
					notifier.Response(msg);
				});
			}
			if (msg.Cmd == "AddAI")
			{
				// 룸ID가 있어야 함
				if (this.RoomUid == 0)
				{
					Api.ReturnError(notifier, Protocol.ErrorCode.Fail);
					return;
				}

				int seatIdx = int.Parse(msg.Args[0]);
				int aiMode = int.Parse(msg.Args[1]);
				
				RoomRequest_GetStatus reqStatus = new RoomRequest_GetStatus() { i_RoomUid = this.RoomUid };
				reqStatus.DoRequest(this, () =>
				{
					if (reqStatus.ErrorCode != 0)
					{
						Api.ReturnError(notifier, reqStatus.ErrorCode, reqStatus.ErrorDesc);
						return;
					}
					var seats = reqStatus.o_RoomStatus.Seats;
					if(seats[seatIdx].PlayerUid == 0)
					{
						RoomRequest_Enter reqEnter = new RoomRequest_Enter()
						{
							i_WantRoomUid = this.RoomUid,
							i_PlayerUid = -(seatIdx+1),
							i_Nickname = "AI_" + seatIdx,
							i_StageId = this.RoomUid / 10000,
							i_BuyIn = reqStatus.o_RoomConfig.MinBuyIn * 4,
							i_AiMode = aiMode,
						};
						reqEnter.DoRequest(this, () =>
						{
							if (reqEnter.ErrorCode != 0)
							{
								Api.ReturnError(notifier, reqEnter.ErrorCode, reqEnter.ErrorDesc);
								return;
							}
							notifier.Response(msg);
						});
					}
					else
					{
						notifier.Response(msg);
					}
				});
				
			}
			if (msg.Cmd == "ModMoney")
			{
				UpdateMoneyQuery query = new UpdateMoneyQuery();
				long money = long.Parse(msg.Args[0]);
				long curMoney = Player.Money;
				query.i_PlayerUid = Player.Id;
				query.i_MoneyDelta = money - curMoney;
				query.ExecuteAsync(this, () =>
				{
					Player.Money = money;
					// 룸에 있다면, Player Money를 갱신시켜 준다.
					if (RoomUid != 0)
					{
						RoomRequest_UpdatePlayerMoney rr = new RoomRequest_UpdatePlayerMoney() { i_PlayerUid = Player.Id, i_RoomUid = RoomUid, i_UserToken = RoomUserToken, i_PlayerMoney = Player.Money };
						rr.DoRequest(this, () =>
						{
							Protocol.Sync.WealthInfo info = new Protocol.Sync.WealthInfo();
							info.WealthStatus = BuildWealthStatus();
							notifier.Notify(info);
							notifier.Response(msg);
						});
					}
					else
					{
						Protocol.Sync.WealthInfo info = new Protocol.Sync.WealthInfo();
						info.WealthStatus = BuildWealthStatus();
						notifier.Notify(info);
						notifier.Response(msg);
					}
					
				});

			}

			if (msg.Cmd == "Toggle_IgnoreActionTimeout" || msg.Cmd == "Toggle_FastAI" || msg.Cmd=="Stand" || msg.Cmd == "LetFirstUserLose")
			{
				// 룸ID가 있어야 함
				if (this.RoomUid == 0)
				{
					Api.ReturnError(notifier, Protocol.ErrorCode.Fail);
					return;
				}

				RoomRequest_DevCmd rr = new RoomRequest_DevCmd();
				rr.i_RoomUid = this.RoomUid;
				rr.i_PlayerUid = this.Player.Id;
				rr.i_Cmd = msg.Cmd;
				rr.DoRequest(this, () =>
				{
					notifier.Response(msg);
				});
			}

			//RoomRequest_DevCmd rr = new RoomRequest_DevCmd();
			//rr.i_PlayerUid = this.Player.Id;
			//rr.i_RoomUid = this.RoomUid;
			//rr.i_Cmd = msg.Cmd;
		}

	}
}