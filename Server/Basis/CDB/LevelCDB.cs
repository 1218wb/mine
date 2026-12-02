namespace Basis.CDB
{
	using System;

	public class LevelDef : IDef
	{
		public int Id;
		public int Exp;
		public long Rewards;
		public int ExpLimit;

		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			Exp = loader.ReadInt();
			Rewards = loader.ReadLong();
			ExpLimit = loader.ReadInt();
		}
	}

	public class LevelCDB : DictionaryCDB<LevelCDB, LevelDef>
	{
		public LevelCDB() :
			base(DbId.Level, true)
		{
		}
		
		// rewardExp가 적용된 후의 새 Lv, Exp값을 계산한다.
		public void CalcNewLvAndExp(int currLv, int currExp, int rewardExp, out int newLv, out int newExp)
		{
			newLv = newExp = 0;
			int rewardLeft = rewardExp;
			int lv = currLv;
			int exp = currExp;

			while (rewardLeft > 0)
			{
				LevelDef lvDef = GetDef(lv);

				// exp는 항상 최고경험치(def.exp)보다 같거나 작아야 한다.
				if(exp > lvDef.Exp)
					throw new Exception("There is an error with 'lv and exp'.");

				if (exp == 0 && lvDef.Exp == 0) // 마지막 레벨인 경우는 더 이상 경험치가 추가될 수 없다.
					break;

				int remainToMax = lvDef.Exp - exp;

				// 현재 레벨의 최고 exp까지의 남은 값보다 보상값이 작으면 루프 종료.
				if (rewardLeft < remainToMax)
				{
					exp += rewardLeft;
					rewardLeft = 0;
					break;
				}

				// 다음 레벨로 옮겨간다.
				rewardLeft -= remainToMax;
				lv++;
				exp = 0;
			}

			newLv = lv;
			newExp = exp;
			//FrDebug.Log("이전레벨:(" + currLv + "," + currExp + ")  다음레벨:(" + newLv + "," + newExp + ")");
		}
	}
}
