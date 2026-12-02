using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer
{
	public static class Const
	{
		public const int MaxPlayerCnt = 5;

		public const int CardTotalCnt = 13 * 4;

		public const long DevTestSBMoney = 100 * 1;
		public const long DevTestBBMoney = DevTestSBMoney * 2;
		public const long DevTestAutoBuyIn = 1000 * 1;

		public readonly static int[] AiMaxRaiseCnt = new int[] { 2, 2, 2, 3 }; // GameRoundType
		// 룸입장후 게임시작전 여유시간 제공
		public readonly static float StartBufferDT = 1.5f; 
		public readonly static float ActionTimeoutForCl = 10;
		public readonly static float ActionTimeoutForSv = ActionTimeoutForCl + 4;
		public readonly static float FlopCardShowDT = 2.2f;
		public readonly static float OneCardShowDT = 1f;
		public readonly static float RoundLastActionShowDT = 0.2f;
		public readonly static float WinnerShowPerPlayerDT = 3.01f; // 0.01은 디버깅용
		public readonly static float WinnerShowBufferDT = 0f;

		public readonly static float PredealShowPerPlayerDT = 0.201f; // 0.01은 디버깅용
		public readonly static float PredealShowBufferDT = 1.0f;
	}
}
