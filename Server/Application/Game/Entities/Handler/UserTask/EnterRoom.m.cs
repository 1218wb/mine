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
using System.Diagnostics;
using Basis.CDB;
using Engine.Framework.Utils;
using Newtonsoft.Json;

namespace Application.Game.Entities
{
	public partial class UserTask
	{

		public void OnMessage(INotifier notifier, EnterRoom msg)
		{
			if(msg.StageId > MiscCDB.Instance.MaxStage && Engine.Framework.Api.ServiceType == ServiceTypes.Live)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.InvalidId, null);
				return;
			}
			// 잘못된 StageId면 (룸 변경 시 기존 방에서 먼저 나가기 전에) 거부한다.
			if (StageCDB.Instance.FindDef(msg.StageId) == null)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.InvalidId, null);
				return;
			}

			// 룸 변경하는 경우
			if (msg.ByChange && this.RoomUid > 0)
			{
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
						return;
					}
					int prevRoomUid = this.RoomUid;
					this.RoomUid = 0;
					this.RoomUserToken = 0;
					//if(rr.o_ChipLeft != msg.BuyIn)
					//{
					//	Api.ReturnError(notifier, Protocol.ErrorCode.LogicError, "rr.o_ChipLeft != msg.BuyIn");
					//	return;
					//}
					doEnterRoom(notifier, msg, prevRoomUid % 10000);
				});
				return;
			}
		
			// 일반적인 경우
			doEnterRoom(notifier, msg);
		}

		void doEnterRoom(INotifier notifier, EnterRoom msg, int prevRoomIdxForRoomChanging = -1)
		{
			// 이미 룸ID가 있음
			if (this.RoomUid > 0)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.LogicError);
				return;
			}

			//if (msg.DevTest == 0)
			{
				StageDef stageDef = StageCDB.Instance.FindDef(msg.StageId);
				if (stageDef == null)
				{
					Api.ReturnError(notifier, Protocol.ErrorCode.InvalidId, null);
					return;
				}

				if (msg.BuyIn < stageDef.MinBuyIn)
				{
					Api.ReturnError(notifier, Protocol.ErrorCode.LogicError, "Wrong BuyIn Amount");
					return;
				}
				// 클라(BuyInPopupUi, RoomMainUi 룸 변경)도 MaxBuyIn으로 제한하므로 서버에서도 강제한다.
				if (stageDef.MaxBuyIn > 0 && stageDef.MaxBuyIn >= stageDef.MinBuyIn && msg.BuyIn > stageDef.MaxBuyIn)
				{
					Api.ReturnError(notifier, Protocol.ErrorCode.LogicError, "Wrong BuyIn Amount");
					return;
				}
				if (Player.Money < msg.BuyIn)
				{
					Api.ReturnError(notifier, Protocol.ErrorCode.NotEnoughMoney);
					return;
				}
			}
			BeginResponse();
			PlayerProfile profile = JsonConvert.DeserializeObject<PlayerProfile>(this.Player.ProfileJ);
			RoomRequest_Enter rr = new RoomRequest_Enter();
			rr.i_PlayerUid = this.Player.Id;
			rr.i_PlayerMoney = this.Player.Money;
			rr.i_BuyIn = msg.BuyIn;
			rr.i_AutoReBuy = msg.AutoReBuy;
			rr.i_AutoTopOff = msg.AutoTopOff;
			rr.i_Nickname = this.Player.Nickname;
			rr.i_PortraitEx = profile.PortraitNo == 0 ? profile.FbUserId : profile.PortraitNo;
			rr.i_StageId = msg.StageId;
			rr.i_WantRoomUid = 0;
			rr.i_prevRoomIdxForRoomChanging = prevRoomIdxForRoomChanging;

			rr.DoRequest(this, () =>
			{
				if (rr.ErrorCode != 0)
				{
					Api.ReturnError(notifier, rr.ErrorCode, rr.ErrorDesc);
					EndResponse();
					return;
				}
				if (rr.o_ErrorCode != Protocol.ErrorCode.None)
				{
					msg.ErrorCode = rr.o_ErrorCode;
					notifier.Response(msg);
					EndResponse();
					return;
				}
				this.RoomUid = rr.o_RoomUid;
				this.RoomUserToken = rr.o_RoomUserToken;
				msg.RoomStatus = rr.o_RoomStatus;
				msg.RoomConfig = rr.o_RoomConfig;
				msg.DevOptions = rr.o_DevOptions;

				Debug.WriteLine("UserTask EnterRoom. RoomUid:" + rr.o_RoomUid);
				notifier.Response(msg);
				EndResponse();
			});
		}

	}
}