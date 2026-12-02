using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
 
public delegate void CallbackType();
public delegate void BoolCallbackType(bool state);
public delegate void IntCallbackType(int num);
public delegate void GameObjectCallbackType(GameObject go);
public delegate void MsgBoxCallbackType(string btId);
public delegate void CallbackWithUiParam(UiParam uiParam);
//public delegate NetErrorResult NetErrorCallbackType(NetError netError);

// PopUpUi용 콜백타입.
// ClosePopUpUi(PopUpUiResult)에 의해 지정된 result가 파라메터로 넘어오게 된다.
// 참고: 터치에 의해 Close될 경우엔 null이 넘어오게 되는데(null 체크 필요), 
//        이를 피하려면 PopUpUiCtrl.OnClickPopUpUi()을 override하여 직접 ClosePopUpUi(result)를 호출하면 된다.
//public delegate void PopUpUiCallbackType(PopUpUiResult result);

//public delegate void EndActionCbType(long no);	// Battle Del
//public delegate void BattleRhythmCbType(List<RhythmJudgeType> slotIdxGrpResultList); // BattleRhythmResult Del
//public delegate void SfxEventCbType(long kaizinCardNo, SfxEventType sfxEventType);
//public delegate void StartActionCb(int sfxInstanceId, SfxEventType sfxEventType, string prefabName);
//public delegate void HandleActionCb(int sfxInstanceId, SfxEventType sfxEventType, string prefabName);
//public delegate void HandleClientErrorCb(ClientErrorCode clientErrorCode);

public class ClientViewDefine
{
	public const float MaxProgressValue = 1.0f;
	public const float MinProgressValue = 0.0f;

	// PlayerPref 에 bool 값을 표현할 int 값
	public const int True = 1;
	public const int False = 0;

	// GUI가 사용하는 RenderQueue 기본값.
	public const int BaseRenderQueue = 0;

	//public const string TransparentColoredShaderAlpha = "Unlit/Transparent Colored (AlphaClip)";
	//public const string TransparentColoredShader = "Unlit/Transparent Colored";
	//public const string GreyScaleShader = "Custom/Unlit_GreyScale";
}

// 새 Size타입을 끼워넣을시, 기존 ID값은 건드리지 말고 위아래의 중간값으로 할 것.
// 가급적 알파벳 순으로.

public enum FontSizeType
{
	None = 0,
	NormalText = 1000,
	ButtonLabel = 5000,
	MsgBoxTitle = 6000,
	MsgBoxMsg = 7000,

}
public class FontSizeMap
{
	public static Dictionary<FontSizeType, int> map = new Dictionary<FontSizeType, int>();

	const int defaultSize = 16;
	static FontSizeMap()
	{
		map[FontSizeType.NormalText] = 24;
		map[FontSizeType.MsgBoxTitle] = 32;
		map[FontSizeType.MsgBoxMsg] = 24;
		map[FontSizeType.ButtonLabel] = 24;
	}
	public static int GetFontSize(FontSizeType type)
	{
		int size;
		if (map.TryGetValue(type, out size))
			return size;
		FrDebug.Assert(false);
		return defaultSize;
	}
}


#region GuiLayer
/// 렌더링 레이어별로 RenderQueue가 결정되며, 하위 레이어는 상위레이어를 절대로 가리지 않는다.
/// GuiLayer와 RenderQueue값의 관계는 RenderQueue = GuiLayer
public enum GuiLayer
{
	Undefined = 0,
	
	_RootUi3D = 2999,
	_RootUi = 3000,
	
	World = 3001, // 가장 바닥에 깔리는 이미지. (전투배경, 씬배경 이미지 등)
	WorldFx = 3100, // Background용 효과

	WorldBattleNameplate = 4000, //HP바 등
	WorldCombatPopup = 5000, // 데미지 폰트 등
	WorldBalloonTalk = 6000, // 캐릭터들의 풍선말
	WorldOverlay = 9900,

	ContentUi = 10000, // 캐릭터목록, 스테이지 선택
	ContentUiFx = 11000,
	ContentUiFx2 = 12000,
	ContentOverlay = 14900,

	MainframeUi = 15000,		// 메인메뉴 버튼, 스테이터스 바
	MainframeUiFx = 16000,

	MainframeOverlay = 16900,// 팝업 이하의 모든 레이어를 차단하는 터치박스 용
	
	PopupUiBgFx = 19900,
	PopupUi = 20000,	// 팝업 UI (메시지박스 제외)
	PopupUiOverlay = 20900, // PopupUi 레이어를 모두 가리는 레이어
	PopupUiFx = 21000,	// 팝업 UI에서 사용할 효과용도

	ChatUi = 23000,
	PopupUiOverChatUi = 24000,

	MsgBoxUi = 25000, // 게임 메시지 박스

	UserInputBlockPanel = 27999,

	TutorialMainUi = 28000,
	TutorialStepUi = 28100,
	DollModel = 29000,

	EventUi = 30000,

	WaitingUi = 31800,

	ConnectingUi = 31900,

	SystemMsgBoxUi = 32000,// 시스템 메시지 박스(게임 종료, 시스템 오류 등)

	ExceptionMsgBoxUi = 32050,

	// SFX편집용
	SfxEditMode = 32100,

	FPSHUD = 32190,
	//
	//주의: 32200 이상은 인식하지 않음
	//
	_LastValue = FPSHUD
}

//public enum GuiLayer
//{
//	Undefined = -1,

//	_RootUi = 0,

//	Background = 1, // 가장 바닥에 깔리는 이미지. (전투배경, 씬배경 이미지 등)
//	BackgroundFx = 100, // Background용 효과

//	BattleNameplate = 150, //HP바 등
//	CombatPopup = 200, // 데미지 폰트 등

//	BalloonTalk = 250, // 캐릭터들의 풍선말
//	ContentUiBgFx = 290,
//	ContentUi = 300, // 캐릭터목록, 스테이지 선택
//	ContentUiFx = 400,

//	Unused0 = 450,			

//	ContentUiFgFx2 = 500,

//	MainframeUiBgFx = 550,

//	MainframeUi = 600,		// 메인메뉴 버튼, 스테이터스 바

//	MainframeUiFx = 700,

//	FullScreenTouchBox = 999,// 팝업 이하의 모든 레이어를 차단하는 터치박스 용

//	PopupUi = 1000,			// 팝업 UI (메시지박스 제외)

//	PopupUiFx = 1900,			// 팝업 UI에서 사용할 효과용도

//	MsgBoxUi = 2000,			// 게임 메시지 박스

//	SystemMsgBoxUi = 3000,// 시스템 메시지 박스(시스템 오류 등)

//	// SFX편집용
//	SfxEditMode = 4000,

//	_LastValue = SfxEditMode
//}
#endregion // GuiLayer


#region SceneId
public enum SceneId
{
	//{{ 값을 바꾸면 안됨
	None = 0,
    EmptyScene = 1,
    TitleScene = 2,
    LobbyScene = 4,
	RoomScene = 5,
	//}}

	SkillTestScene = 1000,
}
#endregion

public class SceneNames
{
	public const string EmptyScene = @"EmptyScene";
	public const string Title = @"TitleScene";
	public const string Lobby = @"LobbyScene";
	public const string Room = @"Room";
	
}

public static class SceneMainUiIds
{
	public struct Pair
	{
		public UiId uiId;
		public SceneId sceneId;
		public Pair(UiId uiId, SceneId sceneId) { this.uiId = uiId; this.sceneId = sceneId; }
	}

	public static Pair[] values = new Pair[]
	{
		new Pair(UiId.TitleMainUi, SceneId.TitleScene),
		new Pair(UiId.LobbyMainUi, SceneId.LobbyScene),
	};

	public static bool IsSceneMainUi(UiId uiId)
	{
		SceneId sceneId = FindSceneIdBoundUiId(uiId);
		return sceneId != SceneId.None;
	}
	public static SceneId FindSceneIdBoundUiId(UiId uiId)
	{
		int idx = values.FindIndex(i => i.uiId == uiId);
		if (idx == -1)
			return SceneId.None;
		return values[idx].sceneId;
	}
}


public enum WorldCameraOwnerType
{
	None,
	EntranceAnim,
	CharacterView,
}
public static class WorldCameraUtil
{
	public static WorldCameraOwnerType ownerType;
}

public enum UiState
{
	None,
	PrepareLoad,
	Inited,
	WillDestroy,
}

[Flags]
public enum MsgBoxType
{
	Ok = 1<<1,
	OkCancel = 1<<2,
	YesNo = 1<<3,
	Bt1Bt2 = 1<<4,

	LeftAlign = 1<<5,
	IgnoreEscapeKey = 1<<6, // 네트웍재시도 메시지창은 EscapeKey에 의해 게임이 종료되버리면 안되므로 이 옵션으로 EscapeKey를 막아야 한다.
	CloseButton = 1<<7, // 타이틀바의 Close버튼을 보여준다.
}

public class ButtonId
{
	public const string OK = @"Ok";
	public const string Cancel = @"Cancel";
	public const string Close = @"Close";
	//public const string Yes = @"Yes";
	//public const string No = @"No";
}

public enum UiCtrlType
{
	Main,
	Popup,
	Child,
}

public enum UiPush
{
	None,
	Push, // MainUi 및 Popup Ui를 Push시킨다.
	PushAll, // 모든 ui를 Push시킨다.(Dashboard, BottomUi 등)
	//PopLastPushed,
}

public class UiParam
{
	public Action<UiCtrl> onLoadCompleted; // Load완료 후 호출되는 콜백
	public bool dontCloseOnSceneChange;
	public UiParam()
	{
	}
	public UiParam(Action<UiCtrl> onLoadCompleted)
	{
		this.onLoadCompleted = onLoadCompleted;
	}
}

public class UiResult
{
	public static int n = 10;
	public string btId;
	public UiCtrl uiCtrl = null;
	public UiResult()
	{
	}
	public UiResult(string btId)
	{
		this.btId = btId;
	}
}

public delegate void UiCallbackType<R>(R result);
//public delegate void UiCallbackTypeWithR<R>(R result) where R : UiResult;

public enum RoomCameraViewMode
{
	Normal, // 일반모드. 관전용 뷰. 캐릭터 컨트롤 불가.
	Control, // 컨트롤모드. 탑뷰. 캐릭터 컨트롤 가능.
	Side, // 관전용 뷰. 캐릭터 컨트롤 불가.
	Tactic, // 전술퍼즈 모드 뷰
	_NumOfTypes,
}

public static class RoomCameraViewModeNameSp
{
	//public static string[] values = new string[] { "Battle_ButtonFace_View_Nor", "Battle_ButtonFace_View_Con", "Battle_ButtonFace_View_Tps", };
	public static string[] values = new string[] { @"Battle_Button_Control_Off", @"Battle_Button_Control_On", };
}


[System.Serializable]
public class AmbientSetting
{
	public AmbientMode ambientMode;
	public Color ambientLight;
	public Color ambientEquatorColor;
	public Color ambientGroundColor;
	public float ambientIntensity;
	public bool fog;

	public void CopyFromRenderSettings()
	{
		ambientMode = RenderSettings.ambientMode;
		ambientLight = RenderSettings.ambientLight;
		ambientEquatorColor = RenderSettings.ambientEquatorColor;
		ambientGroundColor = RenderSettings.ambientGroundColor;
		ambientIntensity = RenderSettings.ambientIntensity;
		fog = RenderSettings.fog;
	}

	public void PasteToRenderSettings()
	{
		RenderSettings.ambientMode = ambientMode;
		RenderSettings.ambientLight = ambientLight;
		RenderSettings.ambientEquatorColor = ambientEquatorColor;
		RenderSettings.ambientGroundColor = ambientGroundColor;
		RenderSettings.ambientIntensity = ambientIntensity;
		RenderSettings.fog = fog;
	}
}

public enum CommonScrollViewFactorType
{
	None,
	Setting1,
}

public enum EditorFrameRateType
{
	Rate60, // 60Frame, vSync
	DependOnClientConfig, // 클라이언트 세팅대로
	Unlimit, // 제한없음
}


///// <summary>
/////  Loading 도움말이 나오는 조건
/////  ( 0 공용, 1 영지, 2 전투공용, 3 탐험전투, 4 정복전)
///// </summary>
//public enum LoadingType
//{
//	None = 0,
//	Territory = 1,
//	Battle = 2,
//	Explore = 3,
//	Conquest, 
//}

//public class ActorDialogManager
//{
//	//State _state = State.None;
//	BossTalkUiCtrl _bossTalkUi = null;
//	//UIPanel _mainUiPanel;

//	string _title;
//	string _dialogText;
//	float _typewriteTimeFactor;
//	float _waitTime;
//	CallbackType _onEnd;
//	bool _hasNextTalk;
//	bool _waitNextTalk;

//	HideCapableUI _listener;
//	public void Init(HideCapableUI l)
//	{
//		_listener = l;
//	}
//	/// <summary>
//	/// 
//	/// </summary>
//	/// <param name="title"></param>
//	/// <param name="text"></param>
//	/// <param name="waitTime">대사출력 완료후 대기시간. 0인 경우 무한 대기한다.</param>
//	/// <param name="typewriteTimeFactor">타이핑애니메이션의 한 문자출력당 시간.</param>
//	/// <param name="hasNextTalk">다음 대화가 있는지 여부. true인 경우 대화마감 처리(UI닫기)를 하지 않는다.</param>
//	/// <param name="onEnd">대화출력후 호출 콜백</param>
//	public void StartTalk(string title, string text, float waitTime, float typewriteTimeFactor, bool hasNextTalk, CallbackType onEnd)
//	{
//		_title = title;
//		_dialogText = text;
//		_typewriteTimeFactor = typewriteTimeFactor;
//		_waitTime = waitTime;
//		_onEnd = onEnd;

//		_waitNextTalk = _hasNextTalk;
//		_hasNextTalk = hasNextTalk;

//		if(_listener != null)
//			_listener.ShowHideUI(false);

//		if (!_waitNextTalk)
//			_bossTalkUi = GuiManager.Instance.LoadStaticUi(UiId.BossTalkUi) as BossTalkUiCtrl;

//		_bossTalkUi.SetText(_title, _dialogText, _typewriteTimeFactor, _waitTime, delegate(bool bySkip)
//		{
//			if (!_hasNextTalk)
//				_bossTalkUi.Close();

//			_onEnd();

//			if (!_hasNextTalk)
//			{
//				if (_listener != null)
//					_listener.ShowHideUI(true);
//			}
//		});
//	}
//}


[System.Serializable]
public class ButtonAccelInfo
{
	[Header("이전 Phase로부터 넘어오는데 걸리는 시간")]
	public float phaseTime;
	[Header("현재 Phase에서 Pressing이벤트 호출간격")]
	public float loopTime;
	[Header("대상 포인트를 증가시키는 배수 힌트")]
	public int inc;
}

public enum UserInputLockReason
{
	SceneLoading = 0,
	Request = 1,
	Broker = 2,
	Contents = 3,
	NumOfTypes,
}


//// 캐릭터 머터리얼 백업.
//// 어떤 특수 효과에 의해 캐릭터 렌더링 머터리얼을 백업 및 복원해야 할 필요성이 있는 경우 사용.
//public class CharacterMaterialBackup
//{
//	Dictionary<Renderer, Material> _materialDic = new Dictionary<Renderer, Material>();

//	public void Backup(Renderer[] renderers)
//	{
//		_materialDic.Clear();
//		foreach (Renderer r in renderers)
//		{
//			if (r == null)
//				continue;
//			if (r is ParticleSystemRenderer)
//				continue;
//			_materialDic[r] = r.material;
//		}
//	}
//	public void Restore(Renderer[] renderers)
//	{
//		foreach (Renderer r in renderers)
//		{
//			if (r == null)
//				continue;
//			if (r is ParticleSystemRenderer)
//				continue;
//			r.material = _materialDic[r];
//		}
//	}
//}

//// CC에 의한 Shader변경이 필요한 경우 Shader 풀링.
//public static class CCShaderPool
//{
//	static Shader[] _shaders = new Shader[(int)CCShaderType.NumOfTypes];
//	public static Shader GetObj(CCShaderType type)
//	{
//		if (_shaders[(int)type] == null)
//		{
//			switch (type)
//			{
//				case CCShaderType.Default:
//					_shaders[(int)type] = Shader.Find("FR Model/CH_MatCap_Diffuse_Rim");
//					break;
//				case CCShaderType.Petrified:
//					_shaders[(int)type] = Shader.Find("FR Model/FR Model - CH_Petrification");
//					break;
//			}
//		}
//		return _shaders[(int)type];
//	}
//}

