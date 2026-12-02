using Engine.Framework;
using Google.Protobuf;
using Protocol;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer
{
	public delegate void RoomRequestCallback(RoomRequest req);

	public class RoomRequest_GetStatus : RoomRequest
	{
		public RoomConfig o_RoomConfig;
		public Protocol.Entities.RoomStatus o_RoomStatus;

		public override void OnExecute(Room room)
		{
			room.OnGetStatus(this);
		}
	}

	public class RoomRequest_Enter : RoomRequest
	{
		public int i_WantRoomUid;
		public int i_StageId;
		public int i_PlayerUid;
		public string i_Nickname;
		public long i_PortraitEx;
		public long i_PlayerMoney;
		public long i_BuyIn;
		public bool i_AutoReBuy;
		public bool i_AutoTopOff;
		public int i_AiMode; // AI생성인 경우
		public int i_prevRoomIdxForRoomChanging = -1;

		public int o_RoomUid;
		public int o_RoomUserToken;
		public RoomConfig o_RoomConfig;
		public ErrorCode o_ErrorCode;
		public Protocol.Entities.RoomStatus o_RoomStatus;
		public RoomDevOptions o_DevOptions;
		public bool o_IsPracticeMode;
		public int RetryCnt;

		public override void OnExecute(Room room)
		{
			room.OnUserEnter(this);
		}
	}

	public class RoomRequest_Exit : RoomRequest
	{
		public int i_PlayerUid;
		public int i_UserToken;
		public string i_Nickname;

		public long o_ChipLeft;

		public override void OnExecute(Room room)
		{
			room.OnUserExit(this);
		}
	}

	public class RoomRequest_SemiExit : RoomRequest
	{
		public int i_PlayerUid;
		public int i_UserToken;
		public string i_Nickname;

		public override void OnExecute(Room room)
		{
			room.OnUserSemiExit(this);
		}
	}


	public class RoomRequest_DevCmd : RoomRequest
	{
		public int i_PlayerUid;
		public string i_Cmd;

		public override void OnExecute(Room room)
		{
			room.OnDevCmd(this);
		}
	}

	public class RoomRequest_Action : RoomRequest
	{
		public int i_PlayerUid;
		public int i_UserToken;
		public string i_Nickname;
		public HoldemLogic.HandActionTypes i_HandActionType;
		public long i_Money;
		public bool i_IsAuto;

		public bool o_IsPracticeMode;
		public long o_FixedMoney;
		public long o_TotalSpent;
		public bool o_IsFirstSpent;
		public Protocol.Entities.RoomStatus o_RoomStatus;
		public ErrorCode o_ErrorCode;
		public string o_HistoryInfo;

		public override void OnExecute(Room room)
		{
			room.OnHandAction(null, this);
		}
	}

	public class RoomRequest_Sit : RoomRequest
	{
		public int i_PlayerUid;
		public int i_UserToken;

		public int o_SeatIdx;
		public long i_BuyInOptional;

		public ErrorCode o_ErrorCode;

		public override void OnExecute(Room room)
		{
			room.OnUserSit(this);
		}
	}

	// 룸 내에서의 BuyIn
	public class RoomRequest_BuyIn : RoomRequest
	{
		public int i_PlayerUid;
		public int i_UserToken;
		public long i_PlayerCurMoney;
		public long i_Chips; // 추가할 칩
		public bool i_IsSitting; // 자리에 앉으려는 액션인가

		public long o_ResultChips; // 남은 칩 + 추가된 칩
		public int o_SeatIdx = -1;
		public int o_Error;

		public override void OnExecute(Room room)
		{
			room.OnBuyIn(this);
		}
	}

	public class RoomRequest_UpdatePlayerMoney : RoomRequest
	{
		public int i_PlayerUid;
		public int i_UserToken;
		public long i_PlayerMoney;

		public int o_Error;

		public override void OnExecute(Room room)
		{
			room.OnUpdatePlayerMoney(this);
		}
	}

	public class RoomRequest_RoomUserList : RoomRequest
	{
		// 룸 유저(경기참여중 여부 상관없음)
		public List<int> o_UidList = new List<int>();

		public override void OnExecute(Room room)
		{
			room.OnRoomRequest_PlayerUidList(this);
		}
	}

	public class RoomRequest_GetHoleCards : RoomRequest
	{
		public int i_PlayerUid;
		public int i_UserToken;

		public int o_HoleCard0;
		public int o_HoleCard1;
		public int o_ErrorCode;
		// 룸 유저(경기참여중 여부 상관없음)
		public List<int> o_UidList = new List<int>();

		public override void OnExecute(Room room)
		{
			room.GetPlayerHoleCards(this);
		}
	}

	public class RoomRequest_BeginPractice : RoomRequest
	{
		public int i_PlayerUid;
		public int i_UserToken;

		public ErrorCode o_ErrorCode;
		public Protocol.Entities.RoomStatus o_RoomStatus;

		public override void OnExecute(Room room)
		{
			room.OnRequest_BeginPractice(this);
		}
	}

	public class RoomRequest_EndPractice : RoomRequest
	{
		public int i_PlayerUid;
		public int i_UserToken;

		public ErrorCode o_ErrorCode;
		public Protocol.Entities.RoomStatus o_RoomStatus;

		public override void OnExecute(Room room)
		{
			room.OnRequest_EndPractice(this);
		}
	}


	public class RoomRequest
    {
		public int i_RoomUid;
		public Engine.Framework.Task UserTask { get; private set; }
		//public int findAiRoom;
		//public int StageId;
		//public int RoomUid;
		//public int PlayerId;

		//public HoldemLogic.HandActionTypes HandActionType;
		//public long Money;
		//public long o_FixedMoney;
		//public string Nickname;
		public int Strand;
		public bool NeedRetry;
		public ErrorCode ErrorCode;
		public Exception Exception;
		public string ErrorDesc;
		
		//public int[] o_SyncMsgPlayerIds;
		//public MemoryStream o_SyncMsg;
		public DateTime reqTime;
		public DateTime fetchTime;
		public DateTime endExecTime;
		public DateTime endReqTime;

		public Engine.Framework.Callback Callback { get; protected set; }

		public void SetError(Exception e)
		{
			this.Exception = e;
			if (e is GameException)
				this.ErrorCode = (ErrorCode)((GameException)e).ErrorCode;
			else
				this.ErrorCode = ErrorCode.Fail;
			this.ErrorDesc = e.Message + " \n" + e.StackTrace;
		}

		public void DoRequest(Engine.Framework.Task userTask, Engine.Framework.Callback callback)
		{
			this.UserTask = userTask;
			this.Strand = Engine.Framework.Layer.CurrentStrand;
			reqTime = DateTime.Now;

			this.Callback = callback;
			Singleton<RoomLayer>.Instance.Request(this);
		}

		public virtual void OnExecute(Room room)
		{ }
    }
}
