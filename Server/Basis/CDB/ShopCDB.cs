namespace Basis.CDB
{
	using System;

	public class ShopDef : IDef
	{
		public int Id;
		public int SortNo;
		public string ProductId;
		public long RewardMoney;
		public int[] BonusRewardsPercent; // 리그별
		public int Price;
		public int Recommend;

		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			SortNo = loader.ReadInt();
			ProductId = loader.ReadString();
			ProductId = "coin_2000";
			RewardMoney = loader.ReadLong();
			BonusRewardsPercent = loader.ReadArray<int>();
			Price = loader.ReadInt();
			Recommend = loader.ReadInt();
			loader.ReadString(); // 아이콘 이름 (클라이언트 표시용, 서버는 사용하지 않음)
		}
	}

	public class ShopCDB : DictionaryCDB<ShopCDB, ShopDef>
	{
		public ShopCDB() :
			base(DbId.Shop, true)
		{
		}
	}
}
