namespace Basis.CDB
{
	using System;
	using System.Linq;

	public class LeagueDef : IDef
	{
		public int Id;
		public string Name;
		public int GroupCnt;
		public int[] Results; // [티어진급할 수 / 유지할 수 / 강등 수]
		public long[] MinMaxRewards;
		public float[] RewardsRatio;
		public int RewardsSavingPercent;
		public long TimeRewardsTotal;

		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			string nameKey = loader.ReadString();
			GroupCnt = loader.ReadInt();
			Results = loader.ReadArray<int>();
			MinMaxRewards = loader.ReadArray<long>();
			RewardsRatio = loader.ReadArray<float>();
			RewardsSavingPercent = loader.ReadInt();
			TimeRewardsTotal = loader.ReadLong();

			Name = I18N.Translate(nameKey);

			if (MinMaxRewards.Length != 2)
				throw new Exception("LeagueDef.minMaxRewards has a wrong length.");
			if (RewardsRatio.Length != GroupCnt)
				throw new Exception("LeagueDef.rewardsRatio has a wrong length.");
			if (RewardsRatio[0] == 0)
			{
				RewardsRatio[0] = 100f - RewardsRatio.Sum();
			}
		}
	}

	public class LeagueCDB : DictionaryCDB<LeagueCDB, LeagueDef>
	{
		public LeagueCDB() :
			base(DbId.League, true)
		{
		}
	}



}
