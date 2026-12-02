using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{
	public class Player
	{
		string name;
		long chips;
		int playerIdx;
		IAI brain;

		public int SeatIdx { get; private set; }

		public int PlayerIdx
		{
			get { return playerIdx; }
			set { playerIdx = value; }
		}

		public long Chips
		{
			get { return chips; }
			set { chips = value; }
		}

		public string Name
		{
			get { return name; }
			set { name = value; }
		}

		public IAI Brain
		{
			get { return brain; }
			set { brain = value; }
		}

		public Player()
		{
		}

		public Player(int playerIdx, string playerName, int seat, long chips)
		{
			this.name = playerName;
			this.playerIdx = playerIdx;
			this.SeatIdx = seat;
			this.chips = chips;
		}

		public Player(int playerIdx, string playerName, int seat, long chips, IAI brain)
		{
			this.name = playerName;
			this.playerIdx = playerIdx;
			this.SeatIdx = seat;
			this.chips = chips;
			this.brain = brain;
		}

	}
}
