namespace Basis.CDB
{
	using Engine.Framework.Utils;
	using Newtonsoft.Json;
	using System;

	public class MiscDef : IDef
	{
		public int Id;
		public string Value;

		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			Value = loader.ReadString();
		}
	}

	public class MiscCDB : DictionaryCDB<MiscCDB, MiscDef>
	{
		public MiscCDB() :
			base(DbId.Misc, true)
		{
		}


		int extractInt(string title)
		{
			MiscDef def = GetDef(CRC32.GetHashForAnsi(title));
			return JsonConvert.DeserializeObject<int>(def.Value);
		}
		long extractLong(string title)
		{
			MiscDef def = GetDef(CRC32.GetHashForAnsi(title));
			return JsonConvert.DeserializeObject<long>(def.Value);
		}
		int[] extractIntArray(string title)
		{
			MiscDef def = GetDef(CRC32.GetHashForAnsi(title));
			return JsonConvert.DeserializeObject<int[]>(def.Value);
		}
		string[] extractStringArray(string title)
		{
			MiscDef def = GetDef(CRC32.GetHashForAnsi(title));
			return JsonConvert.DeserializeObject<string[]>(def.Value);
		}
		T extractValue<T>(string title)
		{
			MiscDef def = GetDef(CRC32.GetHashForAnsi(title));
			return JsonConvert.DeserializeObject<T>(def.Value);
		}
		T tryExtractValue<T>(string title, T defaultValue)
		{
			MiscDef def = FindDef(CRC32.GetHashForAnsi(title));
			return def == null ? defaultValue : JsonConvert.DeserializeObject<T>(def.Value);
		}

		/// <summary>
		/// 선택 가능한 초상화 후보 수
		/// </summary>
		public int NumOfPortraits
		{
			get
			{
				if (_NumOfPortraits == -1)
					_NumOfPortraits = extractInt("NumOfPortraits");
				return _NumOfPortraits;
			}
		}
		int _NumOfPortraits = -1;

		public int TimeRewardsPeriodHours
		{
			get
			{
				if (_TimeRewardsPeriodHours == -1)
					_TimeRewardsPeriodHours = extractInt("TimeRewardsPeriod");
				return _TimeRewardsPeriodHours;
			}
		}
		int _TimeRewardsPeriodHours = -1;

		public long TimeRewardsValue
		{
			get
			{
				if (_TimeRewardsValue == -1)
					_TimeRewardsValue = extractLong("TimeRewardsValue");
				return _TimeRewardsValue;
			}
		}
		long _TimeRewardsValue = -1;

		public int[] TimeRewardsBonusPercent
		{
			get
			{
				if (_TimeRewardsBonusPercent == null)
					_TimeRewardsBonusPercent = extractValue<int[]>("TimeRewardsBonusPercent");
				return _TimeRewardsBonusPercent;
			}
		}
		int[] _TimeRewardsBonusPercent;

		public int MaxFriendRequests
		{
			get
			{
				if (_MaxFriendRequests == -1)
					_MaxFriendRequests = extractInt("MaxFriendRequests");
				return _MaxFriendRequests;
			}
		}
		int _MaxFriendRequests = -1;

		public int MaxFriends
		{
			get
			{
				if (_MaxFriends == -1)
					_MaxFriends = extractInt("MaxFriends");
				return _MaxFriends;
			}
		}
		int _MaxFriends = -1;

		public long FriendsGift
		{
			get
			{
				if (_FriendsGift == -1)
					_FriendsGift = extractLong("FriendsGift");
				return _FriendsGift;
			}
		}
		long _FriendsGift = -1;

		public int[] FriendsGiftBonusPercent
		{
			get
			{
				if (_FriendsGiftBonusPercent == null)
					_FriendsGiftBonusPercent = extractValue<int[]>("FriendsGiftBonusPercent");
				return _FriendsGiftBonusPercent;
			}
		}
		int[] _FriendsGiftBonusPercent = null;

		public int[] FriendsGiftsLimit
		{
			get
			{
				if (_FriendsGiftsLimit == null)
					_FriendsGiftsLimit = extractValue<int[]>("FriendsGiftsLimit");
				return _FriendsGiftsLimit;
			}
		}
		int[] _FriendsGiftsLimit = null;
		
		public int MailExpirationDays
		{
			get
			{
				if (_MailExpirationDays == -1)
					_MailExpirationDays = tryExtractValue<int>("MailExpirationDays", 7);
				return _MailExpirationDays;
			}
		}
		int _MailExpirationDays = -1;

		public int MaxStage
		{
			get
			{
				if (_MaxStage == -1)
					_MaxStage = tryExtractValue<int>("MaxStage", 0);
				return _MaxStage;
			}
		}
		int _MaxStage = -1;

		public int GameHandsForWatching
		{
			get
			{
				if (_GameHandsForWatching == -1)
					_GameHandsForWatching = tryExtractValue<int>("GameHandsForWatching", 0);
				return _GameHandsForWatching;
			}
		}
		int _GameHandsForWatching = -1;

		public int RoomStandingTimeoutSec
		{
			get
			{
				if (_RoomStandingTimeoutSec == -1)
					_RoomStandingTimeoutSec = tryExtractValue<int>("RoomStandingTimeoutSec", 600);
				return _RoomStandingTimeoutSec;
			}
		}
		int _RoomStandingTimeoutSec = -1;

		public int AutoFoldMaxCount
		{
			get
			{
				if (_AutoFoldMaxCount == -1)
					_AutoFoldMaxCount = tryExtractValue<int>("AutoFoldMaxCount", 2);
				return _AutoFoldMaxCount;
			}
		}
		int _AutoFoldMaxCount = -1;

		public long AdRewards
		{
			get
			{
				if (_AdRewards == -1)
					_AdRewards = tryExtractValue<long>("AdRewards", 3000);
				return _AdRewards;
			}
		}
		long _AdRewards = -1;

		public int AdRewardingCountProtection
		{
			get
			{
				if (_AdRewardingCountProtection == -1)
					_AdRewardingCountProtection = tryExtractValue<int>("AdRewardingCountProtection", 20);
				return _AdRewardingCountProtection;
			}
		}
		int _AdRewardingCountProtection = -1;
	}



}
