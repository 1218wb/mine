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

		/// <summary>
		/// 자격자 수. 자격 배열에서 직접 센다.
		/// (기존: eligibleCount를 따로 관리했는데 RemovePlayer가 원래 자격이 없던 사람도 빼서 값이 틀어졌다.)
		/// </summary>
		public int EligibleCount
		{
			get
			{
				int cnt = 0;
				for (int i = 0; i < eligible.Length; i++)
					if (eligible[i])
						cnt++;
				return cnt;
			}
		}

		public Pot(string potName, Worker[] players)
		{
			this.players = players;

			eligible = new bool[players.Length];

			size = 0;
			name = potName;
		}

		public void AddPlayer(int playerIdx, long amount)
		{
			eligible[playerIdx] = true;
			size += amount;
		}

		public void RemovePlayer(int playerIdx)
		{
			eligible[playerIdx] = false;
		}

		public void Add(long amount)
		{
			size += amount;
		}

		/// <summary>
		/// 이 팟의 승자를 정하고 지급한다.
		/// 스플릿: 몫은 내림, 남는 칩은 oddChipOrder(버튼 왼쪽부터의 Worker 인덱스 순서) 기준으로 앞의 승자부터 1칩씩.
		/// (기존: 몫을 올림하고 baseChips 단위로 다시 올려 칩이 생겼다. 예: 1,050 → 600+600)
		/// </summary>
		public void GetWinners(uint[] handStrengths, List<Winner> winners, int[] oddChipOrder)
		{
			if (size <= 0)
				return;

			List<int> toPay = new List<int>();
			uint highest = uint.MinValue;

			//Go through each player who showed down his hand
			for (int player = 0; player < players.Length; player++)
			{
				//we only want players who are eligible to win this pot
				if (!eligible[player])
					continue;

				uint strength = handStrengths[player];
				if (toPay.Count == 0 || strength > highest)
				{
					highest = strength;
					toPay.Clear();
					toPay.Add(player);
				}
				else if (strength == highest)
				{
					toPay.Add(player);
				}
			}

			if (toPay.Count == 0)
			{
				// 자격자가 없는 팟은 PotManager가 만들지 않는다. 여기 오면 로직 오류.
				Debug.WriteLine("No winner!! pot=" + name + " size=" + size);
				return;
			}

			//if only 1 player won this hand, give him the whole thing
			if (toPay.Count == 1)
			{
				int w = toPay[0];
				winners.Add(new Winner(players[w].WorkerIdx, players[w].Name, name, size, handStrengths[w]));
				players[w].Money += size;
				return;
			}

			// 남는 칩 순서: 버튼 왼쪽 첫 승자부터
			if (oddChipOrder != null)
			{
				toPay.Sort((a, b) => Array.IndexOf(oddChipOrder, a).CompareTo(Array.IndexOf(oddChipOrder, b)));
			}

			long share = size / toPay.Count;
			long remainder = size % toPay.Count;
			long paid = 0;
			for (int k = 0; k < toPay.Count; k++)
			{
				int w = toPay[k];
				long amt = share + (k < remainder ? 1 : 0);
				winners.Add(new Winner(players[w].WorkerIdx, players[w].Name, name, amt, handStrengths[w]));
				players[w].Money += amt;
				paid += amt;
			}
			Debug.Assert(paid == size, "Split payout mismatch");
		}
	}
}
