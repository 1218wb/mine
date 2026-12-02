using HoldemHand;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{
	public class HandUtil
	{
		public static readonly int SPADE_OFFSET = 13 * (int)CardSuitType.Spade;
		public static readonly int CLUB_OFFSET = 13 * (int)CardSuitType.Club;
		public static readonly int DIAMOND_OFFSET = 13 * (int)CardSuitType.Diamond;
		public static readonly int HEART_OFFSET = 13 * (int)CardSuitType.Heart;
		public static readonly int[] CARDSUIT_OFFSETS = new int[4] { CLUB_OFFSET, DIAMOND_OFFSET, HEART_OFFSET, SPADE_OFFSET };

		public static int ExtractCardIds(ulong cardBits, int nth)
		{
			int numFound = 0;
			for (int suit = 0; suit < 4; suit++)
			{
				for (int rank = 0; rank < 13; rank++)
				{
					if ((cardBits & (1UL << (CARDSUIT_OFFSETS[suit] + rank))) != 0)
					{
						if (numFound == nth)
							return suit * 13 + rank;
						numFound++;
					}
				}
			}
			return -1;
		}

		public static ulong CardIdToBit(int cardId)
		{
			int suit = cardId / 13;
			int rank = cardId % 13;
			return 1UL << (CARDSUIT_OFFSETS[suit] + rank);
		}

		public static ulong CardArrayToBits(params int[] cardIds)
		{
			ulong bits = 0;
			for (int i = 0; i < cardIds.Length; i++)
			{
				int suit = cardIds[i] / 13;
				int rank = cardIds[i] % 13;
				bits |= 1UL << (CARDSUIT_OFFSETS[suit] + rank);
			}
			return bits;
		}

		public static CardId[] CardBitsToCardIdArray(ulong cardBits)
		{
			int numFound = 0;
			for (int suit = 0; suit < 4; suit++)
				for (int rank = 0; rank < 13; rank++)
					if ((cardBits & (1UL << (CARDSUIT_OFFSETS[suit] + rank))) != 0)
						numFound++;

			CardId[] cardArray = new CardId[numFound];
			int seq = 0;
			for (int suit = 0; suit < 4; suit++)
				for (int rank = 0; rank < 13; rank++)
					if ((cardBits & (1UL << (CARDSUIT_OFFSETS[suit] + rank))) != 0)
						cardArray[seq++] = new CardId(suit * 13 + rank);

			return cardArray;
		}

		public static int[] CardBitsToArray(ulong cardBits)
		{
			int numFound = 0;
			for (int suit = 0; suit < 4; suit++)
				for (int rank = 0; rank < 13; rank++)
					if ((cardBits & (1UL << (CARDSUIT_OFFSETS[suit]+rank))) != 0)
						numFound++;
				
			int[] cardArray = new int[numFound];
			int seq = 0;
			for (int suit = 0; suit < 4; suit++)
				for (int rank = 0; rank < 13; rank++)
					if ((cardBits & (1UL << (CARDSUIT_OFFSETS[suit] + rank))) != 0)
						cardArray[seq++] = suit*13 + rank;

			return cardArray;
		}

		public static int[] ExtractCardRankValuesFromScore(uint handScore, int numCards)
		{
			int[] ret = new int[numCards];
			for(int i=0; i< numCards; i++)
				ret[i] = (int)((uint)(handScore >> 4*(4-i)) & 0xF);
			return ret;
		}
		public static HoldemHand.Hand.HandTypes ExtractRawHandTypeFromScore(uint handScore)
		{
			return (HoldemHand.Hand.HandTypes)(handScore >> 24);
		}

		public static HandRankType CalcHandRankType(int holeCard0, int holeCard1, int[] boardCards, int round)
		{
			CardId[] bestCards;
			uint evalResult;
			return CalcHandRankType(holeCard0, holeCard1, boardCards, round, false, out bestCards, out evalResult);
		}

		public static HandRankType CalcHandRankType(int holeCard0, int holeCard1, int[] boardCards, int round, out CardId[] bestCards, out uint evalResult)
		{
			return CalcHandRankType(holeCard0, holeCard1, boardCards, round, true, out bestCards, out evalResult);
		}

		public static HandRankType GetHandElementsFromScore(ulong candiCardsBits, uint handScore, int numCards, out CardId[] bestCards)
		{
			var cardIds = CardBitsToCardIdArray(candiCardsBits);
			return GetHandElementsFromScore(cardIds, handScore, numCards, out bestCards);
		}

		public static HandRankType GetHandElementsFromScore(CardId[] candiCards, uint handScore, int numCards, out CardId[] bestCards)
		{
			List<CardId> candiCardsPool = new List<CardId>(candiCards);
			int[] evalCardRanks = ExtractCardRankValuesFromScore(handScore, Math.Min(5, numCards));
			HoldemHand.Hand.HandTypes rawType = ExtractRawHandTypeFromScore(handScore);

			List<CardId> bestCardList = new List<CardId>();
			switch (rawType)
			{
				case HoldemHand.Hand.HandTypes.HighCard:
					for (int i = 0; i < evalCardRanks.Length; i++)
						RoomUtil.FetchCard(true, evalCardRanks[i], candiCardsPool, bestCardList);
					break;
				case HoldemHand.Hand.HandTypes.Pair:
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					if (numCards > 2)
						for (int i = 1; i < 4; i++)
							RoomUtil.FetchCard(true, evalCardRanks[i], candiCardsPool, bestCardList);
					break;
				case HoldemHand.Hand.HandTypes.TwoPair:
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[1], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[1], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[2], candiCardsPool, bestCardList);
					break;
				case HoldemHand.Hand.HandTypes.Trips:
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[1], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[2], candiCardsPool, bestCardList);
					break;
				case HoldemHand.Hand.HandTypes.Straight:
					for (int i = 0; i < 5; i++)
						RoomUtil.FetchCard(true, (evalCardRanks[0] - i) == -1 ? 12 : (evalCardRanks[0] - i), candiCardsPool, bestCardList);
					break;
				case HoldemHand.Hand.HandTypes.Flush:
					CardSuitType suit = RoomUtil.DetermineSuitTypeForFlush(candiCardsPool);
					for (int i = 0; i < evalCardRanks.Length; i++)
						RoomUtil.FetchCard(true, evalCardRanks[i], candiCardsPool, bestCardList, suit);
					break;
				case HoldemHand.Hand.HandTypes.FullHouse:
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[1], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[1], candiCardsPool, bestCardList);
					break;
				case HoldemHand.Hand.HandTypes.FourOfAKind:
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[0], candiCardsPool, bestCardList);
					RoomUtil.FetchCard(true, evalCardRanks[1], candiCardsPool, bestCardList);
					break;
				case HoldemHand.Hand.HandTypes.StraightFlush:
					CardSuitType suit2 = RoomUtil.DetermineSuitTypeForFlush(candiCardsPool);
					for (int i = 0; i < 5; i++)
						RoomUtil.FetchCard(true, (evalCardRanks[0] - i) == -1 ? 12 : (evalCardRanks[0] - i), candiCardsPool, bestCardList, suit2);
					break;

			}
			bestCards = bestCardList.ToArray();
			HandRankType handRank = (HandRankType)rawType;
			if (handRank == HandRankType.StraightFlush && bestCardList[0].Rank == CardRankType.Ace)
				handRank = HandRankType.RoyalFlush;
			return handRank;
		}

		public static HandRankType CalcHandRankType(int holeCard0, int holeCard1, int[] boardCards, int round, bool showResultCards, out CardId[] bestCards, out uint evalResult)
		{
			bestCards = null;
			evalResult = 0;
			ulong cardBits = HoldemLogic.HandUtil.CardArrayToBits(holeCard0, holeCard1) | HoldemLogic.HandUtil.CardArrayToBits(boardCards);

			int numCards = 2 + (round >= (int)Round.Flop ? 3 : 0) + (round >= (int)Round.Turn ? 1 : 0) + (round >= (int)Round.River ? 1 : 0);
			HoldemHand.Hand.HandTypes type = HoldemHand.Hand.EvaluateType(cardBits, numCards);
			HandRankType rankType = (HandRankType)type; // RoyalFlush는 없음.

			if (showResultCards || rankType == HandRankType.StraightFlush)
			{
				evalResult = HoldemHand.Hand.Evaluate(cardBits, numCards);

				CardId[] candiCards = new CardId[2 + boardCards.Length];
				candiCards[0] = new CardId(holeCard0);
				candiCards[1] = new CardId(holeCard1);
				for (int i = 0; i < boardCards.Length; i++)
					candiCards[2+i] = new CardId(boardCards[i]);

				HandRankType type2 = GetHandElementsFromScore(candiCards, evalResult, numCards, out bestCards);

				rankType = type2; // RoyalFlush까지 추가됨.

				if (System.Math.Min(5, numCards) != bestCards.Length)
					ExceptionUtil.Throw("calcHandRankType() numOfCard mismatch");
			}
			

			return rankType;
		}

		public static float CalcWinRate(ulong pocket, ulong board, int opponents)
		{
			double playerwins = 0.0;
			double opponentwins = 0.0;
			double[] player = new double[9];
			double[] opponent = new double[9];
			
			Hand.HandPlayerOpponentOdds(pocket, board, ref player, ref opponent);

			for (int i = 0; i < 9; i++)
			{
				playerwins += player[i];
				opponentwins += opponent[i];
			}
			double rate = playerwins / (playerwins + opponentwins * opponents);
			return (float) rate;
		}

		public static long CalcBaseChips(long bb)
		{
			long baseChips = 100;
			const long max = 1000000000000000000;
			while (baseChips <= max)
			{
				long next = baseChips * 10;
				if (next > bb)
					return baseChips;
				baseChips = next;
			}
			return max;
		}

	}

}
