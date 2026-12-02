using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public enum AIModes { Smart, AlwaysCall, AlwaysFold, AlwaysRaise, AlwaysAllIn };

	public class SmartAI : IAI
	{
		public AIModes AIMode { get; set; }

		public enum CardValuationType
		{
			Unplayable = 0,
			NotRecommended = 1000,
			Risky = 2000,
			Recommended = 3000
		}

		private const int MaxCardTypeValue = 12;

		private static readonly int[,] StartingHandRecommendations =
			{
				{ 3, 3, 3, 3, 3, 2, 2, 2, 2, 1, 1, 1, 1 }, // AA AKs AQs AJs ATs A9s A8s A7s A6s A5s A4s A3s A2s
                { 3, 3, 3, 3, 3, 2, 1, 1, 1, 1, 1, 1, 1 }, // AKo KK KQs KJs KTs K9s K8s K7s K6s K5s K4s K3s K2s
                { 3, 3, 3, 3, 3, 2, 2, 0, 0, 0, 0, 0, 0 }, // AQo KQo QQ QJs QTs Q9s Q8s Q7s Q6s Q5s Q4s Q3s Q2s
                { 3, 3, 2, 3, 3, 3, 2, 1, 0, 0, 0, 0, 0 }, // AJo KJo QJo JJ JTs J9s J8s J7s J6s J5s J4s J3s J2s
                { 3, 2, 2, 2, 3, 3, 2, 1, 0, 0, 0, 0, 0 }, // ATo KTo QTo JTo TT T9s T8s T7s T6s T5s T4s T3s T2s
                { 1, 1, 1, 1, 1, 3, 2, 1, 1, 0, 0, 0, 0 }, // A9o K9o Q9o J9o T9o 99 98s 97s 96s 95s 94s 93s 92s
                { 1, 0, 0, 1, 1, 1, 3, 1, 1, 0, 0, 0, 0 }, // A8o K8o Q8o J8o T8o 98o 88 87s 86s 85s 84s 83s 82s
                { 1, 0, 0, 0, 0, 1, 1, 3, 1, 1, 0, 0, 0 }, // A7o K7o Q7o J7o T7o 97o 87o 77 76s 75s 74s 73s 72s
                { 0, 0, 0, 0, 0, 0, 0, 0, 2, 1, 0, 0, 0 }, // A6o K6o Q6o J6o T6o 96o 86o 76o 66 65s 64s 63s 62s
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 1, 0, 0 }, // A5o K5o Q5o J5o T5o 95o 85o 75o 65o 55 54s 53s 52s
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0 }, // A4o K4o Q4o J4o T4o 94o 84o 74o 64o 54o 44 43s 42s
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0 }, // A3o K3o Q3o J3o T3o 93o 83o 73o 63o 53o 43o 33 32s
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1 } // A2o K2o Q2o J2o T2o 92o 82o 72o 62o 52o 42o 32o 22
            };
		// 3: 26 2; 16 1:36, 0:91
		// 15.4% 9.4% 21% 54%

		// http://www.rakebackpros.net/texas-holdem-starting-hands/
		public static CardValuationType PreFlop(CardId firstCard, CardId secondCard)
		{
			var value = firstCard.Suit == secondCard.Suit
						  ? (firstCard.Rank > secondCard.Rank
								 ? StartingHandRecommendations[MaxCardTypeValue - (int)firstCard.Rank, MaxCardTypeValue - (int)secondCard.Rank]
								 : StartingHandRecommendations[MaxCardTypeValue - (int)secondCard.Rank, MaxCardTypeValue - (int)firstCard.Rank])
						  : (firstCard.Rank > secondCard.Rank
								 ? StartingHandRecommendations[MaxCardTypeValue - (int)secondCard.Rank, MaxCardTypeValue - (int)firstCard.Rank]
								 : StartingHandRecommendations[MaxCardTypeValue - (int)firstCard.Rank, MaxCardTypeValue - (int)secondCard.Rank]);

			switch (value)
			{
				case 0:
					return CardValuationType.Unplayable;
				case 1:
					return CardValuationType.NotRecommended;
				case 2:
					return CardValuationType.Risky;
				case 3:
					return CardValuationType.Recommended;
				default:
					return CardValuationType.Unplayable;
			}
		}

		public SmartAI()
		{
			this.AIMode = AIModes.AlwaysCall;
		}

		public SmartAI(AIModes mode)
		{
			this.AIMode = mode;
		}

		public void GetAction(HandEngine engine, Worker player, out HandActionTypes action, out long amount)
		{
			if (this.AIMode == AIModes.AlwaysCall)
				GetAction_AlwaysCall(engine, player, out action, out amount);
			else if (this.AIMode == AIModes.AlwaysFold)
				GetAction_AlwaysFold(engine, player, out action, out amount);
			else if (this.AIMode == AIModes.AlwaysRaise)
				GetAction_AlwaysRaise(engine, player, out action, out amount);
			else if (this.AIMode == AIModes.AlwaysAllIn)
				GetAction_AlwaysAllIn(engine, player, out action, out amount);
			else
				GetAction_Smart(engine, player, out action, out amount);
		}
		public void GetAction_AlwaysCall(HandEngine engine, Worker worker, out HandActionTypes action, out long amount)
		{
			var history = engine.History;
			var betMgr = engine.BetMgr;
			int playerNo = engine.Hero;

			long currentMaxBet = betMgr.committedThisRound.Max();
			long fillToMax = currentMaxBet - betMgr.committedThisRound[worker.WorkerIdx];
			long MoneyToCall = fillToMax >= worker.Money ? worker.Money : fillToMax;

			action = MoneyToCall > 0 ? HandActionTypes.Call : HandActionTypes.Check;
			amount = MoneyToCall;
		}
		public void GetAction_AlwaysFold(HandEngine engine, Worker player, out HandActionTypes action, out long amount)
		{
			action = HandActionTypes.Fold;
			amount = 0;
		}
		public void GetAction_AlwaysRaise(HandEngine engine, Worker player, out HandActionTypes action, out long amount)
		{
			if (player.Money > engine.BetMgr.MinRaise)
			{
				//action = engine.BetMgr.BetLevel > 0 ? HandActionTypes.Raise : HandActionTypes.Bet;
				if (engine.BetMgr.BetLevel < 2)
				{
					action = HandActionTypes.Call;
					amount = 0;
				}
				action = engine.BetMgr.BetLevel > 0 ? HandActionTypes.Raise : HandActionTypes.Bet;
				amount = engine.BetMgr.MinRaise;
			}
			else
			{
				GetAction_AlwaysAllIn(engine, player, out action, out amount);
			}
		}
		public void GetAction_AlwaysAllIn(HandEngine engine, Worker player, out HandActionTypes action, out long amount)
		{
			if (player.Money == 0)
			{
				GetAction_AlwaysCall(engine, player, out action, out amount);
				return;
			}
			action = engine.BetMgr.BetLevel > 0 ? HandActionTypes.Raise : HandActionTypes.Bet;
			amount = player.Money;
		}
		public void GetAction_Smart(HandEngine engine, Worker worker, out HandActionTypes action, out long amount)
		{
			action = HandActionTypes.Fold;
			amount = 0;

			var history = engine.History;
			var betMgr = engine.BetMgr;
			int playerNo = engine.Hero;

			int gameRoundIndex = (int)history.CurrentRound - 1;
			long currentMaxBet = betMgr.committedThisRound.Max();
			long fillToMax = currentMaxBet - betMgr.committedThisRound[worker.WorkerIdx];
			long MoneyToCall = fillToMax >= worker.Money ? worker.Money : fillToMax;

			bool canCheck = fillToMax == 0;
			bool canRaise = betMgr.MinRaise > 0 && worker.Money > MoneyToCall && worker.AiRaiseCnt < Const.AiMaxRaiseCnt[gameRoundIndex];
			bool canCall = MoneyToCall > 0 && worker.Money >= MoneyToCall;
			
			int iQ = 60;

			CardValuationType oddsType = CalculateOdds(history, betMgr);

			if (oddsType == CardValuationType.Unplayable)
			{
				if (think(engine, iQ))
				{
					if (canCheck)
						action = HandActionTypes.Check;
					else
						action = HandActionTypes.Fold;
					amount = 0;
					return;
				}
				else
				{
					oddsType = CardValuationType.NotRecommended;
				}
			}

			if(oddsType == CardValuationType.NotRecommended)
			{
				if (think(engine, iQ))
				{
					// call or check
				}
				else
				{
					oddsType = CardValuationType.Risky;
				}
			}

			//Action retAction = betMgr.GetValidatedAction(new Action(playerNo, player.Name, action));
			//var isRaiseOptionAvailable = retAction.ActionType == ActionTypes.Raise;
			var isRaiseOptionAvailable = canRaise;

			bool wantRaise = false;

			if (oddsType == CardValuationType.Risky && isRaiseOptionAvailable)
			{
				wantRaise = true;
				if (think(engine, iQ))
				{
					var factor = engine.HandRandom.GetInt(1, 4);
					Action retAction = this.RaiseOrAllIn(betMgr.MinRaise,
						currentMaxBet, worker.Money, MoneyToCall, factor);
					action = retAction.ActionType;
					amount = retAction.Amount;
					return;
				}
				else
				{
					oddsType = CardValuationType.Recommended;
				}
			}

			if (oddsType == CardValuationType.Recommended && isRaiseOptionAvailable)
			{
				wantRaise = true;
				if (think(engine, iQ))
				{
					var factor = engine.HandRandom.GetInt(3, 6);
					Action retAction = this.RaiseOrAllIn(betMgr.MinRaise,
						currentMaxBet, worker.Money, MoneyToCall, factor);
					action = retAction.ActionType;
					amount = retAction.Amount;
					return;
				}
				else
				{

				}
			}

			if (wantRaise)
				worker.AiRaiseCnt = Const.AiMaxRaiseCnt[gameRoundIndex];

			if (canCall)
			{
				action = HandActionTypes.Call;
				amount = MoneyToCall;
			}
			else
			{
				action = HandActionTypes.Check;
				amount = 0;
			}

		}

		bool think(HandEngine engine, int iQ)
		{
			return engine.HandRandom.GetInt(0, 100) < iQ;
		}

		private Action RaiseOrAllIn(long minRaise, double currentMaxBet, long moneyLeft, long moneyToCall, int factor)
		{
			if ((minRaise * factor) + currentMaxBet > moneyLeft)
			{
				// All-in
				return new Action(-1, null, HandActionTypes.Raise, moneyLeft - moneyToCall);
			}
			else
			{
				return new Action(-1, null, HandActionTypes.Raise, minRaise * factor);
			}
		}

		CardValuationType CalculateOdds(HandHistory history, BetManager betMgr)
		{
			if (history.CurrentRound == Round.Preflop)
			{
				int[] cards = Util.CardBitsToArray(history.HoleCards[history.Hero]);

				var oddsType = PreFlop(cards[0], cards[1]);
				return oddsType;
			}
			else
			{
				ulong holeCards = history.HoleCards[history.Hero];
				ulong boardCards = history.Board;
				float winRate = Util.CalcWinRate(holeCards, boardCards, betMgr.In);
#if DEBUG
				Console.WriteLine($"Odds[{history.Hero}] {winRate:0.00}");
#endif
				if (winRate > 0.85f)
					return CardValuationType.Recommended;
				if (winRate > 0.75f)
					return CardValuationType.Risky;
				if (winRate > 0.55f)
					return CardValuationType.NotRecommended;
				return CardValuationType.Unplayable;
			}
		}
	}
}
