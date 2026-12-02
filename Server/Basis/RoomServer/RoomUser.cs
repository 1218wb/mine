using RoomServer.HoldemLogic;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer
{
	/// <summary>
	/// RoomServer는 입장한 유저를 RoomUser 타입으로 관리한다. 
	/// </summary>
	public class RoomUser
	{
		public int PlayerUid;
		public int PlayerToken;
		public string Nickname;
		public long PortraitEx;
		public long PlayerMoney; //계정 머니
		public long BuyIn;
		public long Money; // BuyIn에 의한 Chips
		public long MoneyBackup; // 평소에는 0값. 연습모드 시작시 'Money'값이 백업된다.
		public int SeatIdx; // -1이 아니면 해당인덱스로 경기 플레이중(폴드여부 상관없이).
		public int MatchNo;
		public SmartAI ai;
		public bool IsWorker { get { return Worker != null; } }

		public bool IsAI {  get { return PlayerUid < 0;  } }
		public Worker Worker;
		public bool HasSpentSinceMatchStart; // 경기중 칩소비를 한번이상 했나
		public bool HasSemiExit;
		public DateTime kickTime;
		public bool AutoReBuy;
		public bool AutoTopOff;
		public int AutoFoldCount; // 유저 방치로 클라에서 자동 폴드를 한 횟수
		public RoomUser()
		{
			SeatIdx = -1;
		}

	}
}
