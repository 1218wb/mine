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
		// 연속 자동 액션 횟수(R10): 클라 자동 체크·폴드(i_IsAuto) + 서버 액션 타임아웃.
		// 직접 액션하면 0으로 리셋. MiscCDB.AutoFoldMaxCount 이상이면 핸드 종료 시 퇴장(kickoutifAutoFoldIsMax).
		// (기존: 클라 자동 폴드만 세고 리셋 없이 누적, 서버 타임아웃은 즉시 강퇴)
		public int AutoFoldCount;
		public RoomUser()
		{
			SeatIdx = -1;
		}

	}
}
