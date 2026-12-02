using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{
	public class Pot
	{
		private Player[] players;
		private bool[] eligible;
		private long size;
		private string name;
		private int eligibleCount;

		public long Size
		{
			get { return size; }
			set { size = value; }
		}

		public string Name
		{
			get { return name; }
			set { name = value; }
		}

		public bool[] Eligible { get { return this.eligible; } }

		public Pot(string potName, Player[] players)
		{
			this.players = players;

			eligible = new bool[players.Length];

			size = 0;
			eligibleCount = 0;
			name = potName;
		}

		public void AddPlayer(int playerIdx, long amount)
		{
			eligible[playerIdx] = true;
			eligibleCount++;
			size += amount;
		}

		public void RemovePlayer(int playerIdx)
		{
			eligible[playerIdx] = false;
			eligibleCount--;
		}

		public void Add(long amount)
		{
			size += amount;
		}

		public void GetWinners(uint[] handStrengths, List<Winner> winners)
		{
			//if there's only 1 player who can win this pot, just give him the money
			if (eligibleCount == 1)
			{
				for (int i = 0; i < eligible.Length; i++)
					if (eligible[i])
					{
						winners.Add(new Winner(players[i].PlayerIdx, players[i].Name, name, size));
						players[i].Chips += size;//pay the player
						return;
					}

				throw new Exception("eligibleCount == 1 but no eligible players found!");
			}

			List<Player> toPay = new List<Player>();
			uint highest = uint.MinValue;

			//Go through each player who showed down his hand
			for (int player = 0; player < players.Length; player++)
			{
				//we only want players who are eligible to win this pot
				if (eligible[player])
				{
					uint strength = handStrengths[player];

					//if this player has the strongest hand so far, start
					//a new list of people to pay with him being the first.
					if (strength > highest)
					{
						highest = strength;
						toPay.Clear();
						toPay.Add(players[player]);
					}
					//if this player ties the strongest hand so far, add him
					//to the current list of people to pay.
					else if (strength == highest)
					{
						toPay.Add(players[player]);
					}
				}
			}

			//if only 1 player won this hand, give him the whole thing
			if (toPay.Count == 1)
			{
				winners.Add(new Winner(toPay[0].PlayerIdx, toPay[0].Name, name, size));
				toPay[0].Chips += size;
				return;
			}

			//if we have multiple winners, then this pot needs to be split
			long splitAmt = (long)Math.Round((double)size / (long)toPay.Count, 2, MidpointRounding.AwayFromZero);

			//pay each player their portion of the pot.
			foreach (Player player in toPay)
			{
				winners.Add(new Winner(player.PlayerIdx, player.Name, name, splitAmt));
				player.Chips += splitAmt;
			}
		}
	}
}
