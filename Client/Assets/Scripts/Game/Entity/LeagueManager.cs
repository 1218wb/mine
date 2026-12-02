using Basis.CDB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Entity
{

	public class LeagueManager
	{
		static LeagueManager _instance;
		public static LeagueManager Instance
		{
			get
			{
				if (_instance == null)
					_instance = new LeagueManager();
				return _instance;
			}
		}

		public bool IsSettlement { get { return ZoneStatus.IsSettlement == 1; } }
		public bool IsZoneStatusDeferred { get; private set; }
		public DateTime LeagueBeginTime { get; private set; }
		public DateTime LeagueEndTime { get; private set; }

		public Protocol.Entities.LeagueZoneStatus ZoneStatus { get; private set; }

		public long PlayerTotalScore { get; private set; }

		public int MyRankDelta { get; private set; }

		int _myPlayerUid = 0;
		public int MyRank { get; private set; }
		public long MyScore { get; private set; }
		public long MyScoreDelta { get; private set; }

		// 리그 시간 보상
		public long CalcTimeRewards(DateTime time)
		{
			LeagueDef def = LeagueCDB.Instance.GetDef(ZoneStatus.TierNo);
			long leaguePeriod = (LeagueEndTime - LeagueBeginTime).Ticks;
			long pastTime = MathUtil.Clamp(0, (time - LeagueBeginTime).Ticks, leaguePeriod);

			return def.TimeRewardsTotal * pastTime / leaguePeriod;
		}

		public void OnLogin(Protocol.Actions.Login msg)
		{
			_myPlayerUid = msg.PlayerStatus.Uid;

			this.ZoneStatus = msg.ZoneStatus;

			this.LeagueBeginTime = new DateTime(msg.LeagueBeginTime);
			this.LeagueEndTime = new DateTime(msg.LeagueEndTime);

			//this.ZoneStatus.ZonePlayers.Clear();
			//this.ZoneStatus.

			LeagueDef def = LeagueCDB.Instance.GetDef(ZoneStatus.TierNo);
			sortZonePlayers(def);
			
			GameEvents.OnLeagueModified();

			if (msg.LeagueResult != null)
			{
				GameEvents.LeagueResults.Add(msg.LeagueResult);
				GameEvents.OnLeagueResult();
			}
		}

		public void OnResp_ExitRoom(Protocol.Actions.ExitRoom msg)
		{
			if (msg.ZoneStatus != null)
			{
				IsZoneStatusDeferred = false;
				this.ZoneStatus = msg.ZoneStatus;

				LeagueDef def = LeagueCDB.Instance.GetDef(ZoneStatus.TierNo);
				sortZonePlayers(def);
				GameEvents.OnLeagueModified();

				if (msg.LeagueResult != null)
				{
					GameEvents.LeagueResults.Add(msg.LeagueResult);
					GameEvents.OnLeagueResult();
				}
			}
		}

		public void OnSync_LeagueInfo(Protocol.Sync.LeagueInfo leagueInfo)
		{
			this.ZoneStatus = leagueInfo.ZoneStatus;

			LeagueDef def = LeagueCDB.Instance.GetDef(ZoneStatus.TierNo);
			sortZonePlayers(def);
		
			GameEvents.OnLeagueModified();
		}

		public void OnSync_LeaguePartialInfo(Protocol.Sync.LeaguePartialInfo leagueInfo)
		{
			LeagueDef def = LeagueCDB.Instance.GetDef(ZoneStatus.TierNo);

			var status = leagueInfo.ZoneStatus;
			foreach (var player in status.ZonePlayers)
			{
				var index = this.ZoneStatus.ZonePlayers.FindIndex(x => x.PlayerUid == player.PlayerUid);
				if (index != -1)
					this.ZoneStatus.ZonePlayers[index] = player;
				else
				{
					int currCount = this.ZoneStatus.ZonePlayers.Count;
					if (currCount >= def.GroupCnt && this.ZoneStatus.ZonePlayers[currCount - 1].PlayerUid < 0)
						this.ZoneStatus.ZonePlayers.RemoveAt(currCount - 1);

					this.ZoneStatus.ZonePlayers.Add(player);
				}
			}

			sortZonePlayers(def);
			GameEvents.OnLeagueModified();
		}

		public void OnSync_LeagueSettleBegin(Protocol.Sync.LeagueSettleBegin settleBegin)
		{
			this.ZoneStatus.IsSettlement = 1;
			GameEvents.OnLeagueModified();
		}

		public void OnSync_LeagueSettleEnd(Protocol.Sync.LeagueSettleEnd settleEnd)
		{
			if (settleEnd.ZoneStatus == null)
			{
				IsZoneStatusDeferred = true;
				this.ZoneStatus = new Protocol.Entities.LeagueZoneStatus() { IsSettlement = 0, TierNo = 1 };
			}
			else
				this.ZoneStatus = settleEnd.ZoneStatus;

			this.LeagueEndTime = new DateTime(settleEnd.LeagueEndTime);

			LeagueDef def = LeagueCDB.Instance.GetDef(ZoneStatus.TierNo);
			sortZonePlayers(def);

			GameEvents.OnLeagueModified();

			if (settleEnd.LeagueResult != null)
			{
				GameEvents.LeagueResults.Add(settleEnd.LeagueResult);
				GameEvents.OnLeagueResult();
			}
		}

		void sortZonePlayers(LeagueDef leagueDef)
		{
			var players = this.ZoneStatus.ZonePlayers.ToList();
			players.Sort((A, B) =>
			{
			// 1차 Score정렬 (역순)
			int n = B.Score.CompareTo(A.Score);
				if (n != 0)
					return n;
			// 2차 시간순
			n = A.ScoreTime.CompareTo(B.ScoreTime);
				if (n != 0)
					return n;
			// 3차 PlayerUid순
			return A.PlayerUid.CompareTo(B.PlayerUid);
			});
			this.ZoneStatus.ZonePlayers.Clear();
			this.ZoneStatus.ZonePlayers.AddRange(players);

			PlayerTotalScore = 0;
			foreach (var player in this.ZoneStatus.ZonePlayers)
				PlayerTotalScore += player.Score;

			PlayerTotalScore += leagueDef.MinMaxRewards[0];
			if (PlayerTotalScore > leagueDef.MinMaxRewards[1])
				PlayerTotalScore = leagueDef.MinMaxRewards[1];

			int myIndex = players.FindIndex(zp => zp.PlayerUid == _myPlayerUid);
			if (myIndex == -1)
				return;
			this.MyScoreDelta = players[myIndex].Score - MyScore;
			this.MyScore = players[myIndex].Score;
			int newRank = myIndex + 1;
			this.MyRankDelta = newRank - MyRank;
			this.MyRank = newRank;

			
		}

	}

}