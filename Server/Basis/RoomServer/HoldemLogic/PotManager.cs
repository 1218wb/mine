using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	/// <summary>
	/// 팟 관리.
	/// 팟은 언제나 "플레이어별 핸드 총 기여액 + 폴드 여부"만으로 처음부터 다시 만든다(BuildPots).
	/// (기존: 올인 때만 다시 계산하고 그 밖의 베팅은 마지막 팟에 더하기만 해서, 올인 이후에 콜한 사람이
	///  자격을 얻지 못하고 언콜드 벳도 올인한 사람이 가져갔다.)
	/// </summary>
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
		private long total;

		public int PotCount
		{
			get { return pots.Count; }
		}

		public long Total
		{
			get { return total; }
			set { total = value; }
		}

		public List<Pot> Pots
		{
			get { return pots; }
		}

		/// <summary>버튼의 Worker 인덱스. 스플릿 남는 칩(odd chip) 순서 계산에 쓴다. -1이면 Worker 인덱스 순.</summary>
		public int ButtonWorkerIdx { get; set; }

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

		static string potName(int idx)
		{
			return idx < PotNames.Length ? PotNames[idx] : ("Side pot-" + idx + " ");
		}

		/// <param name="baseChips">기존 호환용. 스플릿 올림에 쓰던 값이며 더 이상 분배에 쓰지 않는다.</param>
		public PotManager(Worker[] players, long baseChips)
		{
			total = 0;
			seats = players;
			ButtonWorkerIdx = -1;

			this.players = new PlayerPotInfo[players.Length];
			for (int i = 0; i < players.Length; i++)
			{
				PlayerPotInfo ppi = new PlayerPotInfo();
				ppi.stillIn = true;
				ppi.allIn = false;
				ppi.committed = 0;
				this.players[i] = ppi;
			}
			pots = new List<Pot>();
			UpdatePots();
		}

		public void AddAction(int playerIdx, Action action)
		{
			if (action.ActionType == HandActionTypes.Fold)
			{
				players[playerIdx].stillIn = false;
			}
			else
			{
				if (action.AllIn)
					players[playerIdx].allIn = true;
				if (action.Amount > 0)
				{
					players[playerIdx].committed += action.Amount;
					total += action.Amount;
				}
			}
			UpdatePots();
		}

		public bool CanStillBet(int playerIdx)
		{
			return players[playerIdx].stillIn && !players[playerIdx].allIn;
		}

		public long GetCommitted(int playerIdx)
		{
			return players[playerIdx].committed;
		}

		/// <summary>
		/// 언콜드 벳 계산과 반환(팟에서 빼기만 한다. 칩 지급은 호출자가 한다).
		/// 총 기여액이 단독 최고인 플레이어의 (최고액 - 두 번째 기여액)은 아무도 맞추지 않은 금액이므로 돌려준다.
		/// 두 번째 기여액에는 폴드한 사람의 기여액도 포함한다(폴드한 사람이 맞춘 만큼은 콜된 것).
		/// </summary>
		/// <returns>반환 대상 Worker 인덱스(-1이면 없음)</returns>
		public int TakeUncalledBet(out long amount)
		{
			amount = 0;
			int top = -1;
			long topAmt = 0, second = 0;
			for (int i = 0; i < players.Length; i++)
			{
				long c = players[i].committed;
				if (c > topAmt)
				{
					second = topAmt;
					topAmt = c;
					top = i;
				}
				else if (c > second)
				{
					second = c;
				}
			}
			if (top < 0 || topAmt <= second)
				return -1;
			if (!players[top].stillIn) // 폴드한 사람이 단독 최고일 수는 없다(방어 코드)
				return -1;

			amount = topAmt - second;
			players[top].committed -= amount;
			total -= amount;
			UpdatePots();
			return top;
		}

		/// <summary>
		/// 기여액 기준 팟 재구성.
		///   levels = 폴드하지 않은 사람의 기여액(>0) 고유값 오름차순
		///   각 level L: size = Σ_i (min(c_i, L) - min(c_i, prev)) (폴드한 사람 기여분 포함)
		///               eligible = 폴드하지 않았고 c_i >= L
		///   최상위 level보다 더 낸 폴드한 사람의 금액은 마지막 팟에 더한다.
		/// </summary>
		public void UpdatePots()
		{
			List<long> levels = new List<long>();
			for (int i = 0; i < players.Length; i++)
			{
				long c = players[i].committed;
				if (players[i].stillIn && c > 0 && !levels.Contains(c))
					levels.Add(c);
			}
			levels.Sort();

			List<Pot> result = new List<Pot>();
			long prev = 0;
			foreach (long level in levels)
			{
				Pot pot = new Pot(potName(result.Count), seats);
				for (int i = 0; i < players.Length; i++)
				{
					long c = players[i].committed;
					long part = Math.Min(c, level) - Math.Min(c, prev);
					if (players[i].stillIn && c >= level)
						pot.AddPlayer(i, part);
					else
						pot.Add(part);
				}
				result.Add(pot);
				prev = level;
			}

			long overflow = 0;
			for (int i = 0; i < players.Length; i++)
				overflow += Math.Max(0, players[i].committed - prev);

			if (result.Count == 0)
			{
				// 기여액이 있는 생존자가 없음(핸드 시작 직후 등). 생존자 전원 자격의 메인팟 하나.
				Pot main = new Pot(potName(0), seats);
				for (int i = 0; i < players.Length; i++)
					if (players[i].stillIn)
						main.AddPlayer(i, 0);
				main.Add(overflow);
				result.Add(main);
			}
			else if (overflow > 0)
			{
				result[result.Count - 1].Add(overflow);
			}

			pots = result;
		}

		int[] buildOddChipOrder()
		{
			int n = players.Length;
			int[] order = new int[n];
			int start = ButtonWorkerIdx >= 0 ? (ButtonWorkerIdx + 1) % n : 0;
			for (int k = 0; k < n; k++)
				order[k] = (start + k) % n;
			return order;
		}

		public List<Winner> GetWinners(uint[] handStrengths)
		{
			List<Winner> winners = new List<Winner>();
			int[] order = buildOddChipOrder();
			foreach (Pot p in pots)
			{
				p.GetWinners(handStrengths, winners, order);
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
