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

		public uint HandScore;
		public ulong HandCardBits;
	}
}
