using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public static class GameConst
{
	public const int CardTotalCnt = 13 * 4;

	public const int DevTestPlayerNum = 5;
	public const int DevTestSBMoney = 10;
	public const int DevTestBBMoney = DevTestSBMoney * 2;
	public const int DevTestAutoBuyIn = 500;

	public const float ActionTimeoutForCl = 10;
	public const float ActionTimeoutForSv = ActionTimeoutForCl + 2;
	public const float FlopCardShowDurTime = 2.2f;
	public const float OneCardShowDurTime = 1f;
	public const float RoundLastActionShowDurTime = 0.2f;
	public const float WinnerShowDurTime = 3f; // 승자 1명당 연출 시간 상한(기존 고정값)

	// 서버 WinnerShow 상태 시간 계산값의 클라 사본.
	// 원본: Server/Basis/RoomServer/Const.cs (WinnerShowPerPlayerDT, WinnerShowBufferDT), Room_UpdateState.cs onEnterState_WinnerShow()
	//   서버 상태 시간 = 승자수 * WinnerShowPerPlayerDT + WinnerShowBufferDT (+ 라운드 스킵 시 공개카드수 * 0.1 + 1)
	// 주의(임시): 상수가 서버·클라에 따로 있으므로 서버 값을 바꾸면 여기도 같이 바꿔야 한다. 장기적으로 Shared로 옮길 것.
	public const float SvWinnerShowPerPlayerDT = 3.01f;
	public const float SvWinnerShowBufferDT = 0f;

	// 승자 연출 전에 팟 칩을 거두는 연출을 기다리는 시간
	public const float WinnerShowPotGatherDurTime = 0.5f;
	// 다음 상태 sync 도착 시각의 흔들림(지터)을 감안해 서버 상태 시간보다 이만큼 일찍 끝낸다.
	public const float WinnerShowEndMargin = 0.2f;

	/// <summary>
	/// 승자 1명당 클라 연출 시간. 팟 거두기 대기 + 승자수 * 반환값 + 여유 시간이 서버 WinnerShow 상태 시간 안에 들어오도록 계산한다.
	/// (라운드 스킵 시 보드 공개 시간은 서버·클라가 같은 식(공개카드수 * 0.1 + 1)이라 여기서는 제외)
	/// 예) 승자 1명: (3.01 - 0.5 - 0.2) / 1 = 2.31초, 2명: (6.02 - 0.7) / 2 = 2.66초, 5명: 2.87초. 상한은 WinnerShowDurTime(3초).
	/// </summary>
	public static float CalcWinnerShowPerWinnerTime(int winnerCnt)
	{
		if (winnerCnt <= 0)
			return WinnerShowDurTime;
		float svStateTime = winnerCnt * SvWinnerShowPerPlayerDT + SvWinnerShowBufferDT;
		float perWinner = (svStateTime - WinnerShowPotGatherDurTime - WinnerShowEndMargin) / winnerCnt;
		return Math.Max(0.5f, Math.Min(WinnerShowDurTime, perWinner));
	}

	public const float PredealShowUnitTime = 0.2f;
	public const float PredealShowBufferTime = 1.0f;

	public const float ActionPortraitTurningTimeout = 0.5f;

	public const int CustomPortraitMaxId = 1000;
}
