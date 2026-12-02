using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class FrameworkCommon
{
	public static AppType appType = AppType.Client;
}

//public enum LangType
//{
//	InvalidCountry = -1,
//	Eng = 0, // 영어
//	Kor = 1, // 한국어
//	Jpn = 2, // 일본어
//}

public enum AppType
{
	Client,
	SkillTestTool,
}

public enum BuildMode
{
	Dev = 0,
	QA = 1,
	Live = 2,
}

// OS 타입
public class OsType
{
	public const int None = 0;
	public const int Android = 1;
	public const int Ios = 2;
	public const int Pc = 3;
}

// 마켓 타입
public enum MarketType
{
	None = 0,
	GooglePlay = 1, // Google Play Store
	AppStore = 2, // Apple App Store
	Amazon = 3,
	OneStore = 4,
	Rebi = 101
}

// 서비스 단계. 체크버전시 서버가 보내주는 값.
public enum ServiceStages
{
	None = 0,
	Dev = 1,
	Alpha = 2,
	Qa = 3,
	Submission = 4, // 심사용
	Live = 5,
}

public enum OnlineMode
{
	NotDefined = -1,
	Offline = 0,
	Online = 1,
}

public enum StoreMode
{
	Default = 0,
	OneStore = 1,
}

// 서비스타입. DB데이터를 서비스 타입에 따라 구분하여 사용하기 위함.
// (주의: 값을 바꾸지 말것. DB시트에서도 사용하는 타입)
public enum ServiceType
{
	None = 0,
	Dev = 100,
	QA = 200,
	Live = 300,
}

//// OS 타입
//public class OsType
//{
//	public const int Android = 0;
//	public const int IOS = 1;
//}

// 마켓 타입
//public class MarketType
//{
//	public const int PlayStore = 0; // Google Play Store
//	public const int AppStore = 1; // Apple App Store
//	public const int TStore = 2; // SK T-Store
//}

public class Invalid
{
	public const int id = -1;
	public const long no = 0;
	public const float distance = -1;
	public const int idx = -1;
	public const float heading = -1;
	public const int version = -1;
	public const int rank = -1;
	public const int stageId = -1;
	public const int type = -1;
	public const int seconds = -1;
}


public class Tags
{
	public const string Untagged = @"Untagged";
	public const string Beacon = @"Beacon";
	public const string MainCamera = @"MainCamera";
}
public class Layers
{
	public static readonly int Default;
	public static readonly int UI;
	public static readonly int UI3D;
	public static readonly int Ground;
	public static readonly int Obstacles;
	public static readonly int Buildings;
	public static readonly int Characters;
	public static readonly int TransparentFX;
	public static readonly int Beacons;
	public static readonly int NoMove;
	public static readonly int SkillActionFocus; // Skill사용 캐릭를 강조하여 렌더링 위한 레이어.
	public static readonly int SkillActionDimmer; // SkillActionFocus레이어의 배경을 어둡게 처리하기 위한 가리개용 레이어.
	public static readonly int Doll;
	public static readonly int HeroView;
	public static readonly int IgnoreRaycast;

	static Layers()
	{
		Default = LayerMask.NameToLayer(@"Default");
		UI = LayerMask.NameToLayer(@"UI");
		UI3D = LayerMask.NameToLayer(@"UI3D");
		Ground = LayerMask.NameToLayer(@"Ground");
		Obstacles = LayerMask.NameToLayer(@"Obstacles");
		Buildings = LayerMask.NameToLayer(@"Buildings");
		Characters = LayerMask.NameToLayer(@"Characters");
		TransparentFX = LayerMask.NameToLayer(@"TransparentFX");
		Beacons = LayerMask.NameToLayer(@"Beacons");
		NoMove = LayerMask.NameToLayer(@"NoMove");
		SkillActionFocus = LayerMask.NameToLayer(@"SkillActionFocus");
		SkillActionDimmer = LayerMask.NameToLayer(@"SkillActionDimmer");
		Doll = LayerMask.NameToLayer(@"Doll");
		HeroView = LayerMask.NameToLayer(@"HeroView");
		IgnoreRaycast = LayerMask.NameToLayer(@"Ignore Raycast");
	}
}

public class LayerMasks
{
	public static readonly int Default;
	public static readonly int UI;
	public static readonly int UI3D;
	public static readonly int Ground;
	public static readonly int Obstacles;
	public static readonly int Buildings;
	public static readonly int Characters;
	public static readonly int TransparentFX;
	public static readonly int Beacons;
	public static readonly int NoMove;
	public static readonly int SkillActionFocus;
	public static readonly int SkillActionDimmer;
	public static readonly int IgnoreRaycast;

	public static readonly int MainCameraEventMask;

	static LayerMasks()
	{
		Default = 1 << Layers.Default;
		UI = 1 << Layers.UI;
		UI3D = 1 << Layers.UI3D;
		Ground = 1 << Layers.Ground;
		Obstacles = 1 << Layers.Obstacles;
		Buildings = 1 << Layers.Buildings;
		Characters = 1 << Layers.Characters;
		TransparentFX = 1 << Layers.TransparentFX;
		Beacons = 1 << Layers.Beacons;
		NoMove = 1 << Layers.NoMove;
		SkillActionFocus = 1 << Layers.SkillActionFocus;
		SkillActionDimmer = 1 << Layers.SkillActionDimmer;
		IgnoreRaycast = 1 << Layers.IgnoreRaycast;

		MainCameraEventMask = Ground | Characters | Obstacles | NoMove/* | ActionCut*/;
	}
}

public class Flags32
{
	public const int All = ~0;
}

public enum LazyUpdateType
{
	Every50ms,
	Every100ms,
	Every1s,
	Every5s,
	Every10s,
	Every1m,
	Every1h,
	Every1dAttention,
	Every1dContent,
	_NumOfTypes
}


public interface IRedmarkable
{
	void SetRedmark(string index, bool state);
	void RefreshRedmark();
}


public enum Option
{
	None,
	OnlyTest, // 실행하는 대신 조건 테스트만 하는 것인지 여부.
}

// 버튼 사운드 타입. ID순서가 바뀌지 않게 유의 할것.
public enum ButtonSoundType
{
	General, // 일반
	Close = 1, // 닫기, 뒤로가기
	DashboardGoods = 2, // 대시보드 재화 버튼
	DialogNext = 3, // 대사 터치, 스킵
	QuestNpc = 4, // 퀘스트 NPC 터치
	NavigationArrow = 5, // 좌우 네비게이션 화살표
	ShopProduct = 6, // 상점 상품 터치.
}


public enum AttachmentSite
{
	None,
	Base,
	Center,
	LeftWeapon,
	RightWeapon,
	Hit,
	Head,
	BGCenter,
	Top,
	LeftHand,
	RightHand,
}
public enum FXBoneType
{
	Center,
	Head,
	LeftWeapon,
	RightWeapon,
	Hit,
	Top,
	LeftHand,
	RightHand,
	Neck, // 영웅창 카메라 줌을 위한 피봇 용도
	Pelvis, // 영웅창 카메라 줌을 위한 피봇 용도
	Reserved8,
	Reserved9,
	Reserved10,
	Reserved11,
	Reserved12,
	Reserved13,
	Reserved14,
	_NumOfTypes,
}

[System.Serializable]
public struct AttachOffset
{
	public Vector3 position;
	public Vector3 euler; // 편집시 사용
	public Quaternion rotation; // 캐쉬된 로테이션
	public Vector3 scale;
	public void Reset()
	{
		position = Vector3.zero;
		rotation = Quaternion.identity;
		scale = Vector3.one;
	}
}

public class ServerCand
{
	public int locType;
	public int region;
	public string loginDomain;
	public string domain;
	public string name;
	public int state; // enum ServerState 참조
	public int timezone;
}

// 클라이언트 언어 타입
// 주의: 이 정의가 바뀌면 UnityPlayerActivity.java의 'FRLocales' 목록도 수정해야 한다.!!!
public enum LangType
{
	ENG = 0, // 영어
	KOR = 1, // 한국어
	JPN = 2, // 일본어
	SCN = 3, // 간체
	TCN = 4, // 번체
	SPA = 5, // 스페인어
	GER = 6, // 독일어
	FRE = 7, // 프랑스어
	RUS = 8, // 러시아어
	POR = 9, // 포르투칼어
	VIE = 10, // 베트남어
	THA = 11, // 태국어
	ARA = 12, // 아랍어
	INVALID = -1
}

public static class LangTypeS
{
	public static readonly string[] values = {
		@"English",
		@"한글",
		@"日本語",
		@"简体中文",
		@"繁體中文",
		@"Español",
		@"Deutsch",
		@"Français",
		@"Русский",
		@"Português",
		@"Tiếng Việt",
		@"ไทย",
		@"العربية",
	};
	public static string[] dbFileSuffixNames = {
		@"en", // 영
		@"ko", // 한
		@"jp", // 일
		@"sc", // 간체
		@"tc", // 번체
		@"es", // 스페인
		@"ge", // 독일
		@"fr", // 프
		@"ru", // 러
		@"pt", // 포르투갈
		@"vn", // 베트남
		@"th", // 태국
		@"ar", // 아랍어
	};
}

public static class ServerRegion
{
	public const int SEA = 1;
	public const int US = 2;
	public const int EU = 3;
	public const int CN = 4;
	public const int KR = 5;
}

public enum DbId
{
	InvalidId = 0,
	Level = 1,
	League = 2,
	Misc = 3,
	Stage = 4,
	Sfx = 5,
	Sound = 6,
	UiLocal = 7,
	Chat = 8,
	Shop = 9,
	CountryCode = 10,
}

[System.Flags]
public enum WorldCameraHideReason
{
	HeroView = 0,
	SceneMainUiPushed = 1,
	NoMoreNeedRendering = 2,
	_NumOfTypes,
}


[System.Serializable]
public class ServerUrlEntry
{
	public BuildMode type;
	public string name;
	public string url;
}

[System.Serializable]
public class ServerLocationEntry
{
	public int locId;
	public string name;
	public bool isLive;
}

public enum SignPrefixType
{
	Normal,
	UsePlus,
	UsePlusFromZero,
}

public enum ButtonFindType
{
	TutorialArea = -1,
	ButtonId,
	CharNameKey, // 용병이름키로 찾는다 (참고: 이름키는 로컬라이즈키를 의미하며 한글이다!!)
	ChapterNo,
	StageId,
	ActionBar,
	ItemId,
	UIWidget, // UIWidget이 있는 gameObject이름으로 찾는다
}

public class AppBuildInfo
{
	public string date;
}
