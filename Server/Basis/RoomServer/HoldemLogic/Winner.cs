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
		/// <summary>
		/// true면 승리 금액이 아니라 아무도 콜하지 않은 베팅(언콜드 벳)을 돌려받은 것이다.
		/// History.Winners에는 남지만 History.MergedWinners(승자 연출·JudgeInfo)에는 넣지 않는다.
		/// </summary>
		public readonly bool IsRefund;
		public Winner(int workerIdx, string player, string pot, long amount, uint score, bool isRefund = false)
		{
			WorkerIdx = workerIdx;
			Nickname = player;
			Pot = pot;
			Amount = amount;
			Score = score;
			IsRefund = isRefund;
		}
		public void Add(long amount)
		{
			Amount += amount;
		}
	}
}
