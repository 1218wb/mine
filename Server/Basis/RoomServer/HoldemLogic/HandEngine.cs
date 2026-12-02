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

			for (int i = 0; i < Workers.Length; i++)
			{
				workerChips.Add(Workers[i].Money);
				if (Workers[i].SeatIdx == History.Button)
				{
					_buttonIdx = i;
					_utgIdx = (i + 1) % Workers.Length;
				}
			}
			for (int i = (_buttonIdx + 1) % Workers.Length; _playerIndices.Count < Workers.Length;)
			{
				_playerIndices.Add(i);
				i = (i + 1) % Workers.Length;
			}


			BetMgr = new BetManager(workerChips, History.BettingStructure, History.AllBlinds, History.Ante);
			PotMgr = new PotManager(Workers, BaseChips);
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
			for (int i = 0; i < History.Scores.Length; i++)
				if (!History.Folded[i])
				{
					int numCards = 2 + (History.Flop == 0 ? 0 : 3) + (History.Turn == 0 ? 0 : 1) + (History.River == 0 ? 0 : 1);
					History.Scores[i] = HoldemHand.Hand.Evaluate(History.HoleCards[i] | History.Board, numCards);
				}


			List<Winner> winners = PotMgr.GetWinners(History.Scores);
			History.Winners = winners;

			History.MergedWinners = new List<Winner>();
			foreach (Winner winner in winners)
			{
				Winner found = History.MergedWinners.Find(w => w.WorkerIdx == winner.WorkerIdx);
				if (found != null)
					found.Add(winner.Amount);
				else
					History.MergedWinners.Add(winner);
			}
			//_onRoomEvent(new RoomEvent(RoomEventTypes.Debug, "Pay Winners"));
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

			for (int i = 0; i < Workers.Length; i++)
			{
				if (LetFirstUserLose && !firstUserFound && !Workers[i].IsAI)
				{
					firstUserFound = true;
					History.HoleCards[i] = _cache != null ? _cache.HoleCards[i] : testHole;
				}
				else
				{
					History.HoleCards[i] = _cache != null ? _cache.HoleCards[i] : Hand.RandomHand(this.HandRandom, History.DealtCards, 2);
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
			History.Flop = _cache != null ? _cache.Flop : Hand.RandomHand(this.HandRandom, History.DealtCards, 3);
			if (testFlop != 0)
				History.Flop = testFlop;

			//History.Flop = new CardId(CardSuitType.Club, CardRankType.Queen).ToBit()| new CardId(CardSuitType.Club, CardRankType.Jack).ToBit()| new CardId(CardSuitType.Club, CardRankType.Ten).ToBit();
			//History.Flop = new CardId(1).ToBit() | new CardId(12).ToBit() | new CardId(16).ToBit();
			History.DealtCards = History.DealtCards | History.Flop;
		}

		public void DealTurn()
		{
			History.Turn = _cache != null ? _cache.Turn : Hand.RandomHand(this.HandRandom, History.DealtCards, 1);
			if (testTurn != 0)
				History.Turn = testTurn;
			//History.Turn = new CardId(CardSuitType.Club, CardRankType.Nine).ToBit();
			//History.Turn = new CardId(38).ToBit();
			History.DealtCards = History.DealtCards | History.Turn;
		}

		public void DealRiver()
		{
			History.River = _cache != null ? _cache.River : Hand.RandomHand(this.HandRandom, History.DealtCards, 1);
			if (testRiver != 0)
				History.River = testRiver;

			//History.River = new CardId(CardSuitType.Club, CardRankType.Eight).ToBit();
			//History.River = new CardId(15).ToBit();
			History.DealtCards = History.DealtCards | History.River;
		}

	}
}
