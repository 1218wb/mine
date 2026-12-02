using Google.Protobuf;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bot
{
	public partial class BotClientTask /*_Messages */
	{
		public void OnPreMessage(Engine.Framework.INotifier notifier, IMessage msg)
		{
			//Debug.WriteLine($"type:{msg.GetType()} - {msg.ToString()}");
			LastReceivedProtocol3 = LastReceivedProtocol2;
			LastReceivedMessage3 = LastReceivedMessage2;
			LastReceivedProtocol2 = LastReceivedProtocol;
			LastReceivedMessage2 = LastReceivedMessage;
			LastReceivedProtocol = msg.GetType();
			LastReceivedMessage = msg;
		}

		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.Error msg)
		{
			LastErrorCode = msg.ErrorCode;
			if (tcs != null && !tcs.Task.IsCompleted)
			{
				tcs.SetException(new Exception("(Sync)ErrorCode:" + LastErrorCode));
			}
		}

		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Actions.Encript msg)
		{
			Console.WriteLine($"OnMessage<Encypt>({msg.IV},{msg.Key})");

			SetEncript(msg.Key, msg.IV);

			if (IsFrontClient)
			{
				this.State = States.Ready;
				doCheckVersion();
			}
			else
			{
				doLogin();
			}
		}


		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.PlayerInfo msg)
		{
			PlayerStatus = msg.PlayerStatus;

		}

		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.WealthInfo msg)
		{
			PlayerStatus.Money = msg.WealthStatus.Money;
		}

		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomPredeal msg)
		{
			this.RoomStatus = msg.RoomStatus;
			//SeatIdx = this.RoomStatus.FindSeatIdx(PlayerStatus.Uid);
		}

		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomPreflop msg)
		{
			this.RoomStatus.HeroSeat = msg.HeroSeat;
			this.RoomStatus.RoomState = (int)SvRoomStates.WaitHandAction;

			var seat = this.RoomStatus.FindSeat(PlayerStatus.Uid);
			int seatIdx = seat == null ? -1 : seat.SeatIdx;
			long money = seat == null ? -1 : seat.Money;
			Debug.WriteLine($"                      RoomPreflop mySeat[{seatIdx}] HeroSeat[{msg.HeroSeat}] botState[{botState}] money[{money}] ");
			if (seat != null && !seat.HasFold && seat.Money > 0 && botState == BotStates.WaitMyTurnOrMatchEnd)
			{
				if (msg.HeroSeat == seat.SeatIdx)
				{
					botState = BotStates.None;

					//if (PlayerStatus.Money <= 0)
					//{
					//	tcs.SetException(new Exception("LogicError - NoMoney"));
					//	return;
					//}
					Debug.WriteLine($"                      RoomPreflop mySeat[{seatIdx}] tcs.SetResult()");
					tcs.SetResult(true);
				}
			}
		}

		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomHandAction msg)
		{
			this.RoomStatus = msg.RoomStatus;

			checkBotState();
			
		}

		void checkBotState()
		{
			var seat = this.RoomStatus.FindSeat(PlayerStatus.Uid);

			if (seat != null && !seat.HasFold && seat.Money > 0 && botState == BotStates.WaitMyTurnOrMatchEnd)
			{
				if (this.RoomStatus.RoomState == (int)SvRoomStates.WaitHandAction && this.RoomStatus.HeroSeat == seat.SeatIdx)
					botState = BotStates.None;
				else if (this.RoomStatus.RoomState == (int)SvRoomStates.WaitBuyIn || this.RoomStatus.RoomState == (int)SvRoomStates.None)
					botState = BotStates.None;
				if (botState == BotStates.None)
					tcs.SetResult(true);
			}
		}

		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomUpdateState msg)
		{
			this.RoomStatus = msg.RoomStatus;
			var seat = this.RoomStatus.FindSeat(PlayerStatus.Uid);

			if (seat != null && botState == BotStates.WaitMyTurnOrMatchEnd)
			{
				if (this.RoomStatus.RoomState == (int)SvRoomStates.WaitBuyIn || this.RoomStatus.RoomState == (int)SvRoomStates.None)
				{
					botState = BotStates.None;
					tcs.SetResult(true);
				}
			}
		}

		/// <summary> 룸 유저 입장 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomUserEnter msg)
		{
		}

		/// <summary> 룸 유저 퇴장 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomUserExit msg)
		{
			this.RoomStatus = msg.RoomStatus;

			// hero인 유저가 퇴장하는 경우가 있으므로 BotState를 체크.
			checkBotState();
		}

		/// <summary> 내가 강퇴 당함 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Actions.ExitRoom msg)
		{
		}

		/// <summary> Room Speech (대화) </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.Speech msg)
		{
		}

		/// <summary> 리그 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.LeagueInfo msg)
		{

		}
		/// <summary> 리그 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.LeaguePartialInfo msg)
		{
		}

		/// <summary> 리그 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.LeagueSettleBegin msg)
		{
		}

		/// <summary> 리그 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.LeagueSettleEnd msg)
		{
		}

		/// <summary> 친구 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Actions.GetFriendsStatus msg)
		{
		}

		/// <summary> 유저의 카드 공개 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.ShowHoleCards msg)
		{
		}

		/// <summary> 티커 메시지 변동 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.TickerInfo msg)
		{
		}
	}
}
