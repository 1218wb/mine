using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer
{
	public class RoomResultSaveContext
	{
		public int PlayerUid;
		public int StageId;
		public long TotalSpent;
		public long WinChips;
		/// <summary>언콜드 벳 반환 금액(R1). OnRoomRefund 콜백에서만 쓴다. 승리 금액이 아니다.</summary>
		public long RefundChips;

		public uint HandScore;
		public ulong HandCardBits;
	}
}
