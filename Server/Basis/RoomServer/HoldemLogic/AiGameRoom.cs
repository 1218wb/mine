using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	/*	

		public class AIGameRoom
		{
			public static AIGameRoom Instance;

			public bool FinishQuick;

			int HandCnt = -1;
			int DealerIdx = -1;
			Actor[] _AiPlayers;
			Actor[] _players;
			HandEngine _engine;
			Seat[] _seats;

			RoomStates _state = RoomStates.None;

			DateTime _stateStartTime;
			TimeSpan _stateTimer;

			class User
			{
				public string Name;
			}
			User _oneUser;

			public AIGameRoom()
			{

				AIGameRoom.Instance = this;

				_engine = new HandEngine();

				HandCnt = 0;
				DealerIdx = 0;

				_AiPlayers = new Actor[4];
				_AiPlayers[0] = new Actor(0, "AI_1", 0, Const.DevTestAutoBuyIn, new SmartAI());
				_AiPlayers[1] = new Actor(1, "AI_2", 1, Const.DevTestAutoBuyIn, new SmartAI());
				_AiPlayers[2] = new Actor(2, "AI_3", 2, Const.DevTestAutoBuyIn, new SmartAI());
				_AiPlayers[3] = new Actor(3, "AI_4", 3, Const.DevTestAutoBuyIn, new SmartAI());

				for (int i = 0; i < 4; i++)
					AccessAI(i).AIMode = AIModes.AlwaysAllIn;

				//_seats[4] = new Seat(4, "", 0, null);

				_seats = new Seat[5];
				_seats[0] = new Seat(0, _AiPlayers[0], -1);
				_seats[1] = new Seat(1, _AiPlayers[1], -2);
				_seats[2] = new Seat(2, _AiPlayers[2], -3);
				_seats[3] = new Seat(3, _AiPlayers[3], -4);
				_seats[4] = new Seat(4, null, 0);

				createAIPlayers();

				//if (canStartNewHand())
				//	startNewHand();
			}

			public SmartAI AccessAI(int seatNo)
			{
				return _AiPlayers[seatNo].Brain as SmartAI;
			}

			void startNewHand()
			{
				HandCnt++;
				for (int i = 0; i < _seats.Length; i++)
				{
					DealerIdx = (DealerIdx + 1) % _seats.Length;
					if (_seats[DealerIdx].UID != 0)
						break;
				}

				if (_oneUser != null)
					_seats[4].CreatePlayer(_oneUser.Name, Const.DevTestAutoBuyIn, 1);
				else
					_seats[4].SetEmpty();

				// BuyIn
				buyIn();

				List<Actor> players = new List<Actor>();
				foreach (var seat in _seats)
					if (seat.UID != 0)
						players.Add(seat.Player);

				_players = players.ToArray();

				var handHistory = new HandHistory(_players, (ulong)HandCnt, (uint)DealerIdx, new double[] { Const.DevTestSBMoney, Const.DevTestBBMoney }, 0, BettingLimitType.NoLimit);

				_engine.StartHand(handHistory, onRoomEvent);



			}

			public void Update(TimeSpan delta)
			{
				_stateTimer += delta;

				if (_state == RoomStates.HandRoundActions
					&& _players[_engine.Hero].Brain != null)
				{
					long aiTimeout = TimeSpan.TicksPerSecond * 3;
					if (_engine.History.CurrentActions.Count == 0 && _engine.History.CurrentRound >= Round.Flop)
					{
						aiTimeout += (_engine.History.CurrentRound == Round.Flop) ? Const.FlopCardShowDurTime.Ticks : Const.OneCardShowDurTime.Ticks;
					}

					if(_stateTimer.Ticks > aiTimeout || this.FinishQuick)
					{
						HandActionTypes actionType;
						double amount;
						_players[_engine.Hero].Brain.GetAction(_engine, _players[_engine.Hero], out actionType, out amount);

						onPlayerAction(_engine.Hero, actionType, amount);

						//refreshState();

					}
				}

				if (_state == RoomStates.None)
					onUpdateStateNone();
				else if(_state == RoomStates.PredealShow)
					onUpdateStatePredealShow();
				else if (_state == RoomStates.RoundActions)
					onUpdateStateRoundActions();
				else if (_state == RoomStates.ShowWinners)
					onUpdateStateShowWinners();
			}





			public void AddUserPlayer()
			{
				//_seats[4].CreatePlayer("아이유", 100);
				_oneUser = new User() { Name = "아이유" };
			}

			public void RemoveUserPlayer()
			{
				_oneUser = null;
				_seats[4].UID = 0;
			}

			public void OnRecvSeatAction(ActionTypes type, double chips)
			{
				int playerIdx = 4;// _seats[seat].Player.PlayerIdx;
				onPlayerAction(playerIdx, type, chips);
			}

			void onPlayerAction(int playerIdx, ActionTypes actionType, double chips)
			{
				_engine.AddAction(actionType, chips);
				//refreshRoomState();

				if (_engine.History.Winners != null)
					changeState(RoomStates.ShowWinners);
				else
					changeState(RoomStates.RoundActions);

				int seatNo = _players[playerIdx].SeatIdx;
				bool roundChanged = (_engine.History.CurrentRound == Round.Flop
					|| _engine.History.CurrentRound == Round.Turn
					|| _engine.History.CurrentRound == Round.River)
					&& _engine.History.CurrentActions.Count == 0;
				double betAmount = _engine.BetMgr.committedThisRound[_players[playerIdx].Name];
				_SendSyncHandAction(seatNo, actionType, roundChanged, chips, betAmount);
			}

			void onPlayerEnter()
			{
				//refreshRoomState();
			}

			void onPlayerExit()
			{
				//NetSyncPlayerExit net = new NetSyncPlayerExit(BuildStatus());
				//net.Send(() => { });
			}

			void buyIn()
			{
				foreach (Seat seat in _seats)
				{
					if (seat.Player != null && seat.Player.Money < Const.DevTestBBMoney)
						seat.Player.Money = Const.DevTestAutoBuyIn;
				}
			}

			bool canStartNewHand()
			{
				return true;
				//int numValidPlayers = 0;
				//foreach(Seat seat in _seats)
				//{
				//	// BB이상이면 참가가능한가??
				//	if (seat.UID != 0 && seat.Player.Chips >= Const.DevTestBBMoney)
				//		numValidPlayers++;
				//}
				//return numValidPlayers >= 2;
			}

			void changeState(RoomStates nextState)
			{
				//FrDebug.Log("<color=blue>SvRoom change state [" + _state + "] to [" + nextState + "]</color>");

				if (_state == nextState)
				{
					if (_state != RoomStates.RoundActions)
					{
						//FrDebug.Error("Invalid state transition [" + _state + "] to [" + nextState + "]");
						return;
					}
				}
				RoomStates oldState = _state;
				_state = nextState;
				_stateTimer = new TimeSpan();
				_stateStartTime = DateTime.Now;

				switch (_state)
				{
					case RoomStates.None:
						onEnterStateNone();
						break;
					case RoomStates.PredealShow:
						onEnterStatePredealShow();
						break;
					case RoomStates.WaitHandAction:
						bool isFirst = oldState == RoomStates.PredealShow;
						onEnterStateRoundActions(isFirst);
						break;
					case RoomStates.WinnerShow:
						onEnterStateShowWinners();
						break;
					default:
						break;
				}
			}

			void onEnterStateNone() { }

			// [Enter State] PredealShow
			void onEnterStatePredealShow()
			{
				_engine.EnterPreflop();
				//NetSyncPredeal net = new NetSyncPredeal(BuildStatus());
				//net.Send(() => { });
			}

			// [Update State] PredealShow
			void onUpdateStatePredealShow()
			{
				if (_stateTimer.Ticks >= Const.PredealShowUnitTime.Ticks * _players.Length * 2 + Const.PredealShowBufferTime.Ticks)
				{
					//_engine.EnterPreflop();
					changeState(RoomStates.WaitHandAction);
				}
			}

			// [Enter State] RoundActions
			void onEnterStateRoundActions(bool isFirst)
			{
			}

			// [Update State] RoundActions
			void onUpdateStateRoundActions()
			{
				long duration = Const.ActionTimeoutForSv.Ticks;
				if (_engine.History.CurrentActions.Count == 0 && _engine.History.CurrentRound >= Round.Preflop)
				{
					duration += Const.RoundLastActionShowDurTime.Ticks;
				}

				if (_engine.History.CurrentActions.Count == 0 && _engine.History.CurrentRound >= Round.Flop)
				{
					if (_engine.History.CurrentRound == Round.Flop)
						duration += Const.FlopCardShowDurTime.Ticks;
					else
						duration += Const.OneCardShowDurTime.Ticks;
				}

				// 클라가 방을 나간 경우
				int seat = _players[_engine.Hero].SeatIdx;
				if (_seats[seat].UID == 0)
				{
					postDefaultAction();
				}

				// 클라에서 액션이 안오는 경우
				if (_stateTimer.Ticks >= duration)
				{
					postDefaultAction();
				}
			}

			void onEnterStateShowWinners()
			{
				this.FinishQuick = false;
			}

			void onUpdateStateShowWinners()
			{
				long duration = _engine.History.Winners.Count * Const.WinnerShowDurTime.Ticks;
				if (_stateTimer.Ticks >= duration)
				{
					//if (canStartNewHand())
					//	startNewHand();
					//else
						changeState(RoomStates.None);
				}
			}

			void postDefaultAction()
			{
				onPlayerAction(_engine.Hero, ActionTypes.Fold, 0);
			}

			void createAIPlayers()
			{
			}

			//void refreshRoomState()
			//{
			//	switch (_state)
			//	{
			//		case RoomStates.None:
			//			buyIn();
			//			if (canStartNewHand())
			//				startNewHand();
			//			break;
			//		//case States.Predeal:
			//		//	if (_engine.History.Winners != null)
			//		//		changeState(States.ShowWinners);
			//		//	break;
			//		case RoomStates.RoundActions:
			//			if (_engine.History.Winners != null)
			//				changeState(RoomStates.ShowWinners);
			//			break;
			//		case RoomStates.ShowWinners:
			//			break;
			//	}
			//}

			void onRoomEvent(RoomEvent e)
			{
				//if (e.Type == RoomEventTypes.RoundStarted && _engine.History.CurrentRound > Round.Predeal)
				//	changeState(RoomStates.CommunityOpening);
			}

			public RoomStatus BuildStatus()
			{
				var history = _engine.History;
				var betMgr = _engine.BetMgr;

				var status = new RoomStatus();

				status.MySeat = (_seats[4].Player != null && _seats[4].UID != 0) ? 4 : -1;
				status.MyCard0 = -1;
				status.MyCard1 = -1;
				if (status.MySeat != -1 && history.CurrentRound > Round.Predeal)
				{
					status.MyCard0 = Util.ExtractCardIds(history.HoleCards[4], 0);
					status.MyCard1 = Util.ExtractCardIds(history.HoleCards[4], 1);
				}
					status.State = _state;
				status.Round = history.CurrentRound;

				status.Dealer = (int)_engine.History.Button;

				// seats
				for (int i = 0; i < _seats.Length; i++)
					status.Seats.Add(new Protocol.Type.Seat()
					{
						PlayerName = _seats[i].PlayerName,
						Chips = _seats[i].Chips,
						CallAmount = _seats[i].Player == null ? 0 : (betMgr.MostCommitted - betMgr.committedTotal[_seats[i].PlayerName]),
						PlayerUID = _seats[i].Player == null ? 0 : _seats[i].UID,
						CommittedThisRound = _seats[i].Player == null ? 0 : betMgr.committedThisRound[_seats[i].PlayerName],
						LastAction = _seats[i].Player == null ? ActionTypes.None : betMgr.lastActionThisRound[_seats[i].PlayerName]
					});

				status.MinRaise = betMgr.MinRaise;

				// community cards
				if (history.Flop != 0)
					status.CommCards.AddRange(Util.CardBitsToArray(history.Flop).ToList());
				if (history.Turn != 0)
					status.CommCards.Add(Util.ExtractCardIds(history.Turn, 0));
				if (history.River != 0)
					status.CommCards.Add(Util.ExtractCardIds(history.River, 0));

				status.BetLevel = history.CurrentBetLevel;
				status.HeroSeat = _players[history.Hero].SeatIdx;
				status.stateStartTime = _stateStartTime;
				//status.NewCardOpen = (_engine.History.CurrentActions.Count == 0 && _engine.History.CurrentRound >= Round.Flop);
				status.TotalPot = _engine.PotMgr.Total;
				status.PrevTotalPot = betMgr.TotalCommitedUpToLastRound;
				status.Pots = new List<double>();
				foreach (var pot in _engine.PotMgr.Pots)
					status.Pots.Add(pot.Size);

				//Fold List?
				for(int i=0; i<history.Players.Length; i++)
				{
					if (history.Folded[i])
						status.Seats[history.Players[i].SeatIdx].HasFold = true;
				}

				if (history.Winners != null)
				{
					status.Judges = new List<JudgeInfo>();
					for(int i=0; i<history.Players.Length; i++)
					{
						var player = history.Players[i];

						var judge = new JudgeInfo() { SeatNo = _players[player.ActorIdx].SeatIdx, HoleCard0=-1, HoleCard1=-1 };
						// ShowDown
						if (!history.Folded[player.ActorIdx])
						{
							bool showCards = history.ShowDown;
							if (!showCards && history.Winners.FindIndex(w => w.PlayerNo == i) != -1)
								showCards = true;

							if (showCards)
							{
								ulong holeCardBits = history.HoleCards[judge.SeatNo];
								int[] holdCards = Util.CardBitsToArray(holeCardBits);
								judge.HoleCard0 = holdCards[0];
								judge.HoleCard1 = holdCards[1];
								int numCards = 2 + (history.Flop == 0 ? 0 : 3) + (history.Turn == 0 ? 0 : 1) + (history.River == 0 ? 0 : 1);
								judge.HandType = (HandRankType)(int)HoldemHand.Hand.EvaluateType(holeCardBits | history.Board, numCards);
							}
						}
						status.Judges.Add(judge);
					}
					foreach (var winner in history.Winners)
					{
						var judge = status.Judges[winner.PlayerNo];
						judge.IsWinner = true;
						judge.WinChips = winner.Amount;
					}
				}

				return status;
			}

			void _SendSyncHandAction(int seatNo, ActionTypes actionType, bool roundChanged, double chips, double betThisRound)
			{
				NetSyncHandAction net = new NetSyncHandAction(seatNo, actionType, betThisRound, roundChanged, BuildStatus());
				net.Send(() => { });
			}
		}

	*/

}

