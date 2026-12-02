using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public class Seat
	{
		public int SeatNo { get; private set; }
		public Worker Player { get; private set; }
		public string PlayerName { get; private set; }
		public long UID;
		public double Chips {
			get
			{
				if (Player == null)
					return 0;
				return Player.Money;
			}
		}

		public Seat(int seatNo, Worker player, long uid)
		{
			this.SeatNo = seatNo;
			this.Player = player;
			this.PlayerName = player == null ? string.Empty : player.Name;
			this.UID = uid;
		}

		//public void CreatePlayer(string name, double chips, long uid)
		//{
		//	this.Player = new Actor(SeatNo, name, SeatNo, chips);
		//	this.PlayerName = name;
		//	this.UID = uid;
		//}

		public void SetEmpty()
		{
			this.Player = null;
			this.PlayerName = string.Empty;
			this.UID = 0;
		}
	}
}
