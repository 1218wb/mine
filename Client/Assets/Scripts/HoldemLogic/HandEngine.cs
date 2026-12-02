using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HoldemHand;

namespace HoldemLogic
{
	public class HandEngine
	{
		CircularList<int> _playerIndices;
		int _buttonIdx;
		int _utgIdx;
		int _bbIdx;
		CachedHand _cache;
		OnRoomEvent _onRoomEvent;

		public BetManager BetMgr { get; private set; }
		public PotManager PotMgr { get; private set; }
		public Player[] Seats { get; private set; }
		public HandHistory History { get; private set; }
		public int Hero { get { return History.Hero;  } }

		public HandEngine()
		{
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
			Seats = handHistory.Players;
			handHistory.HoleCards = new ulong[Seats.Length];
			handHistory.DealtCards = 0UL;
			handHistory.Flop = 0UL;
			handHistory.Turn = 0UL;
			handHistory.River = 0UL;

			//Setup the hand _history
			this.History = handHistory;

			History.CurrentRound = Round.Predeal;

			//Create a new map from player names to player chips for the BetManager
			Dictionary<string, long> namesToChips = new Dictionary<string, long>();

			//Create a new list of players for the PlayerManager
			_playerIndices = new CircularList<int>();
			_playerIndices.Loop = true;

			for (int i = 0; i < Seats.Length; i++)
			{
				namesToChips[Seats[i].Name] = Seats[i].Chips;
				if (Seats[i].PlayerIdx == History.Button)
				{
					_buttonIdx = i;
					_utgIdx = (i + 1) % Seats.Length;
				}
			}
			for (int i = (_buttonIdx + 1) % Seats.Length; _playerIndices.Count < Seats.Length;)
			{
				_playerIndices.Add(i);
				i = (i + 1) % Seats.Length;
			}


			BetMgr = new BetManager(namesToChips, History.BettingStructure, History.AllBlinds, History.Ante);
			PotMgr = new PotManager(Seats);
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

		public void AddAction(HandActionTypes actionType, long amount)
		{
			List<HandAction> curRoundActions = null;
			switch (History.CurrentRound)
			{
				case Round.Preflop: curRoundActions = History.PreflopActions; break;
				case Round.Flop: curRoundActions = History.FlopActions; break;
				case Round.Turn: curRoundActions = History.TurnActions; break;
				case Round.River: curRoundActions = History.RiverActions; break;
			}

			addAction(History.Hero, new HandAction(Seats[History.Hero].PlayerIdx, Seats[History.Hero].Name, actionType, amount), curRoundActions);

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
					History.CurrentRound = Round.Flop;
				}
				else if (History.CurrentRound == Round.Flop)
				{
					DealTurn();
					History.CurrentRound = Round.Turn;
				}
				else if (History.CurrentRound == Round.Turn)
				{
					DealRiver();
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



		private void payWinners()
		{
			uint[] strengths = new uint[Seats.Length];
			for (int i = 0; i < strengths.Length; i++)
				if (!History.Folded[i])
				{
					int numCards = 2 + (History.Flop == 0 ? 0 : 3) + (History.Turn == 0 ? 0 : 1) + (History.River == 0 ? 0 : 1);
					strengths[i] = HoldemHand.Hand.Evaluate(History.HoleCards[i] | History.Board, numCards);
				}
					

			List<Winner> winners = PotMgr.GetWinners(strengths);
			History.Winners = winners;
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
		//		ActionTypes actionType; long amount;
		//		_seats[pIdx].Brain.GetAction(_history, out actionType, out amount);

		//		AddAction(pIdx, new Action(_seats[pIdx].Name, actionType, amount), curRoundActions);

		//		roundOver = _betManager.RoundOver;

		//		if (!roundOver)
		//			pIdx = _playerIndices.Next;
		//	}

		//}

		private int GetFirstToAct(bool preflop)
		{
			int desired = ((preflop ? _bbIdx : _buttonIdx) + 1) % Seats.Length;
			while (!_playerIndices.Contains(desired)) { desired = (desired + 1) % Seats.Length; }
			while (_playerIndices.Next != desired) { }

			return desired;
		}

		private void addAction(int pIdx, HandAction action, List<HandAction> curRoundActions)
		{
			HandActionTypes actionTypeBackup = action.ActionType;
			long amountBackup = action.Amount;
			bool allInBackup = action.AllIn;
			
			action = BetMgr.GetValidatedAction(action);

			_onRoomEvent(new RoomEvent(RoomEventTypes.Debug, "Player" + (pIdx + 1) + " " + actionTypeBackup + " with $" + amountBackup));


			if (actionTypeBackup != action.ActionType || amountBackup != action.Amount || allInBackup != action.AllIn)
				_onRoomEvent(new RoomEvent(pIdx, action, "(Fixed: Player" + (pIdx+1) + " " + action.ActionType + " with $" + action.Amount + ")"));

			BetMgr.Commit(action);
			curRoundActions.Add(action);

			if (action.Amount > 0)
				Seats[pIdx].Chips -= action.Amount;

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

		public void GetBlinds()
		{
			if (History.Ante > 0)
				for (int i = _utgIdx, count = 0; count < Seats.Length; i = (i + 1) % Seats.Length, count++)
					addAction(i, new HandAction(Seats[i].PlayerIdx, Seats[i].Name, HandActionTypes.PostAnte, History.Ante), History.PredealActions);

			// If there is no small blind, the big blind is the utg player, otherwise they're utg+1
			_bbIdx = _playerIndices.Next;
			if (History.SmallBlind > 0)
			{

				// If there was an ante and the small blind was put all-in, they can't post the small blind
				if (_playerIndices.Contains(_utgIdx))
				{
					addAction(_bbIdx,
							  new HandAction(Seats[_bbIdx].PlayerIdx, Seats[_bbIdx].Name, HandActionTypes.PostSmallBlind, History.SmallBlind),
							  History.PredealActions);
				}
				_bbIdx = _playerIndices.Next;
			}
			if (History.BigBlind > 0)
				if (_playerIndices.Contains(_bbIdx))
					addAction(_bbIdx,
							  new HandAction(Seats[_bbIdx].PlayerIdx, Seats[_bbIdx].Name, HandActionTypes.PostBigBlind, History.BigBlind),
							  History.PredealActions);
		}

		public void DealHoleCards()
		{
			for (int i = 0; i < Seats.Length; i++)
			{
				History.HoleCards[i] = _cache != null ? _cache.HoleCards[i] : Hand.RandomHand(GameRandom._random, History.DealtCards, 2);
				History.DealtCards = History.DealtCards | History.HoleCards[i];
			}
		}

		public void DealFlop()
		{
			History.Flop = _cache != null ? _cache.Flop : Hand.RandomHand(GameRandom._random, History.DealtCards, 3);
			History.DealtCards = History.DealtCards | History.Flop;
		}

		public void DealTurn()
		{
			History.Turn = _cache != null ? _cache.Turn : Hand.RandomHand(GameRandom._random, History.DealtCards, 1);
			History.DealtCards = History.DealtCards | History.Turn;
		}

		public void DealRiver()
		{
			History.River = _cache != null ? _cache.River : Hand.RandomHand(GameRandom._random, History.DealtCards, 1);
			History.DealtCards = History.DealtCards | History.River;
		}

	}
}
