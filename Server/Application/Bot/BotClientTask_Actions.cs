using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bot
{
	public partial class BotClientTask /*_Actions */
	{
		void Reset()
		{
			Disconnect();
			LastErrorCode = Protocol.ErrorCode.None;
			LastProtocol = string.Empty;
		}

		TaskCompletionSource<bool> CreateTcs()
		{
			var tcs = new TaskCompletionSource<bool>();
			CancelToken.Register(() => { tcs.TrySetCanceled(); });
			return tcs;
		}

		public async Task<bool> LoginAsync()
		{
			Reset();
			// 초당로그인수를 제한하기 위한 랜덤 딜레이
			TestDef testDef = Program.Config.CurrentTest;
			int msec = testDef.LoginsPerSec == 0 ? 0 : testDef.ClientCount * 1000 / testDef.LoginsPerSec;

			await Task.Delay(Program.Random.Next(msec), CancelToken);

			tcs = CreateTcs();

			OnLoginResult = (bool success) =>
			{
				tcs.SetResult(success);
				if (!success)
					tcs.SetException(new Exception("ErrorCode:" + LastErrorCode));
			};
			IsFrontClient = false;
			Connect(testDef.ServerAddress);

			return await tcs.Task;
		}

		public async Task ContactFrontAsync()
		{
			Reset();

			Debug.Assert(botState == BotStates.None);
			tcs = CreateTcs();

			OnContactFront = (bool success) =>
			{
				tcs.SetResult(success);
				if (!success)
					tcs.SetException(new Exception("ErrorCode:" + LastErrorCode));
			};

			IsFrontClient = true;

			TestDef testDef = Program.Config.CurrentTest;
			Engine.Framework.Result result = await ConnectAsync(testDef.ServerAddress);
			if (!result.Success)
				throw new Exception("Connect failed.");

			await tcs.Task;
		}

		public async Task BuyChipAsync(int productId)
		{
			Debug.Assert(botState == BotStates.None);
			tcs = CreateTcs();

			var msg = new Protocol.Actions.BuyChips();
			msg.ProductId = productId;
			Send(msg, (resp) =>
			{
				this.PlayerStatus = resp.PlayerStatus;
				tcs.SetResult(true);
			});
			await tcs.Task;
		}


		public async Task<bool> EnterRoomAsync(int stageId, long minBuyIn)
		{
			Debug.Assert(botState == BotStates.None);
			tcs = CreateTcs();

			var msg = new Protocol.Actions.EnterRoom();
			msg.BuyIn = minBuyIn;
			msg.StageId = stageId;

			Send(msg, (resp) =>
			{
				if (msg.ErrorCode == Protocol.ErrorCode.RoomIsFull)
				{
					tcs.SetResult(false);
					return;
				}
				LastErrorCode = msg.ErrorCode;
				bool success = (msg.ErrorCode == Protocol.ErrorCode.None);
				if (success)
				{
					this.RoomStatus = resp.RoomStatus;
					tcs.SetResult(success);
				}
				else
				{
					tcs.SetException(new Exception("ErrorCode:" + LastErrorCode));
				}
				//Debug.WriteLine("Bot EnterRoom. RoomId:" + resp.RoomStatus?.RoomUid);
			});
			return await tcs.Task;
		}

		public async Task<bool> ExitRoomAsync()
		{
			Debug.Assert(botState == BotStates.None);
			tcs = CreateTcs();

			var msg = new Protocol.Actions.ExitRoom();
			Send(msg, (resp) =>
			{
				this.RoomStatus = null;
				tcs.SetResult(true);
				return;
			});
			return await tcs.Task;
		}

		bool CanDoHandAction()
		{
			if (RoomStatus.RoomState != (int)SvRoomStates.WaitHandAction)
				return false;
			var seat = RoomStatus.FindSeat(PlayerStatus.Uid);
			if (seat != null && !seat.HasFold && seat.IsWorker && seat.Money > 0 && RoomStatus.HeroSeat == seat.SeatIdx)
				return true;
			return false;
		}

		public async Task WaitMyTurnOrMatchEndAsync()
		{
			Debug.Assert(botState == BotStates.None);
			// 지금 가능
			if (CanDoHandAction())
				return;
			// 지금 MatchEnd상태
			if (RoomStatus.RoomState == (int)SvRoomStates.WaitBuyIn
				|| RoomStatus.RoomState == (int)SvRoomStates.None)
				return;

			botState = BotStates.WaitMyTurnOrMatchEnd;
			tcs = CreateTcs();
			await tcs.Task;
		}

		public async Task SendPingAsync()
		{
			tcs = CreateTcs();

			var msg = new Protocol.Actions.BuyProduct();
			msg.TierNo = 9999;
			Send(msg, (resp) =>
			{
				tcs.SetResult(true);
			});
			await tcs.Task;
		}

		public async Task SendHandActionAsync()
		{
			Debug.Assert(botState == BotStates.None);
			tcs = CreateTcs();

			var msg = new Protocol.Actions.HandAction();
			msg.ActionType = (int)HandActionTypes.Call;

			Send(msg, (resp) =>
			{
				bool success = (msg.ErrorCode == Protocol.ErrorCode.None);
				if (success)
				{
					this.RoomStatus = resp.RoomStatus;
					tcs.SetResult(success);
				}
				else if(msg.ErrorCode == Protocol.ErrorCode.HandActionNoEffect)
				{
					tcs.SetResult(success);
				}
				else
				{
					tcs.SetException(new Exception("ErrorCode:" + msg.ErrorCode));
				}
			});
			await tcs.Task;
		}
	}
}
