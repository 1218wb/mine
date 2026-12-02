using UnityEngine;
using System.Collections;

public enum UiId
{
	//{{ 고정된 Id 영역(값을 바꾸지 마세요. 튜토리얼에서 사용)
	Invalid = -1,
	RootUi = 0,
	TitleMainUi = 1,
    LobbyMainUi = 3,
	RoomMainUi = 4,
    //}}

    _EndOfStaticUiId_ = 1000,
    DashboardUi,
    MsgBoxUi,
    SystemMsgBoxUi,
	LoadingUi,
	LoadingHeroUi,
	WaitingUi,
	ConnectingUi,
	FpsHudUi,
    InstantMsgUi,
	ExceptionMsgBoxUi,

	CardDeckPopupUi,
	HandPresetEditPopupUi,
	HandPresetSelectPopupUi,
	DevRoomMainUi,
	ChatInputUi,
	ShopPopupUi,
	BuyInPopupUi,
	LevelUpAnimUi,
	UserInfoPopupUi,
	UserInfoRoomPopupUi,
	AvartarListPopupUi,
	NationalFlagListPopupUi,
	FriendsPopupUi,
	MailBoxPopupUi,
	HandRankPopupUi,
	BettingSliderUi,
	CollectPopupUi,
	FriendsCollectPopupUi,
	LeagueResultPopupUi,
	SettingsPopupUi,
	GoshopConfirmBoxUi,
	MaintenanceMsgBoxUi,
	PurchasePopupUi,
	DevOptionMainUi,
	TickerMsgUi,
	LanguageSelectionPopupUi,
}

