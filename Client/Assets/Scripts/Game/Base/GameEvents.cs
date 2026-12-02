using UnityEngine;
using System.Collections;
using Protocol.Entities;
using System.Collections.Generic;

[System.Flags]
public enum PlayerModFlags
{
	Lv = 1<<0,
	Portrait = 1<<1,
	FreeGiftTime = 1<<2,
	All = Flags32.All,
}

public class GameEvents
{
    public static bool showLog = true;

    public delegate void OnSceneWillChange();
    public static OnSceneWillChange onSceneWillChange = delegate() { if (showLog) FrDebug.Log("GameEvents - onSceneWillChange"); };
    //public delegate void OnReconnected();
    //public static OnReconnected onReconnected = delegate() { if (showLog) FrDebug.Log("GameEvents - onReconnected"); };

    public delegate void OnLanguageChanged();
    public static OnLanguageChanged onLanguageChanged = delegate() { if (showLog) FrDebug.Log("GameEvents - OnLanguageChanged"); };

    // Application이 Pause상태에서 풀림
    public static CallbackType onApplicationResumed = delegate() { if (showLog) FrDebug.Log("GameEvents - onApplicationResumed"); };
    public static CallbackType onApplicationPaused = delegate() { if (showLog) FrDebug.Log("GameEvents - onApplicationPaused"); };

    // [에디터전용] Play모드로 진입하기 직전에 호출
    public static CallbackType onEditorAboutToStart = delegate() { };

    // [에디터전용] 퍼즈버튼을 풀때 호출(Play모드 진입시엔 호출안됨)
    public static CallbackType onEditorResumed = delegate () { };

    // [에디터전용] 에러 또는 직접 퍼즈시키는 경우
    public static CallbackType onEditorPaused = delegate () { };

    // 부하를 줄이기 위한 '게으른' 업데이트
    public delegate void OnLazyUpdateCb(LazyUpdateType type);
	public static OnLazyUpdateCb OnLazyUpdate = delegate(LazyUpdateType type) { };

	public delegate void OnShowHideUI(bool show);
	public static OnShowHideUI onShowHideUI = delegate(bool show) { };

	public delegate void OnUiEnabled(UiCtrl uiCtrl, bool enabled);
	public static OnUiEnabled onUiEnabled = delegate(UiCtrl uiCtrl, bool enabled) { };

	public delegate void OnUiStateChanged(UiCtrl uiCtrl, UiState newState);
	public static OnUiStateChanged onUiStateChanged = delegate(UiCtrl uiCtrl, UiState newState) { };
	
	public delegate void OnGameOptionModified();
	public static OnGameOptionModified onGameOptionModified = delegate() { };

	public static CallbackType onContentResetTime = delegate() { };
	public static CallbackType onAttentionResetTime = delegate () { };

	public static CallbackType onUnityPurchasingInitialized = delegate () { };

	public static CallbackType OnDevOptionChanged = delegate () { };

	// Player 변경됨
	public delegate void OnPlayerModifiedCb(PlayerModFlags modFlags);
	public static OnPlayerModifiedCb OnPlayerModified = delegate(PlayerModFlags modFlags) { if (showLog) FrDebug.Log("GameEvent - onPlayerModified"); };

	// Lv 변경됨
	public delegate void OnLevelModifiedCb();
	public static OnLevelModifiedCb OnLevelModified = delegate () { if (showLog) FrDebug.Log("GameEvent - onLevelModified"); };

	// League 변경됨
	public delegate void OnLeagueModifiedCb();
	public static OnLeagueModifiedCb OnLeagueModified = delegate() { if (showLog) FrDebug.Log("GameEvent - onLeagueModified"); };

	// FriendsStatus 변경됨
	public delegate void OnFriendsModifiedCb();
	public static OnFriendsModifiedCb OnFriendsModified = delegate () { if (showLog) FrDebug.Log("GameEvent - OnFriendsModified"); };

	// MailStatus 변경됨
	public delegate void OnMailsModifiedCb();
	public static OnMailsModifiedCb OnMailsModified = delegate () { if (showLog) FrDebug.Log("GameEvent - OnMailsModified"); };

	public static List<LeagueResult> LeagueResults = new List<LeagueResult>();

	// LeagueResult 변경됨
	public delegate void OnLeagueResultCb();
	public static OnLeagueResultCb OnLeagueResult = delegate () { if (showLog) FrDebug.Log("GameEvent - OnLeagueResult"); };

	// TickerMessage 활성화 여부 변경됨
	public delegate void OnTickerModifiedCb();
	public static OnTickerModifiedCb OnTickerModified = delegate () { if (showLog) FrDebug.Log("GameEvent - OnTickerModified"); };

	public delegate void OnEventsModifiedCb();
	public static OnEventsModifiedCb OnEventsModified = delegate () { if (showLog) FrDebug.Log("GameEvent - OnEventsModified"); };
}