using Engine.Framework.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;

public class HandPreset2
{
	public int[] HoleCards;
	public int[] CommCards;

	//public decimal[] Moneys;
	public long[] Moneys;
}

namespace RoomServer.HoldemLogic
{
	[Serializable]
	public class HandPreset
	{
		public int[] HoleCards;
		public int[] CommCards;

		public long[] Moneys;

		public HandPreset()
		{
		}

		public HandPreset(int numPlayers, Random random)
		{
			Moneys = new long[numPlayers];
			Moneys.Fill(100);
			//Moneys = new long[numPlayers];
			//Moneys.Fill(100);

			ulong dead = 0UL;
			HoleCards = new int[numPlayers * 2];
			for (int i = 0; i < numPlayers; i++)
			{
				ulong holeCardBits = HoldemHand.Hand.RandomHand(random, dead, 2);
				HoleCards[i * 2 + 0] = Util.ExtractCardIds(holeCardBits, 0);
				HoleCards[i * 2 + 1] = Util.ExtractCardIds(holeCardBits, 1);
				dead = dead | holeCardBits;
			}

			CommCards = new int[5];
			ulong commCardBits = HoldemHand.Hand.RandomHand(random, dead, 5);
			for (int i = 0; i < 5; i++)
			{
				CommCards[i] = Util.ExtractCardIds(commCardBits, i);
				dead = dead | commCardBits;
			}
		}

		public HandPreset Clone()
		{
			using (MemoryStream ms = Engine.Framework.Api.RmsMgr.GetStream())
			{
				var formatter = new BinaryFormatter();
				formatter.Serialize(ms, this);
				ms.Position = 0;
				return (HandPreset)formatter.Deserialize(ms);
			}
		}
	}
}
