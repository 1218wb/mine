namespace Basis.CDB
{
	using System;

	public class StageDef : IDef
	{
		public int Id;
		public string Name;
		public long SmallBlind;
		public long MinBuyIn;
		public long MaxBuyIn;
		public float ExpRatioWin;
		public float ExpRatioLose;
		public float ExpRatioFold;
		public long ChipsInPractice;
		public int MinLv;
		//public int PlayCountPoint;

		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			string nameKey = loader.ReadString();
			Name = I18N.Translate(nameKey);
			SmallBlind = loader.ReadLong();
			long[] rechargeChip = loader.ReadArray<long>();
			MinBuyIn = rechargeChip[0];
			MaxBuyIn = rechargeChip[1];
			float[] expRatio = loader.ReadArray<float>();
			ExpRatioWin = expRatio[0];
			ExpRatioLose = expRatio[1];
			ExpRatioFold = expRatio[2];
			ChipsInPractice = loader.ReadLong();
			MinLv = loader.ReadInt();
			//PlayCountPoint = loader.ReadInt();
		}
	}

	public class StageCDB : DictionaryCDB<StageCDB, StageDef>
	{
		public StageCDB() :
			base(DbId.Stage, true)
		{
		}
	}



}
