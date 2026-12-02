using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public class PotManager : IEnumerable<Pot>
	{
		private class PlayerPotInfo
		{
			public long committed;
			public bool stillIn;
			public bool allIn;
		}

		private PlayerPotInfo[] players;
		private Worker[] seats;
		private List<Pot> pots;
		private bool updateNeeded;
		private long tempPot;
		private long total;

		public int PotCount
		{
			get { if (updateNeeded) UpdatePots(); return pots.Count; }
		}

		public long Total
		{
			get { return total; }
			set { total = value; }
		}

		public List<Pot> Pots
		{
			get { if (updateNeeded) UpdatePots(); return pots; }
		}

		private static readonly string[] PotNames =
		   {
				"Main pot ",
				"Side pot-1 ",
				"Side pot-2 ",
				"Side pot-3 ",
				"Side pot-4 ",
				"Side pot-5 ",
				"Side pot-6 ",
				"Side pot-7 ",
				"Side pot-8 ",
				"Side pot-9 ",
			};

		long BaseChips;

		public PotManager(Worker[] players, long baseChips)
		{
			total = 0;
			tempPot = 0;
			updateNeeded = false;
			seats = players;
			BaseChips = baseChips;

			this.players = new PlayerPotInfo[players.Length];
			pots = new List<Pot>();
			Pot main = new Pot(PotNames[0], players);
			for (int i = 0; i < players.Length; i++)
			{
				main.AddPlayer(i, 0);
				PlayerPotInfo ppi = new PlayerPotInfo();
				ppi.stillIn = true;
				ppi.allIn = false;
				ppi.committed = 0;
				this.players[i] = ppi;
			}
			pots.Add(main);

		}

		private void AddAllIn(int playerIdx, long amt)
		{
			players[playerIdx].allIn = true;
			players[playerIdx].committed += amt;
			total += amt;
			updateNeeded = true;
		}

		private void AddBet(int playerIdx, long amt)
		{
			players[playerIdx].committed += amt;
			tempPot += amt;
			total += amt;
		}

		private void AddFold(int playerIdx)
		{
			players[playerIdx].stillIn = false;
			foreach (Pot p in pots)
			{
				p.RemovePlayer(playerIdx);
			}
		}


		public void AddAction(int playerIdx, Action action)
		{
			if (action.AllIn)
			{
				AddAllIn(playerIdx, action.Amount);
			}
			else if (action.ActionType == HandActionTypes.Fold)
			{
				AddFold(playerIdx);
			}
			else if (action.Amount > 0)
			{
				AddBet(playerIdx, action.Amount);
			}
			UpdatePots();
		}

		public bool CanStillBet(int playerIdx)
		{
			return players[playerIdx].stillIn && !players[playerIdx].allIn;
		}

		public void UpdatePots()
		{
			// 올인이 없는 경우 베팅은 마지막 팟에만 추가.
			if (!updateNeeded)
			{
				pots[pots.Count - 1].Add(tempPot);
				tempPot = 0;
				return;
			}

			// 마지막 콜부터 UpdatePots()까지 올인이 있는 경우 전체 다시 계산
			long[] tempCom = new long[players.Length];
			bool[] tempStill = new bool[players.Length];
			bool[] tempAllIn = new bool[players.Length];
			for (int pIdx = 0; pIdx < players.Length; pIdx++)
			{
				tempCom[pIdx] = players[pIdx].committed;
				tempStill[pIdx] = players[pIdx].stillIn;
				tempAllIn[pIdx] = players[pIdx].allIn;
			}

			List<Pot> result = new List<Pot>();

			int smallest = 1;
			int potCount = 0;
			while (smallest >= 0)
			{
				//find the smallest amount a player has committed who's all-in in.
				smallest = -1;
				for (int i = 0; i < players.Length; i++)
				{
					if (tempStill[i] && tempAllIn[i] && (smallest < 0 || tempCom[i] < tempCom[smallest]))
					{
						smallest = i;
					}
				}
				//make this value the next pot
				if (smallest < 0)
					break;

				Pot nextPot = new Pot(PotNames[potCount++], seats);
				long toSubtract = tempCom[smallest];
				for (int i = 0; i < players.Length; i++)
				{
					if (tempCom[i] > 0)
					{
						//We want to make sure we don't take more from a
						//folded player's committed money than he actually
						//put in.
						long amt = Math.Min(toSubtract, tempCom[i]);
						if (tempStill[i])
						{
							nextPot.AddPlayer(i, amt);
						}
						else
						{
							nextPot.Add(amt);
						}
						tempCom[i] -= amt;
						tempStill[i] = tempCom[i] > 0;
					}
				}

				//add the pot to the end of the list
				result.Add(nextPot);
			}

			Pot remainingPot = new Pot(PotNames[potCount], seats);
			for (int i = 0; i < players.Length; i++)
			{
				if (tempCom[i] > 0)
				{
					if (tempStill[i])
						remainingPot.AddPlayer(i, tempCom[i]);
					else
						remainingPot.Add(tempCom[i]);
				}
			}
			if (remainingPot.Size > 0)
				result.Add(remainingPot);


			tempPot = 0;

			updateNeeded = false;

			pots = result;

		}

		public List<Winner> GetWinners(uint[] handStrengths)
		{
			List<Winner> winners = new List<Winner>();
			foreach (Pot p in pots)
			{
				p.GetWinners(handStrengths, winners, BaseChips);
			}
			return winners;
		}

		public List<Pot> GetPots()
		{
			return pots;
		}

		public IEnumerator<Pot> GetEnumerator()
		{
			return pots.GetEnumerator();
		}

		System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
		{
			return pots.GetEnumerator();
		}

	}
}
