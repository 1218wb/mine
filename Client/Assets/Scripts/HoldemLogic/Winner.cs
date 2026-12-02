using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{
	public class Winner
	{
		public readonly double Amount;
		public readonly string Player;
		public readonly int PlayerNo;
		public readonly string Pot;

		public Winner(int playerNo, string player, string pot, double amount)
		{
			PlayerNo = playerNo;
			Player = player;
			Pot = pot;
			Amount = amount;
		}
	}
}
