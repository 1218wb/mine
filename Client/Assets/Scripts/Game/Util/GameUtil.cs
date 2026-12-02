using UnityEngine;
using System.Collections;
using System;

public class GameUtil
{
    /*--
	/// <summary>
	/// [oldLv, oldExp] 에 rewardExp를 더했을 때, 새로운 [lv, exp]를 리턴한다. 새로운 lv, exp는 [lvLimit, 0]을 초과할 수 없다.
	/// </summary>
	/// <param name="oldLv"></param>
	/// <param name="oldExp"></param>
	/// <param name="rewardExp"></param>
	/// <param name="newLv"></param>
	/// <param name="newExp"></param>
	/// <param name="lvLimit"></param>
	public static void CalcCharacterLvExp(int oldLv, int oldExp, int rewardExp, out int newLv, out int newExp, int lvLimit)
	{
		int leftExp = rewardExp;
		int currLv0 = oldLv;
		int currLvExp = oldExp;

		while (leftExp > 0)
		{
			CharLevelDef currLvDef = CharLevelDB.Inst.GetDef(currLv0 + 1);

			//// exp는 마지막 레벨(lvDef.exp==0)을 제외하고는 항상 현재 레벨 최고경험치(def.exp)보다 작아야 한다.
			//ExceptionUtil.Throw(currLvExp <= currLvDef.exp || (currLvExp==0 && currLvDef.exp==0), @"Character has a error with 'lv and exp'.");

			// 마지막 레벨인 경우는 더 이상 경험치가 추가될 수 없다. 
			// 해당 내용은 마지막 레벨의 max exp 까지 채우도록 수정 됨 by cmlee.
			if (currLvExp == currLvDef.exp && currLv0 >= lvLimit) 
				break;

			int addExp = Mathf.Min(leftExp, currLvDef.exp - currLvExp);
			leftExp -= addExp;
			currLvExp += addExp;

			// 
			if (currLvExp == currLvDef.exp && currLv0 < lvLimit)
			{
				currLv0++;
				currLvExp = 0;
			}
		}
		newLv = currLv0;
		newExp = currLvExp;
	}
    --*/

}

public class OfflineItemNoGen
{
	public static long nextItemNo = 1;
	public static long nextCharNo = 1;
	public static void Init()
	{
		nextItemNo = 1;
		nextCharNo = 1;
	}

	public static long GetNextItemNo()
	{
		ExceptionUtil.Throw(FrontInfo._offlineTest, @"only Use for the offline mode.");

		long ret = nextItemNo;
		nextItemNo++;
		return ret;
	}
	public static long GetNextCharNo()
	{
		ExceptionUtil.Throw(FrontInfo._offlineTest, @"only Use for the offline mode.");

		long ret = nextCharNo;
		nextCharNo++;
		return ret;
	}
}