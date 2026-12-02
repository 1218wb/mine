using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Entity
{

	/// <summary>
	/// </summary>
	public class PlayerHandCntStats
	{
		public int Wins;
		public int Loses;
		public int Folds;
		public int[] RoundFolds;
		public int[] StagePlays;
	}

	/// <summary>
	/// </summary>
	public class PlayerHandMaxStats
	{
		public long MaxWinChips;
		public uint BestHScore;
		public ulong BestHCards;
		public int MaxStage;
		public int MaxLeague;
		public int[] MaxRanks;
		public long MaxPrize;
	}

}
