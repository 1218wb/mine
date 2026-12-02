using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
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

		public void GetAction(HandEngine engine, Player player, out HandActionTypes action, out long amount)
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
		public void GetAction_AlwaysCall(HandEngine engine, Player player, out HandActionTypes action, out long amount)
		{
			var history = engine.History;
			var betMgr = engine.BetMgr;
			int playerNo = engine.Hero;

			long currentMaxBet = betMgr.committedThisRound.Values.Max();
			long fillToMax = currentMaxBet - betMgr.committedThisRound[player.Name];
			long MoneyToCall = fillToMax >= player.Chips ? player.Chips : fillToMax;

			action = engine.BetMgr.BetLevel > 0 ? HandActionTypes.Call : HandActionTypes.Check;
			amount = MoneyToCall;
		}
		public void GetAction_AlwaysFold(HandEngine engine, Player player, out HandActionTypes action, out long amount)
		{
			action = HandActionTypes.Fold;
			amount = 0;
		}
		public void GetAction_AlwaysRaise(HandEngine engine, Player player, out HandActionTypes action, out long amount)
		{
			if (player.Chips > engine.BetMgr.MinRaise)
			{
				action = engine.BetMgr.BetLevel > 0 ? HandActionTypes.Raise : HandActionTypes.Bet;
				amount = engine.BetMgr.MinRaise;
			}
			else
			{
				GetAction_AlwaysAllIn(engine, player, out action, out amount);
			}
		}
		public void GetAction_AlwaysAllIn(HandEngine engine, Player player, out HandActionTypes action, out long amount)
		{
			if (player.Chips == 0)
			{
				GetAction_AlwaysCall(engine, player, out action, out amount);
				return;
			}
			action = engine.BetMgr.BetLevel > 0 ? HandActionTypes.Raise : HandActionTypes.Bet;
			amount = player.Chips;
		}
		public void GetAction_Smart(HandEngine engine, Player player, out HandActionTypes action, out long amount)
		{
			var history = engine.History;
			var betMgr = engine.BetMgr;
			int playerNo = engine.Hero;

			long currentMaxBet = betMgr.committedThisRound.Values.Max();
			long fillToMax = currentMaxBet - betMgr.committedThisRound[player.Name];
			long MoneyToCall = fillToMax >= player.Chips ? player.Chips : fillToMax;

			bool canCheck = fillToMax == 0;
			bool canRaise = betMgr.MinRaise > 0 && player.Chips > MoneyToCall;

			if (history.CurrentRound == Round.Preflop)
			{
				int[] cards = HandUtil.CardBitsToArray(history.HoleCards[history.Hero]);
				var playHand = PreFlop(cards[0], cards[1]);
				if (playHand == CardValuationType.Unplayable)
				{
					if (canCheck)
						action = HandActionTypes.Check;
					else
						action = HandActionTypes.Fold;
					amount = 0;
					return;
				}

				//Action retAction = betMgr.GetValidatedAction(new Action(playerNo, player.Name, action));
				//var isRaiseOptionAvailable = retAction.ActionType == ActionTypes.Raise;
				var isRaiseOptionAvailable = canRaise;

				if (playHand == CardValuationType.Risky && isRaiseOptionAvailable)
				{
					var factor = GameRandom.GetInt(1, 4);
					HandAction retAction = this.RaiseOrAllIn(betMgr.MinRaise,
						currentMaxBet, player.Chips, MoneyToCall, factor);
					action = retAction.ActionType;
					amount = retAction.Amount;
					return;
				}

				if (playHand == CardValuationType.Recommended && isRaiseOptionAvailable)
				{
					var factor = GameRandom.GetInt(3, 6);
					HandAction retAction = this.RaiseOrAllIn(betMgr.MinRaise,
						currentMaxBet, player.Chips, MoneyToCall, factor);
					action = retAction.ActionType;
					amount = retAction.Amount;
					return;
				}

				action = HandActionTypes.Check;
				amount = 0;
			}

			action = HandActionTypes.Check;
			amount = 0;
		}

		private HandAction RaiseOrAllIn(long minRaise, long currentMaxBet, long moneyLeft, long moneyToCall, int factor)
		{
			if ((minRaise * factor) + currentMaxBet > moneyLeft)
			{
				// All-in
				return new HandAction(-1, null, HandActionTypes.Raise, moneyLeft - moneyToCall);
			}
			else
			{
				return new HandAction(-1, null, HandActionTypes.Raise, minRaise * factor);
			}
		}
	}
}
