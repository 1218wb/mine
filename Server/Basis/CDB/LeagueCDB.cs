namespace Basis.CDB
{
	using System;

	public class LeagueDef : IDef
	{
		public int Id;
		public int GroupCnt;
		public int[] Results; // [티어진급할 수 / 유지할 수 / 강등 수]
		public long[] MinMaxRewards;
		public float[] RewardsRatio;
		public int RewardsSavingPercent;
		public long TimeRewardsTotal;

		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			loader.ReadString(); // 이름 키 (클라이언트 표시용, 서버는 사용하지 않음)
			GroupCnt = loader.ReadInt();
			Results = loader.ReadArray<int>();
			MinMaxRewards = loader.ReadArray<long>();
			RewardsRatio = loader.ReadArray<float>();
			RewardsSavingPercent = loader.ReadInt();
			TimeRewardsTotal = loader.ReadLong();

			if (MinMaxRewards.Length != 2)
				throw new Exception("LeagueDef.minMaxRewards has a wrong length.");
			if (RewardsRatio.Length != GroupCnt)
				throw new Exception("LeagueDef.rewardsRatio has a wrong length.");

			float total = 0;
			for (int i = 1; i < RewardsRatio.Length; i++)
				total += RewardsRatio[i];
			RewardsRatio[0] = 100f - total;
			if(RewardsRatio[0] < 0.01f)
				throw new Exception("LeagueDef.rewardsRatio has a invalid ratio.");
		}
	}

	public class LeagueCDB : Base1SequentialCDB<LeagueCDB, LeagueDef>
	{
		public LeagueCDB() :
			base(DbId.League, true)
		{
		}
	}



}
