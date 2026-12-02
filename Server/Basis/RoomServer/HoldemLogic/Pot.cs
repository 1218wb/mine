using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public class Pot
	{
		private Worker[] players;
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

		public Pot(string potName, Worker[] players)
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

		public void GetWinners(uint[] handStrengths, List<Winner> winners, long baseChips)
		{
			//if there's only 1 player who can win this pot, just give him the money
			if (eligibleCount == 1)
			{
				for (int i = 0; i < eligible.Length; i++)
					if (eligible[i])
					{
						winners.Add(new Winner(players[i].WorkerIdx, players[i].Name, name, size, handStrengths[i]));
						players[i].Money += size;//pay the player
						return;
					}

				throw new Exception("eligibleCount == 1 but no eligible players found!");
			}

			List<Worker> toPay = new List<Worker>();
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

			if (toPay.Count == 0)
			{
				Debug.WriteLine("No winner!!");
				return;
			}

			//if only 1 player won this hand, give him the whole thing
			if (toPay.Count == 1)
			{
				winners.Add(new Winner(toPay[0].WorkerIdx, toPay[0].Name, name, size, handStrengths[toPay[0].WorkerIdx]));
				toPay[0].Money += size;
				return;
			}

			//if we have multiple winners, then this pot needs to be split
			//long splitAmt = Math.Round(size / (double)toPay.Count, 2, MidpointRounding.AwayFromZero);
			//long splitAmt = (long)Math.Round(size / (double)toPay.Count, 0, MidpointRounding.AwayFromZero);
			long splitAmt = size / toPay.Count;

			// 소수점 발생시 올림해준다.
			if (size % toPay.Count > 0)
				splitAmt += 1;

			// Base값(BB를 10승수로 절삭한 값)으로 안 나눠지는 경우 올림해 준다.
			if (splitAmt % baseChips > 0)
				splitAmt = splitAmt - (splitAmt % baseChips) + baseChips;

			//pay each player their portion of the pot.
			foreach (Worker player in toPay)
			{
				winners.Add(new Winner(player.WorkerIdx, player.Name, name, splitAmt, handStrengths[player.WorkerIdx]));
				player.Money += splitAmt;
			}
		}
	}
}
