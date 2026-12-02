namespace Basis.CDB
{
	using System;
	using UnityEngine;

	public class ShopDef : IDef
	{
		public int Id;
		public int SortNo;
		public string ProductId; // 구글 인앱상품ID
		public long Rewards;
		public int[] BonusRewardsPercent; // 리그별
		public int Price;
		public ShopRecommendType Recommend;
		public string IconName;
		
		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			SortNo = loader.ReadInt();
			ProductId = loader.ReadString();
			// 구매 테스트용
			if(Application.identifier.Contains("iuworld"))
				ProductId = "coin_2000";
			Rewards = loader.ReadLong();
			BonusRewardsPercent = loader.ReadArray<int>();
			Price = loader.ReadInt();
			Recommend = (ShopRecommendType)loader.ReadInt();
			IconName = loader.ReadString();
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
