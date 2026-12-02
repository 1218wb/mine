#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using System;
using Basis.CDB;

public static class ResourcesPath
{
	// Sprite
	public const string CashIcon = "icon_cash";
	public const string IdolPointIcon = "icon_ip";
	public const string MileageIcon = "icon_miliage";
	public const string FriendPointIcon = "icon_fp";
	public static string[] ColorLineSpriteNames = new string[5] { "r_bg_1", "r_bg_2", "r_bg_3", "r_bg_4", "r_bg_5" };
	public const string SmallFrame = "Inven_Large_Boader_1";
	public const string SmallFrameExclusiveGear = "Inven_Compose_Boader_1";
	public const string BigFrame = "Inven_Large_Boader_2";
	public const string BigFrameExclusiveGear = "Inven_Compose_Boader_2";
	public const string EmptyLeagueTierIcon = "LeagueIcon_0";		// 빈 연맹전 티어 배경아이콘 (원래는 날개모양 아이콘)
	public const string EmptyLeagueTierClass = "LeagueClass_0";		// 빈 연맹전 티어 (원래는 로마 숫자 이미지)

	// Data
	public const string ClientLogicConstDataPath = "NonBundle/ClientConstData";
	public const string RevisionPath = "NonBundle/Revision";
	public const string GameOptionPath = "NonBundle/GameOption";
	public const string BuildDataPath = "/../Build/BuildData.txt";	// Asset 폴더에 대한 상대 경로


	public static string GetDataPath(string assetName)
	{
		string dataPath = String.Empty;

		//if (FrResources.Instance.useBundle == true)
		//{
		//	dataPath = assetName;
		//}
		//else
		{
			dataPath = "Data/" + assetName;
		}

		return dataPath;
	}

	// Prefab
	public static string GetMiscPrefabPath(string name)
	{
		string prefabPath = GetPath("MiscPrefabs/", name);
		return prefabPath;
	}

	public static string GetSettingsPath(string name)
	{
		string prefabPath = GetPath("Settings/", name);
		return prefabPath;
	}

	public static string GetUiPrefabPath(UiId uiId)
	{
		switch (uiId)
		{
			default: ExceptionUtil.Throw("Invalid uiId : " + uiId); return string.Empty;

			// Framework용
			case UiId.MsgBoxUi:	return GetPath("GUI/MsgBoxUi/", "MsgBoxUi");
			case UiId.ExceptionMsgBoxUi: return GetPath("GUI/MsgBoxUi/", "ExceptionMsgBoxUi");
			case UiId.SystemMsgBoxUi: return GetPath("GUI/MsgBoxUi/", "SysMsgBoxUi");
			case UiId.DashboardUi: return GetPath("GUI/Dashboard/", "DashboardUi");
			case UiId.FpsHudUi: return GetPath("GUI/Misc/", "FpsHudUi");
			case UiId.WaitingUi: return GetPath("GUI/Misc/", "WaitingUi");
			case UiId.ConnectingUi: return GetPath("GUI/Misc/", "ConnectingUi");
            case UiId.InstantMsgUi: return GetPath("GUI/MsgBoxUi/", "InstantMsgUi");
			case UiId.MaintenanceMsgBoxUi: return GetPath("GUI/MsgBoxUi/", "MaintenanceMsgBoxUi");
			case UiId.TickerMsgUi: return GetPath("GUI/Common/", "TickerMsgUi");
			// Game 용
			case UiId.TitleMainUi: return GetPath("GUI/Title/", "TitleMainUi");
			case UiId.DevRoomMainUi: return GetPath("GUI/RoomDev/", "DevRoomMainUi");
			case UiId.CardDeckPopupUi: return "GUI/Common/CardDeckPopupUi";
			case UiId.HandPresetEditPopupUi: return "GUI/Common/HandPresetEditPopupUi";
			case UiId.HandPresetSelectPopupUi:return "GUI/Common/HandPresetSelectPopupUi";
			case UiId.LoadingUi: return GetPath("GUI/Common/", "LoadingUi");
			case UiId.DevOptionMainUi: return GetPath("GUI/Misc/", "DevOptionMainUi");
			// 로비
			case UiId.LobbyMainUi: return GetPath("GUI/Lobby/", "LobbyMainUi");
			case UiId.BuyInPopupUi: return GetPath("GUI/Lobby/", "BuyInPopupUi");
			case UiId.UserInfoPopupUi: return GetPath("GUI/Lobby/", "UserInfoPopupUi");
			case UiId.AvartarListPopupUi: return GetPath("GUI/Lobby/", "AvartarListPopupUi");
			case UiId.NationalFlagListPopupUi: return GetPath("GUI/Lobby/", "NationalFlagListPopupUi");
			case UiId.CollectPopupUi: return GetPath("GUI/Lobby/", "CollectPopupUi");
			case UiId.LeagueResultPopupUi: return GetPath("GUI/Lobby/", "LeagueResultPopupUi");
			case UiId.SettingsPopupUi: return GetPath("GUI/Lobby/", "SettingsPopupUi");
			case UiId.LanguageSelectionPopupUi: return GetPath("GUI/Lobby/", "LanguageSelectionPopupUi");
			// 친구
			case UiId.FriendsPopupUi: return GetPath("GUI/Friends/", "FriendsPopupUi");
			case UiId.FriendsCollectPopupUi: return GetPath("GUI/Friends/", "FriendsCollectPopupUi");
			case UiId.MailBoxPopupUi: return GetPath("GUI/Mail/", "MailBoxPopupUi");
			// 룸
			case UiId.ChatInputUi: return GetPath("GUI/Room/", "ChatInputUi");
			case UiId.RoomMainUi: return GetPath("GUI/Room/", "RoomMainUi");
			case UiId.LevelUpAnimUi: return GetPath("GUI/Room/", "LevelUpAnimUi");
			case UiId.HandRankPopupUi: return GetPath("GUI/Room/", "HandRankPopupUi");
			case UiId.BettingSliderUi: return GetPath("GUI/Room/", "BettingSliderUi");
			case UiId.UserInfoRoomPopupUi: return GetPath("GUI/Room/", "UserInfoRoomPopupUi");
			case UiId.GoshopConfirmBoxUi: return GetPath("GUI/Room/", "GoshopConfirmBoxUi");
			// 상점
			case UiId.ShopPopupUi: return GetPath("GUI/Shop/", "ShopPopupUi");
			case UiId.PurchasePopupUi: return GetPath("GUI/Shop/", "PurchasePopupUi");

		}
	}

	private static string GetPath(string path, string name)
	{
		string prefabPath = path + name;
		return prefabPath;
	}

	// Db
	public static string GetDbPath(DbId dbId, LangType langType = LangType.INVALID)
	{
		string assetName = dbId.ToString();

		if (langType == LangType.INVALID)
			return string.Format("CDB/{0}.cdb", assetName);

		string form = "CDB/Local_Ui/{0}_{1}.cdb";
		/*
		string form = string.Empty;

		switch (dbId)
		{
			case DbId.UiLocal:
				form = "CDB/Local_Ui/{0}_{1}";
				break;
			case DbId.QuestLocalDB:
				form = "DB/Local_Quest/{0}_{1}";
				break;
			case DbId.StageLocalDB:
				form = "DB/Local_Stage/{0}_{1}";
				break;
			case DbId.CharNameLocalDB:
				form = "DB/Local_CharName/{0}_{1}";
				break;
			case DbId.CharStoryLocalDB:
				form = "DB/Local_CharStory/{0}_{1}";
				break;
			case DbId.SkillLocalDB:
				form = "DB/Local_Skill/{0}_{1}";
				break;
			case DbId.MaterialItemLocalDB:
				form = "DB/Local_MaterialItem/{0}_{1}";
				break;
			case DbId.EquipItemLocalDB:
				form = "DB/Local_EquipItem/{0}_{1}";
				break;
			case DbId.GuideLocalDB:
				form = "DB/Local_Guide/{0}_{1}";
				break;
			case DbId.DirectionLocalDB:
				form = "DB/Local_Direction/{0}_{1}";
				break;
		}
		*/
		return string.Format(form, assetName, LangTypeS.dbFileSuffixNames[(int)langType]);

	}

	public static string SfxRootDir = "Effects/Sfx/";
	public static string ShopImageRootDir = "Images/Shop/";
	public static string PortraitRootDir = "Images/Avartar/";

	public static string GetPortraitPath(int portraitNo)
	{
		if (portraitNo > MiscCDB.Instance.NumOfPortraits)
			portraitNo = 1;
		if (portraitNo == 0)
			return "Images/Common/Avartar_Default";
		else
			return "Images/Avartar/Avartar " + portraitNo;
	}



	//// 일러스트
	//public const string statueIllustRootDir = "Images/Illust/Statue/";
	//public const string guildwarSpotIllustDir = "Images/Illust/GuildwarSpot/";
	//public const string shopProductIllustRootDir = "Images/Illust/ShopProduct/";
	//   public const string bgIllustRootDir = "Images/Illust/BG/";
	//   public const string characterIllustRootDir = "Images/Illust/Character/";
	//public const string buildingIllustRootDir = "Images/Illust/LobbyPopup/";
	//// background image가 제외된 character illust
	//public const string charillustWithoutBGRootDir = "Images/illust/CharacterBig/";
	//public const string event_illustRootDir = "Images/Illust/Event/";
	//public const string dialogDollModelRootDir = "Models/DialogNPC/";
	//// 아이콘
	//public const string buildingIconRootDir = "Images/Icon/Building/";
	//public const string homeModelRootDir = "Models/Background/00_Stronghold01/";
	//public const string guildTowerIconRootDir = "Images/Icon/Tower/";
	//public const string gwarTechIconRootDir = "Images/Icon/GwarTech/";
	//public static string rewardTypeIconRootDir = "Images/Icon/RewardType/";
	//public static string dummyIconRootDir = "Images/Icon/Item/Dummy";
	//public static string itemIconRootDir = "Images/Icon/Item/";
	//public static string buildingQuestIconRootDir = "Images/Icon/Achievement/";
	//public static string achievementIconRootDir = "Images/Icon/Achievement/";
	//public static string guideIconRootDir = "Images/Icon/Guide/";
	//public static string chapterIconRootDir = ChapterImagePath;
	//public static string guildRaidIconRootDir = LoadingImagePath;
	//public static string skillIconRootDir = "Images/"; // Character Icon도 SKill Icon으로 사용할 수 있도록(전용장비) 좀 더 상위 경로를 사용.  
	//public static string guildTierIconRootDir = "Images/GUI/";
	//public static string hotTimeEventIconRootDir = "Images/Icon/Event_HotTime/";
	//   public static string rewardGroupIconRootDir = "Images/Icon/RewardGroup/";

	//// 기타
	//public const string guildwarMapDir = "GuildwarMap/";
	//public const string guildwarMapDataDir = "GuildwarMapData/";
	//public const string LoadingImagePath = "Images/LoadingImages/";
	//public const string ChapterImagePath = "Images/ChapterImages/";
	//public static string modelRootDir = "Models/Character/";

	//public static string portraitRootDir = "Images/Illust/CharacterSmall/";
	//public static string skillVisualRootDir = "Models/Character/";
	//public static string scenarioFileRootDir = "Scenario/";
	//public static string specialDungeonRootDir = "Images/SpecialDungeon/";
	//public const string chatPrefabDir = "GUI/Chat/";
	//public const string mailPrefabDir = "GUI/Mail/";
	//public const string guildPrefabDir = "GUI/Guild/";
	//public const string guildRePrefabDir = "GUI/Guild/";
	//public const string questPrefabDir = "GUI/Quest/";
	//public const string commonPrefabDir = "GUI/Common/";
	//public const string CommonGuideTextureDir = "Images/CommonGuide/";
	//public const string CommonGuidePrefabDir = "GUI/CommonGuide/";
	//public const string heroViewBackImgDir = "Images/HeroViewBackImg/";
	//public const string npcDialogDir = "NpcDialog/";
	//   public const string gachaIntroCardPackImgDir = "Images/GUI/";
}