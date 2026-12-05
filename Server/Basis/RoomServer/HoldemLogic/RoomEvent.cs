using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public enum RoomEventTypes
	{
		Debug,
		PlayerEnter,
		PostAction,
		PlayerExit,
		PredealEnd,
		RoundStarted,
		Winners,
		/// <summary>부적합 액션을 서버가 보정함(R13). Room이 서버 로그로 남긴다.</summary>
		ActionCorrected,
		/// <summary>정산 후 칩 합계가 시작 합계와 다름(R2). Room이 오류 로그로 남긴다.</summary>
		ChipMismatch,
	}

	public class RoomEvent
	{
		public RoomEventTypes Type;
		public int SeatNo { get; set; }
		public Action PostAction { get; set; }
		public string DebugMsg { get; set; }

		public RoomEvent(RoomEventTypes type, string debugMsg = null)
		{
			this.Type = type;
			this.DebugMsg = debugMsg;
			Debug.WriteLine("Event[" + type + "]" + debugMsg);
		}

		public RoomEvent(int seatNo, Action postAction, string debugMsg = null)
		{
			this.Type = RoomEventTypes.PostAction;
			this.SeatNo = seatNo;
			this.PostAction = postAction;
			this.DebugMsg = debugMsg;
			Debug.WriteLine("Event[" + this.Type + "] seatNo:" + seatNo + " " + debugMsg);
		}
	}

	public delegate void OnRoomEvent(RoomEvent e);

	


}
