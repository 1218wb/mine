using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basis.Data.Models
{
	/// <summary>
	/// 주의 json최대길이가 255를 넘지 않게 해야한다. (Stage가 많아지면 BLOB로 바꿔야 할 것 같음)
	/// </summary>
	public class PlayerHandCntStats
	{
		// 경기 종료시
		public int Wins; // 20 ("Wins" : 912345678)
		// 경기 종료시
		public int Loses; // 20
		// 폴드시
		public int Folds; // 20
		// 폴드시
		public int[] RoundFolds; // Round별 폴드 횟수, 44 (11자리 x 4)
		// 경기 시작시
		public int[] StagePlays; // 스테이지별 플레이 수, 100
	}

	/// <summary>
	/// 주의 json최대길이가 255를 넘지 않게 해야한다. (Stage가 많아지면 BLOB로 바꿔야 할 것 같음)
	/// </summary>
	public class PlayerHandMaxStats
	{
		// 경기 종료시
		public long MaxWinChips; // len(28)
		// 경기 종료시
		public uint BestHScore; // len(30)
		public ulong BestHCards; // len(35) ("BestHandC" : 12345678901234567890)
		// 룸 입장후 첫 칩 소비시
		public int MaxStage; // 10
		// 리그 배정시
		public int MaxLeague; // 10
		public long MaxPrize; // 10
		// 리그 정산시
		public int[] MaxRanks; // 40 ("LeagueRanks" : [50,50,50,50,50,50,50,50
	}
}
