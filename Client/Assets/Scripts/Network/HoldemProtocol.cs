using HoldemLogic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public enum NetMsgType
{
	EnterRoom,
	ExitRoom,
	HandAction,
	SyncHandAction,
	SyncPredeal,
	SyncPlayerExit,
}

//public abstract class NetMessage
//{
//	public CallbackType Callback;
//	public float SentTime;
//	public bool ClientSide;
//	public NetMsgType Type;

//	public NetMessage(NetMsgType type, bool clientSide)
//	{
//		this.ClientSide = clientSide;
//		this.Type = type;
//	}

//	public void Send(CallbackType callback)
//	{
//		this.Callback = callback;
//		ClientDummyNetwork.Send(this);
//	}

//	public abstract void OnRecv();
//}

//public class NetEnterRoom : NetMessage
//{
//	public RoomStatus status;

//	public NetEnterRoom()
//		: base(NetMsgType.EnterRoom, true)
//	{
//	}

//	public override void OnRecv()
//	{
//		AIGameRoom.Instance.AddUserPlayer();
//		this.status = AIGameRoom.Instance.BuildStatus();
//	}
//}

//public class NetExitRoom : NetMessage
//{
//	public NetExitRoom()
//		: base(NetMsgType.ExitRoom, true)
//	{ }

//	public override void OnRecv()
//	{
//		AIGameRoom.Instance.RemoveUserPlayer();
//	}
//}

//public class NetHandAction : NetMessage
//{
//	public ActionTypes type;
//	public double money;

//	public NetHandAction(ActionTypes type, double money)
//		: base(NetMsgType.HandAction, false)
//	{
//		this.type = type;
//		this.money = money;
//	}

//	public override void OnRecv()
//	{
//		AIGameRoom.Instance.OnRecvSeatAction(this.type, this.money);
//	}
//}

//public class NetSyncHandAction : NetMessage
//{
//	public int SeatNo;
//	public ActionTypes ActionType;
//	public double ActionChips;
//	public RoomStatus Status;
//	public bool RoundChanged;
//	public NetSyncHandAction(int seatNo, ActionTypes actionType, double chips, bool roundChanged, RoomStatus status)
//		: base(NetMsgType.SyncHandAction, false)
//	{
//		SeatNo = seatNo;
//		ActionType = actionType;
//		ActionChips = chips;
//		RoundChanged = roundChanged;
//		Status = status;
//	}

//	public override void OnRecv()
//	{
//		if (RoomMainUi.Instance != null)
//			RoomMainUi.Instance.OnRecvSyncHandAction(this);
//	}
//}

//public class NetSyncPlayerExit : NetMessage
//{
//	public RoomStatus Status;

//	public NetSyncPlayerExit(RoomStatus status)
//		: base(NetMsgType.SyncPlayerExit, false)
//	{
//		Status = status;
//	}

//	public override void OnRecv()
//	{
//		if (RoomMainUi.Instance != null)
//			RoomMainUi.Instance.OnRecvSyncPlayerExit(this);
//	}
//}

//public class NetSyncPredeal : NetMessage
//{
//	public RoomStatus Status;

//	public NetSyncPredeal(RoomStatus status)
//		: base(NetMsgType.SyncPredeal, false)
//	{
//		Status = status;
//	}

//	public override void OnRecv()
//	{
//		if (RoomMainUi.Instance != null)
//			RoomMainUi.Instance.OnRecvSyncPredeal(this);
//	}
//}

//namespace Protocol.Type
//{
//	public class RoomStatus
//	{
//		public int MySeat;
//		public int MyCard0;
//		public int MyCard1;
//		public RoomStates State;
//		public Round Round;
//		public int Dealer;
//		public List<int> CommCards = new List<int>();
//		public List<Seat> Seats = new List<Seat>();
//		public int BetLevel;
//		public double MinRaise;
//		public int HeroSeat;
//		public DateTime stateStartTime;
//		public double TotalPot;
//		public double PrevTotalPot;
//		public List<double> Pots;
//		public List<JudgeInfo> Judges;
//	}
//	public class Seat
//	{
//		public string PlayerName;
//		public double Chips;
//		public double CallAmount;
//		public double CommittedThisRound;
//		public long PlayerUID;
//		public bool HasFold;
//		public ActionTypes LastAction;
//	}

//	public class JudgeInfo
//	{
//		public int SeatNo;
//		public bool IsWinner;
//		public double WinChips;

//		public int HoleCard0;
//		public int HoleCard1;
//		public HandRankType HandType;
//	}

//}
