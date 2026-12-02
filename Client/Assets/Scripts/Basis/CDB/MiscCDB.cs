namespace Basis.CDB
{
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
			return FrUtil.JsonToObj<int>(def.Value);
		}
		int[] extractIntArray(string title)
		{
			MiscDef def = GetDef(CRC32.GetHashForAnsi(title));
			return FrUtil.JsonToObj<int[]>(def.Value);
		}
		string[] extractStringArray(string title)
		{
			MiscDef def = GetDef(CRC32.GetHashForAnsi(title));
			return FrUtil.JsonToObj<string[]>(def.Value);
		}
		T extractValue<T>(string title)
		{
			MiscDef def = GetDef(CRC32.GetHashForAnsi(title));
			return FrUtil.JsonToObj<T>(def.Value);
		}
		T tryExtractValue<T>(string title, T defaultValue)
		{
			MiscDef def = FindDef(CRC32.GetHashForAnsi(title));
			return def == null ? defaultValue : FrUtil.JsonToObj<T>(def.Value);
		}

		///// <summary>
		///// 칩획득시 리그 상금 추가율 (만분율)
		///// </summary>
		//public int[] RewardsSavingPercent
		//{
		//	get
		//	{
		//		if (_rewardsSavingPercent == null)
		//			_rewardsSavingPercent = extractIntArray("rewardsSavingPercent");
		//		return _rewardsSavingPercent;
		//	}
		//}
		//int[] _rewardsSavingPercent;

		/// <summary>
		/// 시간보상 연출간격
		/// </summary>
		public int PrizePoolTimeRewardsUpdateSec
		{
			get
			{
				if(_PrizePoolTimeRewardsUpdateSec == -1)
					_PrizePoolTimeRewardsUpdateSec = extractInt("PrizePoolTimeRewardsUpdateSec");
				return _PrizePoolTimeRewardsUpdateSec;
			}
		}
		int _PrizePoolTimeRewardsUpdateSec = -1;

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
					_TimeRewardsValue = extractValue<long>("TimeRewardsValue");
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
					_FriendsGift = extractValue<long>("FriendsGift");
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

		public string[] GoogleProducts
		{
			get
			{
				return extractValue<string[]>("GoogleProducts");
			}
		}

		// 앱평가 가능 레벨
		public int LvForAppRating
		{
			get {  return extractValue<int>("LvForAppReview"); }
		}

		// 앱평가 구글 URL
		public string AppReviewUrl_Google
		{
			get
			{
				return extractValue<string[]>("AppReviewUrl_Google")[0];
			}
		}
		public string ShareLinkUrl_Google
		{
			get { return extractValue<string[]>("ShareLinkUrl_Google")[0]; }
		}

		public string InqueryEmailAddress
		{
			get {  return extractValue<string[]>("InqueryEmailAddress")[0]; }
		}
		
	}

}