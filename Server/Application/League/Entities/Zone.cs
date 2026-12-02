using Basis.Data.Models;
using Engine.Framework;
using Google.Protobuf.Collections;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace League.Entities
{
	public partial class Zone// : Engine.Framework.Task
	{
		public enum States
		{
			Build,
			Normal,
			Settle,
		}
		public int TierNo;
		public int ZoneIdx;
		public bool hasPaid;

		//public List<Protocol.Entities.ZonePlayer> Players;
		public List<ZPlayer> Players;

		//public class ZoneLayer : Engine.Framework.Layer { }
		public Zone(int tier, int idx, int maxPlayers)// : base(Singleton<ZoneLayer>.Instance)
		{
			Debug.WriteLine($"League Zone Created. tier={tier} idx={idx}");
			Players = new List<ZPlayer>();
			TierNo = tier;
			ZoneIdx = idx;
		}
	}

	public class ZPlayer
	{
		public int PlayerUid;
		public string Nickname;
		public int PortraitNo;
		public long FbUserId;
		public long Score;
		public long ScoreTime;
		public int TierNo;
		public int ZoneIdx;
		////여기까지 ZonePlayer와 같음.
		
		public int Settle_NextTier;
		public long Settle_Reward;

		public Protocol.Entities.ZonePlayer ToZonePlayer()
		{
			return new Protocol.Entities.ZonePlayer()
			{
				PlayerUid = PlayerUid,
				Nickname = Nickname,
				PortraitNo = PortraitNo,
				FbUserId = FbUserId,
				Score = Score,
				ScoreTime = ScoreTime,
				TierNo = TierNo,
				ZoneIdx = ZoneIdx
			};
		}
	}

}
