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

		/// <summary>
		/// 모두 폴드해서 이긴 사람(쇼다운 아님)의 홀카드를 숨길지(R6 일부, 표준: 비공개).
		/// 임시 가정: 현재 클라이언트(RoomMainUi.onEnterWinnerShow)는 승자 HoleCard가 -1이어도 족보 계산(CalcHandRankType)을 해서
		/// 예외가 날 수 있다. 클라이언트에 "HoleCard0 == -1이면 족보 계산·표시 생략" 가드가 들어간 뒤 true로 바꾼다.
		/// </summary>
		public const bool HideFoldWinnerHoleCards = false;
	}
}
