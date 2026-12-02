using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public class Util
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

		public static float CalcWinRate(ulong holeCards, ulong boardCards, int numOpponents)
		{
			double playerwins = 0.0;
			double opponentwins = 0.0;
			double[] player = new double[9];
			double[] opponent = new double[9];

			HoldemHand.Hand.HandPlayerOpponentOdds(holeCards, boardCards, ref player, ref opponent);

			for (int i = 0; i < 9; i++)
			{
				playerwins += player[i];
				opponentwins += opponent[i];
			}
			double rate = playerwins==0 ? 0 : (playerwins / (playerwins + opponentwins * numOpponents));
			return (float)rate;
		}

	}

}
