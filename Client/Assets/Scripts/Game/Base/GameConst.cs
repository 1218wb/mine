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
	public const float WinnerShowDurTime = 3f;

	public const float PredealShowUnitTime = 0.2f;
	public const float PredealShowBufferTime = 1.0f;

	public const float ActionPortraitTurningTimeout = 0.5f;

	public const int CustomPortraitMaxId = 1000;
}
