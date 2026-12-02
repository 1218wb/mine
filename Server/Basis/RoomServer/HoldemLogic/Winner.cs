using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public class Winner
	{
		public long Amount;
		public readonly string Nickname;
		public readonly int WorkerIdx;
		public readonly string Pot;
		public readonly uint Score;
		public Winner(int workerIdx, string player, string pot, long amount, uint score)
		{
			WorkerIdx = workerIdx;
			Nickname = player;
			Pot = pot;
			Amount = amount;
			Score = score;
		}
		public void Add(long amount)
		{
			Amount += amount;
		}
	}
}
