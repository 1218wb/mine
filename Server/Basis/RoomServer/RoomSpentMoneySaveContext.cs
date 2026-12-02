using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer
{
	public class RoomSpentMoneySaveContext
	{
		public int PlayerUid;
		public int StageId;
		public long SpentChips;
		public bool isFirstSpent; // 경기중 첫 칩 소비
	}
}
