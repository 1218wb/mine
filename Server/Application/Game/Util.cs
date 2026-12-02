using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Basis.CDB;
using Engine.Framework.Utils;

namespace Application.Game
{
	internal enum ExpGettingType { Fold, Lose, Win }

	internal static class Util
	{
		public static void CalcLevelExp(this Basis.Data.Models.Player player, int stageId, long spentMoney, ExpGettingType getType, out int rewardExp, out int newLv, out int newExp)
		{
			rewardExp = 0;
			newLv = player.Lv;
			newExp = player.Exp;
			
			StageDef stageDef = StageCDB.Instance.FindDef(stageId);
			LevelDef levelDef = LevelCDB.Instance.FindDef(player.Lv);
			if (stageDef != null && levelDef != null)
			{
				float expRatio = getType == ExpGettingType.Fold ? stageDef.ExpRatioFold : getType == ExpGettingType.Lose ? stageDef.ExpRatioLose : stageDef.ExpRatioWin;
				rewardExp = MathUtil.Clamp((int)System.Math.Ceiling(spentMoney * expRatio), 0, levelDef.ExpLimit);
				LevelCDB.Instance.CalcNewLvAndExp(player.Lv, player.Exp, rewardExp, out newLv, out newExp);
			}
		}
	}
}
