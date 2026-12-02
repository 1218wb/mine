using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public class CachedHand
	{
		public ulong[] HoleCards;
		public ulong Flop;
		public ulong Turn;
		public ulong River;

		public CachedHand(int numPlayers)
		{
			HoleCards = new ulong[numPlayers];
		}

		public CachedHand(int numPlayers, Random random)
		{
			ulong dead = 0UL;
			HoleCards = new ulong[numPlayers];
			for (int i = 0; i < numPlayers; i++)
			{
				HoleCards[i] = HoldemHand.Hand.RandomHand(random, dead, 2);
				dead = dead | HoleCards[i];
			}

			Flop = HoldemHand.Hand.RandomHand(random, dead, 3);
			dead = dead | Flop;

			Turn = HoldemHand.Hand.RandomHand(random, dead, 1);
			dead = dead | Turn;

			River = HoldemHand.Hand.RandomHand(random, dead, 1);
		}
	}
}
