using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bot
{
	static class RoomUtil
	{
		public static int FindSeatIdx(this RoomStatus roomStatus, int playerUid)
		{
			for (int i = 0; i < roomStatus.Seats.Count; i++)
			{
				var seat = roomStatus.Seats[i];
				if (seat.PlayerUid == playerUid)
					return i;
			}
			return -1;
		}

		public static Seat FindSeat(this RoomStatus roomStatus, int playerUid)
		{
			for (int i = 0; i < roomStatus.Seats.Count; i++)
			{
				var seat = roomStatus.Seats[i];
				if (seat.PlayerUid == playerUid)
					return seat;
			}
			return null;
		}

		public static long GetRoomMoney(this RoomStatus roomStatus, int playerUid)
		{
			for (int i = 0; i < roomStatus.Seats.Count; i++)
			{
				var seat = roomStatus.Seats[i];
				if (seat.PlayerUid == playerUid)
					return seat.Money;
			}
			return 0;
		}
	}

	enum SvRoomStates
	{
		None = 0,
		StartBuffer = 1,
		PredealShow = 2,
		WaitHandAction = 3,
		WinnerShow = 4,
		WaitBuyIn = 5,
	}
}
