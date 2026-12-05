using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using HoldemHand;

namespace RoomServer.HoldemLogic
{
	public class HandEngine
	{
		CircularList<int> _playerIndices;
		int _buttonIdx;
		int _utgIdx;
		int _bbIdx;
		CachedHand _cache;
		OnRoomEvent _onRoomEvent;

		public bool IsPracticeMode {get; set;}
		public BetManager BetMgr { get; private set; }
		public PotManager PotMgr { get; private set; }
		public Worker[] Workers { get; private set; }
		public HandHistory History { get; private set; }
		/// <summary>현재 턴 유저. 'Workers'목록의 인덱스.</summary>
		public int Hero { get { return History.Hero; } }
		/// <summary>현재 턴 유저. 'Workers'목록의 인덱스.</summary>
		public Worker HeroWorker { get { return Workers[History.Hero]; } }
		public HandRandom HandRandom { get; set; }
		public long BaseChips { get; private set; }

		// 개발자 옵션
		public bool LetFirstUserLose { get; set; }

		/// <summary>핸드 시작 시 Worker 칩 합계. 정산 후 합계와 같아야 한다(R2 칩 보존 검증).</summary>
		public long StartChipSum { get; private set; }
		/// <summary>정산 후 (Worker 칩 합계 - 시작 합계). 0이 아니면 칩이 생기거나 사라진 것(로직 오류).</summary>
		public long ChipDelta { get; private set; }
		/// <summary>언콜드 벳을 돌려받은 Worker 인덱스(-1이면 없음)와 금액. 핸드 종료 시 설정된다.</summary>
		public int UncalledWorkerIdx { get; private set; }
		public long UncalledAmount { get; private set; }

		// 셔플된 덱(Fisher-Yates, HandRandom). 핸드마다 새로 섞는다.
		List<ulong> _deck = new List<ulong>(52);
		int _deckPos;

		public HandEngine(long baseChips)
		{
			BaseChips = baseChips;
			HandRandom = new HandRandom();
		}

		public void StartHand(HandHistory handHistory, CachedHand cachedHand, OnRoomEvent onEvent)
		{
			_cache = cachedHand;
			StartHand(handHistory, onEvent);
		}

		public void StartHand(HandHistory handHistory, OnRoomEvent onEvent)
		{
			_onRoomEvent = onEvent;

			#region Hand Setup
			Workers = handHistory.Workers;
			handHistory.HoleCards = new ulong[Workers.Length];
			handHistory.DealtCards = 0UL;
			handHistory.Flop = 0UL;
			handHistory.Turn = 0UL;
			handHistory.River = 0UL;

			//Setup the hand _history
			this.History = handHistory;

			History.CurrentRound = Round.Predeal;

			//Create a new map from player names to player chips for the BetManager
			List<long> workerChips = new List<long>();

			//Create a new list of players for the PlayerManager
			_playerIndices = new CircularList<int>();
			_playerIndices.Loop = true;

			StartChipSum = 0;
			ChipDelta = 0;
			UncalledWorkerIdx = -1;
			UncalledAmount = 0;
			for (int i = 0; i < Workers.Length; i++)
			{
				workerChips.Add(Workers[i].Money);
				StartChipSum += Workers[i].Money;
				if (Workers[i].SeatIdx == History.Button)
				{
					_buttonIdx = i;
				}
			}
			// 블라인드 순서의 시작(첫 번째 블라인드 = SB).
			// 3명 이상: 버튼 다음 사람이 SB.
			// 헤즈업(2명): 버튼이 SB, 상대가 BB. 프리플랍은 버튼(SB)이 먼저, 플랍 이후는 BB가 먼저 행동한다(R5).
			//   (기존: 2명이어도 버튼 다음 사람이 SB라 버튼이 BB를 냈다.)
			_utgIdx = (Workers.Length == 2) ? _buttonIdx : (_buttonIdx + 1) % Workers.Length;
			for (int i = _utgIdx; _playerIndices.Count < Workers.Length;)
			{
				_playerIndices.Add(i);
				i = (i + 1) % Workers.Length;
			}


			BetMgr = new BetManager(workerChips, History.BettingStructure, History.AllBlinds, History.Ante);
			PotMgr = new PotManager(Workers, BaseChips);
			PotMgr.ButtonWorkerIdx = _buttonIdx;
			#endregion

			if (BetMgr.In > 1)
			{
				GetBlinds();
				DealHoleCards();
				_onRoomEvent(new RoomEvent(RoomEventTypes.PredealEnd, "Predeal End"));
			}

			//_onRoomEvent(new RoomEvent(RoomEventTypes.RoundStarted, "Round [" + History.CurrentRound + "] Start"));
		}
		public void EnterPreflop()
		{
			History.CurrentRound = Round.Preflop;

			_onRoomEvent(new RoomEvent(RoomEventTypes.RoundStarted, "Round [" + History.CurrentRound + "] Start"));

			if (BetMgr.CanStillBet <= 1)
			{
				if (BetMgr.In <= 1)
				{
					payWinners();
					return;
				}
				else
				{
					// ??
				}
			}

			prepareRound();
		}

		void prepareRound()
		{
			int pIdx = GetFirstToAct(History.CurrentRound == Round.Preflop);

			History.CurrentBetLevel = BetMgr.BetLevel;
			History.Pot = PotMgr.Total;
			History.Hero = pIdx;
		}

		public void AddAction(Action action)
		{
			List<Action> curRoundActions = null;
			switch (History.CurrentRound)
			{
				case Round.Preflop: curRoundActions = History.PreflopActions; break;
				case Round.Flop: curRoundActions = History.FlopActions; break;
				case Round.Turn: curRoundActions = History.TurnActions; break;
				case Round.River: curRoundActions = History.RiverActions; break;
			}
			if (action.WorkerIdx != History.Hero)
				throw new Exception("Logic Error. (action.WorkerIdx != History.Hero)");

			addAction(History.Hero, action, curRoundActions);

			if (!BetMgr.CheckRoundOver())
			{
				History.CurrentBetLevel = BetMgr.BetLevel;
				History.Pot = PotMgr.Total;
				History.Hero = _playerIndices.Next;
				return;
			}
			// Round is over

			if (BetMgr.In <= 1)
			{
				payWinners();
				_onRoomEvent(new RoomEvent(RoomEventTypes.Winners, "Pay Winners"));
				return;
			}



			while (true)
			{
				if (History.CurrentRound == Round.Preflop)
				{
					DealFlop();
					if (IsPracticeMode)
						resetAiRaiseCnts();
					History.CurrentRound = Round.Flop;
				}
				else if (History.CurrentRound == Round.Flop)
				{
					DealTurn();
					if (IsPracticeMode)
						resetAiRaiseCnts();
					History.CurrentRound = Round.Turn;
				}
				else if (History.CurrentRound == Round.Turn)
				{
					DealRiver();
					if (IsPracticeMode)
						resetAiRaiseCnts();
					History.CurrentRound = Round.River;
				}
				else if (History.CurrentRound == Round.River)
				{
					payWinners();
					History.ShowDown = true;
					//_onRoomEvent(new RoomEvent("Show Down!"));

					History.CurrentRound = Round.Over;
					_onRoomEvent(new RoomEvent(RoomEventTypes.Winners, "Pay Winners"));
					return;
				}

				if (BetMgr.CanStillBet > 1)
				{
					prepareRound();

					_onRoomEvent(new RoomEvent(RoomEventTypes.RoundStarted, "Round [" + History.CurrentRound + "] Start"));
					return;
				}
				_onRoomEvent(new RoomEvent(RoomEventTypes.RoundStarted, "Round [" + History.CurrentRound + "] Start"));

				if (BetMgr.In <= 1)
				{
					payWinners();
					History.CurrentRound = Round.Over;
					_onRoomEvent(new RoomEvent(RoomEventTypes.Winners, "Pay Winners"));
					return;
				}

			}
		}

		private void resetAiRaiseCnts()
		{
			foreach (var worker in Workers)
				worker.AiRaiseCnt = 0;
		}

		private void payWinners()
		{
			if (History.Winners != null) // 중복 정산 방지
				return;

			// R1: 아무도 콜하지 않은 베팅은 먼저 돌려준다(팟에서 빼고 본인 스택으로).
			long uncalled;
			int uncalledIdx = PotMgr.TakeUncalledBet(out uncalled);
			Winner refund = null;
			if (uncalledIdx >= 0 && uncalled > 0)
			{
				Workers[uncalledIdx].Money += uncalled;
				BetMgr.ReturnUncalled(uncalledIdx, uncalled);
				UncalledWorkerIdx = uncalledIdx;
				UncalledAmount = uncalled;
				refund = new Winner(Workers[uncalledIdx].WorkerIdx, Workers[uncalledIdx].Name, "Uncalled ", uncalled, 0, true);
				History.Pot = PotMgr.Total;
			}

			for (int i = 0; i < History.Scores.Length; i++)
				if (!History.Folded[i])
				{
					int numCards = 2 + (History.Flop == 0 ? 0 : 3) + (History.Turn == 0 ? 0 : 1) + (History.River == 0 ? 0 : 1);
					History.Scores[i] = HoldemHand.Hand.Evaluate(History.HoleCards[i] | History.Board, numCards);
				}


			List<Winner> winners = PotMgr.GetWinners(History.Scores);

			// MergedWinners: 승자 연출·JudgeInfo용(반환은 제외). Winner 객체를 복사해 Winners의 팟별 금액이 바뀌지 않게 한다.
			List<Winner> merged = new List<Winner>();
			foreach (Winner winner in winners)
			{
				Winner found = merged.Find(w => w.WorkerIdx == winner.WorkerIdx);
				if (found != null)
					found.Add(winner.Amount);
				else
					merged.Add(new Winner(winner.WorkerIdx, winner.Nickname, winner.Pot, winner.Amount, winner.Score));
			}

			if (refund != null)
				winners.Add(refund); // History.Winners에는 반환도 남긴다(IsRefund=true)

			History.MergedWinners = merged;
			History.Winners = winners;

			// R2: 칩 보존 검증. 핸드 시작 합계 == 정산 후 합계(레이크 도입 시 레이크 포함)
			long endSum = 0;
			for (int i = 0; i < Workers.Length; i++)
				endSum += Workers[i].Money;
			ChipDelta = endSum - StartChipSum;
			if (ChipDelta != 0)
				_onRoomEvent(new RoomEvent(RoomEventTypes.ChipMismatch, "start=" + StartChipSum + " end=" + endSum + " delta=" + ChipDelta));
		}

		/// <summary>이번 핸드에서 이 Worker가 돌려받은 언콜드 벳 금액.</summary>
		public long GetUncalledReturn(int workerIdx)
		{
			return (workerIdx == UncalledWorkerIdx) ? UncalledAmount : 0;
		}

		//public void GetBets(List<Action> curRoundActions)
		//{
		//	bool roundOver = false;

		//	int pIdx = GetFirstToAct(_history.CurrentRound == Round.Preflop);

		//	//keep getting bets until the round is over
		//	while (!roundOver)
		//	{
		//		_history.CurrentBetLevel = _betManager.BetLevel;
		//		_history.Pot = _potManager.Total;
		//		_history.Hero = pIdx;

		//		//get the next player's action
		//		ActionTypes actionType; double amount;
		//		_seats[pIdx].Brain.GetAction(_history, out actionType, out amount);

		//		AddAction(pIdx, new Action(_seats[pIdx].Name, actionType, amount), curRoundActions);

		//		roundOver = _betManager.RoundOver;

		//		if (!roundOver)
		//			pIdx = _playerIndices.Next;
		//	}

		//}

		private int GetFirstToAct(bool preflop)
		{
			int desired = ((preflop ? _bbIdx : _buttonIdx) + 1) % Workers.Length;
			while (!_playerIndices.Contains(desired)) { desired = (desired + 1) % Workers.Length; }
			while (_playerIndices.Next != desired) { }

			return desired;
		}

		private void addAction(int pIdx, Action action, List<Action> curRoundActions)
		{
			if (History.Folded[pIdx] || History.AllIn[pIdx])
				throw new Exception("A action is not allowed after 'Fold' or 'AllIn'.");
			HandActionTypes actionTypeBackup = action.ActionType;
			double amountBackup = action.Amount;
			bool allInBackup = action.AllIn;

			action = BetMgr.GetValidatedAction(action);

			_onRoomEvent(new RoomEvent(RoomEventTypes.Debug, "Player" + (pIdx + 1) + " " + actionTypeBackup + " with $" + amountBackup));


			if (actionTypeBackup != action.ActionType || amountBackup != action.Amount || allInBackup != action.AllIn)
				_onRoomEvent(new RoomEvent(pIdx, action, "(Fixed: Player" + (pIdx + 1) + " " + action.ActionType + " with $" + action.Amount + ")"));

			// R13: 부적합 액션은 거부하지 않고 기존처럼 보정하되(클라이언트가 거부 응답을 처리하지 못해 멈춤) 의미 있는 보정은 별도 이벤트로 알린다.
			// 임시 가정: 클라이언트가 InvalidAction 재요청 흐름을 지원하기 전까지 보정+로그 유지.
			//  - 액션 종류가 바뀐 경우(체크 불가 체크→폴드, 레이즈 권한 없음→콜 등). 콜할 금액이 없는 콜→체크는 제외
			//  - 올인이 아닌 베팅/레이즈 금액이 바뀐 경우(최소 레이즈 미만→최소)
			bool typeChanged = actionTypeBackup != action.ActionType
				&& !(actionTypeBackup == HandActionTypes.Call && action.ActionType == HandActionTypes.Check)
				&& !(actionTypeBackup == HandActionTypes.Bet && action.ActionType == HandActionTypes.Raise)
				&& !(actionTypeBackup == HandActionTypes.Raise && action.ActionType == HandActionTypes.Bet);
			bool betAmountChanged = (action.ActionType == HandActionTypes.Bet || action.ActionType == HandActionTypes.Raise)
				&& !action.AllIn && amountBackup != action.Amount;
			bool isForced = actionTypeBackup == HandActionTypes.PostAnte || actionTypeBackup == HandActionTypes.PostSmallBlind || actionTypeBackup == HandActionTypes.PostBigBlind;
			if (!isForced && (typeChanged || betAmountChanged))
				_onRoomEvent(new RoomEvent(RoomEventTypes.ActionCorrected, "worker=" + pIdx + " round=" + History.CurrentRound
					+ " req=" + actionTypeBackup + "(" + amountBackup + ") -> " + action.ActionType + "(" + action.Amount + (action.AllIn ? ",AllIn" : "") + ")"
					+ " toCall=" + (BetMgr.MostCommitted - BetMgr.committedTotal[pIdx]) + " minRaise=" + BetMgr.MinRaise + " canRaise=" + BetMgr.CanRaise(pIdx)));

			BetMgr.Commit(action);
			if(curRoundActions != null) // Predeal은 actoins없음.
				curRoundActions.Add(action);

			if (action.Amount > 0)
				Workers[pIdx].Money -= action.Amount;

			//update the pots
			PotMgr.AddAction(pIdx, action);

			if (action.ActionType == HandActionTypes.None)
				throw new Exception("Must have an action");

			//if the player either folded or went all-in, they can no longer
			//bet so remove them from the player pool
			if (action.ActionType == HandActionTypes.Fold)
			{
				_playerIndices.Remove(pIdx);
				History.Folded[pIdx] = true;
			}
			else if (action.AllIn)
			{
				_playerIndices.Remove(pIdx);
				History.AllIn[pIdx] = true;
			}

		}

		/// <summary>
		/// 현재 턴이 아닌 유저가 나간 경우를 특별 처리.
		/// 
		/// </summary>
		/// <param name="actorIdx"></param>
		public void OnNonHeroExit(int actorIdx)
		{
			if (actorIdx == History.Hero && History.CurrentRound != Round.Predeal)
			{
				Debug.Assert(false);
				return;
			}

			List<Action> curRoundActions = null;
			switch (History.CurrentRound)
			{
				case Round.Preflop: curRoundActions = History.PreflopActions; break;
				case Round.Flop: curRoundActions = History.FlopActions; break;
				case Round.Turn: curRoundActions = History.TurnActions; break;
				case Round.River: curRoundActions = History.RiverActions; break;
			}

			if (!History.Folded[actorIdx] && !History.AllIn[actorIdx])
			{
				addAction(actorIdx, new Action(actorIdx, Workers[actorIdx].Name, HandActionTypes.Fold, 0), curRoundActions);

				if (BetMgr.In <= 1)
				{
					payWinners();
					_onRoomEvent(new RoomEvent(RoomEventTypes.Winners, "Pay Winners"));
				}
			}
		}

		public void GetBlinds()
		{
			if (History.Ante > 0)
				for (int i = _utgIdx, count = 0; count < Workers.Length; i = (i + 1) % Workers.Length, count++)
					addAction(i, new Action(Workers[i].WorkerIdx, Workers[i].Name, HandActionTypes.PostAnte, History.Ante), History.PredealActions);

			// If there is no small blind, the big blind is the utg player, otherwise they're utg+1
			_bbIdx = _playerIndices.Next;
			if (History.SmallBlind > 0)
			{

				// If there was an ante and the small blind was put all-in, they can't post the small blind
				if (_playerIndices.Contains(_utgIdx))
				{
					addAction(_bbIdx,
							  new Action(Workers[_bbIdx].WorkerIdx, Workers[_bbIdx].Name, HandActionTypes.PostSmallBlind, History.SmallBlind),
							  History.PredealActions);
				}
				_bbIdx = _playerIndices.Next;
			}
			if (History.BigBlind > 0)
				if (_playerIndices.Contains(_bbIdx))
					addAction(_bbIdx,
							  new Action(Workers[_bbIdx].WorkerIdx, Workers[_bbIdx].Name, HandActionTypes.PostBigBlind, History.BigBlind),
							  History.PredealActions);
		}

		ulong testHole = 0;
		ulong testFlop = 0;
		ulong testRiver = 0;
		ulong testTurn = 0;
		/// <summary>
		/// 52장 중 이미 나간 카드(dealtMask)를 뺀 덱을 Fisher-Yates로 섞는다(E7: 암호학적 난수 HandRandom 사용).
		/// </summary>
		void shuffleDeck(ulong dealtMask)
		{
			_deck.Clear();
			for (int card = 0; card < Const.CardTotalCnt; card++)
			{
				ulong bit = new CardId(card).ToBit();
				if ((dealtMask & bit) == 0)
					_deck.Add(bit);
			}
			this.HandRandom.Shuffle(_deck);
			_deckPos = 0;
		}

		/// <summary>섞인 덱 위에서부터 n장(이미 나간 카드는 건너뜀).</summary>
		ulong drawCards(int n)
		{
			ulong result = 0;
			int got = 0;
			while (got < n)
			{
				if (_deckPos >= _deck.Count)
					throw new Exception("Deck is empty.");
				ulong bit = _deck[_deckPos++];
				if ((History.DealtCards & bit) != 0 || (result & bit) != 0)
					continue;
				result |= bit;
				got++;
			}
			return result;
		}

		public void DealHoleCards()
		{
			bool firstUserFound = false;
			testFlop = testRiver = testTurn = 0;
			if(LetFirstUserLose)
			{
				testHole = (new CardId(CardSuitType.Club, CardRankType.Two).ToBit() | new CardId(CardSuitType.Heart, CardRankType.Jack).ToBit());
				testFlop = new CardId(CardSuitType.Club, CardRankType.Eight).ToBit() | new CardId(CardSuitType.Heart, CardRankType.Four).ToBit() | new CardId(CardSuitType.Spade, CardRankType.Three).ToBit();
				testTurn = new CardId(CardSuitType.Club, CardRankType.Six).ToBit();
				testRiver = new CardId(CardSuitType.Diamond, CardRankType.Seven).ToBit();
				History.DealtCards = History.DealtCards | testHole | testFlop | testTurn | testRiver;
			}

			if (_cache == null)
				shuffleDeck(History.DealtCards);

			for (int i = 0; i < Workers.Length; i++)
			{
				if (LetFirstUserLose && !firstUserFound && !Workers[i].IsAI)
				{
					firstUserFound = true;
					History.HoleCards[i] = _cache != null ? _cache.HoleCards[i] : testHole;
				}
				else
				{
					History.HoleCards[i] = _cache != null ? _cache.HoleCards[i] : drawCards(2);
				}
#if DEBUG
				History._HandCardIds[i] = Util.CardBitsToArray(History.HoleCards[i]);
#endif
				
				//History.HoleCards[i] = new CardId(CardSuitType.Club+i, CardRankType.Ace).ToBit() | new CardId(CardSuitType.Club, CardRankType.King).ToBit();
				//if(i==0)
				//	History.HoleCards[i] = new CardId(28).ToBit() | new CardId(48).ToBit();
				//else
				//	History.HoleCards[i] = new CardId(23).ToBit() | new CardId(46).ToBit();
				History.DealtCards = History.DealtCards | History.HoleCards[i];
			}
		}

		public void DealFlop()
		{
			History.Flop = _cache != null ? _cache.Flop : drawCards(3);
			if (testFlop != 0)
				History.Flop = testFlop;

			//History.Flop = new CardId(CardSuitType.Club, CardRankType.Queen).ToBit()| new CardId(CardSuitType.Club, CardRankType.Jack).ToBit()| new CardId(CardSuitType.Club, CardRankType.Ten).ToBit();
			//History.Flop = new CardId(1).ToBit() | new CardId(12).ToBit() | new CardId(16).ToBit();
			History.DealtCards = History.DealtCards | History.Flop;
		}

		public void DealTurn()
		{
			History.Turn = _cache != null ? _cache.Turn : drawCards(1);
			if (testTurn != 0)
				History.Turn = testTurn;
			//History.Turn = new CardId(CardSuitType.Club, CardRankType.Nine).ToBit();
			//History.Turn = new CardId(38).ToBit();
			History.DealtCards = History.DealtCards | History.Turn;
		}

		public void DealRiver()
		{
			History.River = _cache != null ? _cache.River : drawCards(1);
			if (testRiver != 0)
				History.River = testRiver;

			//History.River = new CardId(CardSuitType.Club, CardRankType.Eight).ToBit();
			//History.River = new CardId(15).ToBit();
			History.DealtCards = History.DealtCards | History.River;
		}

	}
}
