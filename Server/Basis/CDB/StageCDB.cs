namespace Basis.CDB
{
	using System;

	public class StageDef : IDef
	{
		public int Id;
		public long SmallBlind;
		public long MinBuyIn;
		public long MaxBuyIn;
		public float ExpRatioWin;
		public float ExpRatioLose;
		public float ExpRatioFold;
		public long ChipsInPractice;
		public int MinLv;
		public int PlayCountPoint;

		public void OnLoad(ref DefLoader loader)
		{
			// 현재 Stage.cdb 필드 순서: id, StageName, smallBlind, rechargeChip, expRatio, recommandMoney, minLv
			Id = loader.ReadInt();
			loader.ReadString(); // StageName (클라이언트 표시용, 서버는 사용하지 않음)
			SmallBlind = loader.ReadLong();
			long[] rechargeChip = loader.ReadArray<long>();
			MinBuyIn = rechargeChip[0];
			MaxBuyIn = rechargeChip[1];
			float[] expRatio = loader.ReadArray<float>();
			ExpRatioWin = expRatio[0];
			ExpRatioLose = expRatio[1];
			ExpRatioFold = expRatio[2];
			// 임시 가정: recommandMoney를 연습 모드 시작 칩으로 사용 (값이 최대 바이인과 같음). 기획 확인 필요.
			ChipsInPractice = loader.ReadLong();
			MinLv = loader.ReadInt();
			// PlayCountPoint는 현재 데이터에 없어 기본값 0을 유지한다.
		}
	}

	public class StageCDB : Base1SequentialCDB<StageCDB, StageDef>
	{
		public StageCDB() :
			base(DbId.Stage, true)
		{
		}
	}



}
