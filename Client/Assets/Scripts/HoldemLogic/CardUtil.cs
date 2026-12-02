using HoldemLogic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public static class CardUtil
{
	//public static List<CardId> CreateRandomCards(int num)
	//{
	//	List<CardId> cards = new List<CardId>();

	//	for (int i = 0; i < num; i++)
	//	{
	//		byte id = (byte)GameRandom.GetInt(0, GameConst.CardTotalCnt - i);
	//		while (cards.Exists(c => c.Value == id))
	//			id++;
	//		cards.Add(new CardId(id));
	//	}
	//	return cards;
	//}

	//public static int ExtractCardIds(ulong cardBits, int nth)
	//{
	//	int numFound = 0;
	//	for (int i = 0; i < GameConst.CardTotalCnt; i++)
	//	{
	//		if ((cardBits & (1UL << i)) != 0)
	//		{
	//			if (numFound == nth)
	//				return i;
	//			numFound++;
	//		}
	//	}
	//	return -1;
	//}
}
