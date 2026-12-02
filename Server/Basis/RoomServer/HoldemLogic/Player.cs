using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public class Worker
	{
		string nickname;
		long money;
		int workerIdx;
		//IAI brain;
		public int AiRaiseCnt { get; set; }

		public int SeatIdx { get; private set; }

		public int WorkerIdx
		{
			get { return workerIdx; }
			set { workerIdx = value; }
		}

		public long Money
		{
			get { return money; }
			set { money = value; }
		}

		public string Name
		{
			get { return nickname; }
			set { nickname = value; }
		}

		public int PlayerUid { get; private set; }
		public int PlayerToken { get; private set; }
		public bool IsAI { get; private set; }

		public bool HasExitOrStand;
		//public IAI Brain
		//{
		//	get { return brain; }
		//	set { brain = value; }
		//}

		public Worker()
		{
		}

		public Worker(int workerIdx, int playerUid, int playerToken, string nickname, int seatIdx, long money, bool isAI)
		{
			this.nickname = nickname;
			this.workerIdx = workerIdx;
			this.SeatIdx = seatIdx;
			this.PlayerUid = playerUid;
			this.PlayerToken = playerToken;
			this.money = money;
			this.IsAI = isAI;
			this.HasExitOrStand = false;
		}

		//public Actor(int playerIdx, string playerName, int seat, double chips, IAI brain)
		//{
		//	this.name = playerName;
		//	this.playerIdx = playerIdx;
		//	this.SeatIdx = seat;
		//	this.chips = chips;
		//	this.brain = brain;
		//}

		public void DropOut()
		{
			SeatIdx = -1;
		}
	}
}
