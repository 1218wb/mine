using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Engine.Framework;
using Google.Protobuf.Collections;
using League.Entities;

namespace League
{
	public class LeagueRequest
	{
		public LeagueRequest()
		{
			//OverrideExecute = Execute;
		}
		public Engine.Framework.Callback ResponseCallBack { get; set; }

		public virtual void Send(Engine.Framework.Callback callback = null)
		{
			ResponseCallBack = callback;
			Singleton<LeagueLayer>.Instance.OnRequest(this);
		}

		internal virtual void OnExecute()
		{

		}

		public int Error { get; protected set; }
		public System.Exception Exception { get; protected set; }
		//public Engine.Framework.Callback OverrideExecute { get; set; }

		public void SetError(int error)
		{
			this.Error = error;
		}

		internal protected virtual void SetResult(int result)
		{
			this.Error = result;
			//TCS?.SetResult(result);
		}
		internal protected virtual void SetResult(Exception e)
		{
			this.Exception = e;
			if (e is Engine.Framework.GameException)
				this.Error = ((Engine.Framework.GameException)e).ErrorCode;
			else
				this.Error = -1;
			//TCS?.SetException(e);
		}
	}

	public class LeagueRequest_WinMoney : LeagueRequest
	{
		public int i_PlayerUid;
		public long i_WinMoney;

		public Protocol.ErrorCode o_ErrorCode;
		public int o_DayNo;
		public long o_FinalScore;
		public int o_currTierNo; // normal상태일때만 반환
		public bool o_IsSettleMode;
		public DateTime o_TimeStamp;
		public Protocol.Entities.LeagueZoneStatus o_ZoneStatus;
		public Protocol.Entities.LeagueZoneStatus o_ZoneStatusPartial;

		internal override void OnExecute()
		{ //((LeagueServer Thread))
			LeagueContainer.Instance.OnRequest_WinMoney(this);
		}
	}

	public class LeagueRequest_Login : LeagueRequest
	{
		public int i_PlayerUid;
		public string i_Nickname;
		public int i_PortraitNo;
		public long i_FbUserId;
		public int i_Tier;
		public long i_Score;
		public DateTime i_ScoreTime;
		public int i_Tier2;
		public long i_Score2;
		public DateTime i_ScoreTime2;

		public int o_DayNo;
		public DateTime o_LeagueBeginTime;
		public DateTime o_LeagueEndTime;
		public bool o_IsSettleMode;
		public bool o_DoResolve;
		public bool o_ZoneModified;

		public Protocol.Entities.LeagueZoneStatus o_ZoneStatus;
		public Protocol.Entities.LeagueZoneStatus o_ZoneStatusPartial;

		internal override void OnExecute()
		{
			LeagueContainer.Instance.OnRequest_Login(this);
		}
	}

	public class LeagueRequest_ChangeProfile : LeagueRequest
	{
		public int i_PlayerUid = -1;
		public string i_Nickname = null;
		public int i_PortraitNo = -1;
		public long i_FbUserId = -1;

		internal override void OnExecute()
		{
			LeagueContainer.Instance.OnRequest_ChangeProfile(this);
		}
	}

	public class LeagueRequest_InsertPlayers : LeagueRequest
	{
		public List<Entities.ZPlayer> i_players = new List<Entities.ZPlayer>();

		internal override void OnExecute()
		{ //((LeagueServer Thread))
			LeagueContainer.Instance.OnRequest_InsertPlayers(this);
		}
	}

	public class LeagueRequest_PayReward : LeagueRequest
	{
		public int i_StartTierIdx;
		public int i_StartZoneIdx;

		internal override void OnExecute()
		{
			LeagueContainer.Instance.OnRequest_PayReward(this);
		}
	}

	public class LeagueRequest_ZoneStatus : LeagueRequest
	{
		public int i_PlayerUid;

		public int o_LeagueDayNo;
		public Protocol.Entities.LeagueZoneStatus o_ZoneStatus;
		public int o_Error;

		internal override void OnExecute()
		{
			LeagueContainer.Instance.OnRequest_ZoneStatus(this);
		}
	}


}
