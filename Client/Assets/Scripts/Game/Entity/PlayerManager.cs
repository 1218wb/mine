using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Entity
{

	public class PlayerManager
	{
		static PlayerManager _instance;
		public static PlayerManager Instance
		{
			get
			{
				if (_instance == null)
					_instance = new PlayerManager();
				return _instance;
			}
		}

		public PlayerStatus PlayerStatus { get; private set; }

		// PlayerStatus의 profileJson과 일치.
		public PlayerProfile PlayerProfile { get; private set; }
		// 광고 보상
		public long AdRewards { get; private set; }

		public PlayerManager()
		{
			PlayerStatus = new Protocol.Entities.PlayerStatus() { Lv = 1 };
			PlayerProfile = new PlayerProfile() { PortraitNo = 1 };
		}

		public void OnLogin(Protocol.Actions.Login msg)
		{
			this.PlayerStatus = msg.PlayerStatus;
			this.PlayerProfile = FrUtil.JsonToObj<PlayerProfile>(this.PlayerStatus.ProfileJson);
			this.AdRewards = msg.AdRewards;

			UpdateLocalPush();

			GameEvents.OnPlayerModified(PlayerModFlags.All);
		}



		public void OnSync_PlayerInfo(Protocol.Sync.PlayerInfo playerInfo)
		{
			PlayerModFlags modFlags = getModFlags(playerInfo.PlayerStatus);

			this.PlayerStatus = playerInfo.PlayerStatus;
			this.PlayerProfile = FrUtil.JsonToObj<PlayerProfile>(this.PlayerStatus.ProfileJson);

			if(modFlags.HasFlag(PlayerModFlags.FreeGiftTime))
				UpdateLocalPush();

			GameEvents.OnPlayerModified(modFlags);
			if (modFlags.HasFlag(PlayerModFlags.Lv))
				GameEvents.OnLevelModified();
		}

		public void OnSync_WealthInfo(Protocol.Sync.WealthInfo wealthInfo)
		{
			PlayerModFlags modFlags = getModFlags(wealthInfo.WealthStatus);

			var ws = wealthInfo.WealthStatus;

			this.PlayerStatus.Lv = ws.Lv;
			this.PlayerStatus.Exp = ws.Exp;
			this.PlayerStatus.Money = ws.Money;

			GameEvents.OnPlayerModified(modFlags);
			if (modFlags.HasFlag(PlayerModFlags.Lv))
				GameEvents.OnLevelModified();
		}

		public void OnResp_PlayerStatus(Protocol.Entities.PlayerStatus ps)
		{
			PlayerModFlags modFlags = getModFlags(ps);
			this.PlayerStatus = ps;
			this.PlayerProfile = FrUtil.JsonToObj<PlayerProfile>(this.PlayerStatus.ProfileJson);

			GameEvents.OnPlayerModified(modFlags);
			if (modFlags.HasFlag(PlayerModFlags.Lv))
				GameEvents.OnLevelModified();
		}

		public void OnResp_WealthStatus(Protocol.Entities.WealthStatus ps)
		{
			PlayerModFlags modFlags = getModFlags(ps);

			this.PlayerStatus.Lv = ps.Lv;
			this.PlayerStatus.Exp = ps.Exp;
			this.PlayerStatus.Money = ps.Money;
			this.PlayerStatus.Ruby = ps.Ruby;

			GameEvents.OnPlayerModified(modFlags);
			if (modFlags.HasFlag(PlayerModFlags.Lv))
				GameEvents.OnLevelModified();
		}

		public void OnResp_Money(long money)
		{
			PlayerModFlags modFlags = 0;

			this.PlayerStatus.Money = money;

			GameEvents.OnPlayerModified(modFlags);
		}

		public void OnResp_ExitRoom(Protocol.Actions.ExitRoom exitRoom)
		{
			PlayerModFlags modFlags = 0;

			this.PlayerStatus.Money = exitRoom.Money;
			GameEvents.OnPlayerModified(modFlags);
		}


		PlayerModFlags getModFlags(PlayerStatus newStatus)
		{
			PlayerModFlags modFlags = 0;
			if (this.PlayerStatus.Lv != newStatus.Lv)
				modFlags |= PlayerModFlags.Lv;
			if (this.PlayerStatus.ProfileJson != newStatus.ProfileJson)
				modFlags |= PlayerModFlags.Portrait;
			if (this.PlayerStatus.FreeGiftTime != newStatus.FreeGiftTime)
				modFlags |= PlayerModFlags.FreeGiftTime;
			return modFlags;
		}

		PlayerModFlags getModFlags(WealthStatus newStatus)
		{
			PlayerModFlags modFlags = 0;
			if (this.PlayerStatus.Lv != newStatus.Lv)
				modFlags |= PlayerModFlags.Lv;
			return modFlags;
		}

		public void UpdateLocalPush()
		{
			if (this.PlayerStatus.FreeGiftTime > ServerClock.Time.Ticks && DeviceConfig.Instance.BonusPush)
			{
				LocalPushUtil.Register(LocalPushUtil.ID.FreeGift, new TimeSpan(this.PlayerStatus.FreeGiftTime - ServerClock.Time.Ticks));
			}
			else
			{
				LocalPushUtil.Cancel(LocalPushUtil.ID.FreeGift);
			}
		}
	}

}