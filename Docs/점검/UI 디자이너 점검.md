---
title: UI 디자이너 점검
tags: [점검, UI, 아트]
created: 2026-12-05
기준: Holdem_Project_wt_unity6\Client (Unity 6000.3.28f1, NGUI)
방식: 프리팹·이미지 정적 점검 (Unity 실행 안 함, 터치 크기 pt는 근사)
---

# UI 디자이너 점검 (정적)

> [!summary] 요약
> 녹색 펠트·금색 톤의 포커 기본 틀은 잡혀 있다. 출시 전에 반드시 고칠 것: 금액 표기 버그, 상점 치트 버튼 노출, 타이틀 오타·브랜드명 불일치, 세이프에어리어·터치 영역 부족, 아랍어 미지원. 그 위에 이전 RPG 프로젝트 잔재 에셋 때문에 스타일이 섞여 있다.
> 실제 화면 확인은 [[AD 폴리싱 점검]] 참고. 1~3번과 일부는 [[A묶음 변경 내역]]에서 이미 고침.

## 현재 비주얼 스타일

2010년대 소셜 카지노 계열의 스큐어모픽 스타일. 짙은 녹색·청록 펠트, 갈색 가죽과 금색 테두리, 광택 강한 사탕색 버튼(초록·주황·파랑·빨강, 사다리꼴·캡슐형).
- 타이틀: 3D 렌더 금색 트로피·칩·카드 + 녹색 보케(`GUI/Texture/Intro_Image.png`)
- 테이블: 8종 테마, 금색 필리그리형과 단순 목재형 혼재
- 아바타: 플랫 벡터. 트로피·타이틀은 3D 렌더라 그림체가 다름
- 폰트: SourceHanSans Medium 하나(NGUI 동적 폰트)
- 이질 에셋: `CoreUiAtlas`의 판타지 RPG 프레임·"Combo" 아이콘, `UiAtlas_Old`의 청록 게이지·흰 소용돌이 장식

## 화면·팝업 목록

UI Root는 런타임 생성(`MainframeUtil.cs`, ConstrainedOnMobiles, 1280x720). 씬 3개(Title, Lobby, Room)에는 SceneConfig만 있고 UI는 동적 로드.
- **타이틀**: 로고, 게스트/Google/Facebook 로그인, 개발자 로그인·서버 주소(개발자 옵션), 저작권, 빌드 정보
- **로비**: 스테이지 목록, 리그·랭킹 보드, 보너스 수령, 광고 보상, 메인 메뉴(상점/설정/고객지원/평가/초대)
  - 팝업: BuyIn, Collect, LeagueResult, Settings(+언어 선택), UserInfo, AvartarList, NationalFlagList, Friends(+FriendsCollect), MailBox, Shop(+Purchase), GoshopConfirm
- **룸**: 테이블, 커뮤니티 카드, 팟, 플레이어 좌석(타이머 링, 마지막 액션, 족보), 액션 버튼(폴드/체크·콜/벳·레이즈, 2x/4x/올인), 예약 버튼, 베팅 슬라이더, 채팅, 메인 메뉴(상점/족보/새 테이블/로비), 연습 모드, 리그 랭킹, 승자 연출, 레벨업
  - 팝업: HandRankPopup, UserInfoRoomPopup, LevelUpAnim, ShowHands
- **시스템**: Loading, Connecting, Waiting, MsgBox, SysMsgBox, InstantMsg, ExceptionMsgBox, MaintenanceMsgBox, InputBox, TickerMsg
- **개발용**: DevOption, DevRoomMainUi, CardDeckPopup, HandPreset 3종, FpsHud

## 발견 항목

| # | 심각도 | 항목 | 경로 | 사용자 영향 | 개선 | 양 | 상태 |
|---|---|---|---|---|---|---|---|
| 1 | 상 | 금액 축약 버그(1,050 → "1.5K") | `Scripts/Game/Util/I18N.cs` | 잘못된 금액으로 레이즈·구매 | 단일 포맷 함수, 테스트 | S | **A묶음 완료** |
| 2 | 상 | 상점 치트 구매·에러 테스트 UI 노출 | `Resources/GUI/Shop/ShopPopupUi.prefab`, `ShopPopupUi.cs:45-55, 74-78, 105` | 디버그 UI 노출, 무료 구매 가능성 | 개발자 옵션으로 숨김, 서버 검증 | S | **A묶음 완료**(서버 검증은 남음) |
| 3 | 상 | 타이틀 오타·브랜드명 불일치 | `UiLocal_en.json.txt`("GOLDEN POCKER"), 저작권 BOLDCON/INDIFLAG, companyName RedPinGames, 칩 이미지 "GOLDEN POKER ARENA", "Title" 대소문자 키, 한국어 "챔피언 쉽" | 첫 화면 신뢰도, 법적 표기 불일치 | 브랜드 확정 후 일괄 정리(결정 필요) | S/M | **오타만 A묶음 완료** |
| 4 | 상 | 아랍어 언어는 있으나 렌더링 대비 없음 | `FrameworkCommon.cs`, `FrUtil.cs:1170-1185`, `LocalizeCDB.cs:40`, 폰트 폴백 없음 | 글자 끊김·순서 뒤집힘(높은 확률) | 출시 언어에서 빼거나 셰이핑·폰트 대응 | L | |
| 5 | 상 | 세이프에어리어 미처리 | `androidRenderOutsideSafeArea: 1`, `Screen.safeArea` 사용 없음, 룸 `TopLeft Anchor`·`[BottomRight Anchor]`, 로비 `TopRightAnchor`·`BottomAnchor` | 노치 기기에서 메뉴 가림 | 세이프에어리어 컴포넌트 | M | |
| 6 | 상 | 터치 영역 부족(44pt 미달) | 룸 콜라이더 66개 중 53개가 80unit 미만. 액션 버튼 150x50(약 27pt), 2x/4x/올인 130x50, 연습 모드 148x38, 슬라이더 +/− 60x80, MsgBox 버튼 160x50, Close 46x46, 설정 버튼 110x40 등 | 핵심 액션 오입력, 특히 폴드 | 콜라이더 최소 80unit, 액션 버튼 시각 크기 확대 | M | |
| 7 | 중 | 핵심 정보 글자 작음 | `RoomMainUi.prefab`: PlayerName·LastAction·HandRankName·딜러 "D" 18unit | 소형 폰 가독성 | 본문 24, 보조 20unit 최소 | M | |
| 8 | 중 | 정적 텍스트가 번역 안 되게 저장 | Friends/Mail/LevelUp/Title/Settings/LeagueResult 프리팹 `mLocalizeOp: 3` | 한국어에 영어 혼재 | ByLocalizationKey로 일괄 | S~M | |
| 9 | 중 | 비주얼 스타일 혼재 | `CoreUiAtlas`, `UiAtlas_Old`, `Timer_1.png` | 화면마다 다른 게임처럼 보임 | 금·녹 한 세트로 통일, 아트 가이드 | M~L | |
| 10 | 중 | 와이드·태블릿 배경 빔·흐림 | `TitleMainUi.prefab` BG 1282x720, `ResolutionSettings.prefab`, `Intro_Image` maxTextureSize 1024 | 좌우·상하 빈 영역(추정), 흐림(확인) | cover 스케일, 2048 임포트 | S | |
| 11 | 중 | 앱 아이콘 임시 | `NonBundle/AppIcons/AppIcon.png` 128px, 포커 무관 인물 | 스토어 1024px 필요 | 브랜드 아이콘 제작·전 사이즈 등록 | S/M | |
| 12 | 중 | 빈 목록 상태 UI 없음 | `Friends/*.cs`, `Mail/*.cs` | 빈 화면이 오류처럼 보임 | 안내 문구·CTA | S | |
| 13 | 중 | 네트워크 오류 처리 거침 | `Scripts/Network/NetUtil.cs:136-205` | 자동 재시도 주석 처리, 내부 cmd·code 노출 | 1~2회 자동 재시도, 오류 코드만, 재연결 오버레이 | M | |
| 14 | 중 | 눌림·비활성 구분 안 됨 | `UISmartButton.cs`, `ViewSettings.prefab` | 비활성과 눌림이 같은 회색, 예약 버튼 적록 색각 의존 | 상태별 표현 분리, 선택은 체크·테두리 | S~M | |
| 15 | 중 | 금액 표기 불일치 | `I18N.cs`, `ShopItemEntryUi.cs`, `RankingBoardUi.cs` | 가상 칩에 "$"(심사 오해 소지 추정), 상점 기본/보너스 불일치, B/G 혼재, 로캘 소수점 | 칩 아이콘+숫자 단일 포맷(결정 필요) | S | 로캘 소수점은 A묶음에서 일부 처리 |
| 16 | 중 | 턴 타이머 직관성 부족 | `RoomPlayerUi.cs:641-645` | 남은 시간 인지 어려움 | 마지막 5초 빨강·맥동·틱 | S | |
| 17 | 하 | 아바타·타이머 링 저해상도 | `Resources/Images/Avartar/*.png` 128px, `Timer_1.png` 128px | 고밀도 화면 흐림 | 256px | S | |
| 18 | 하 | 미사용·저작권 위험 리소스 빌드 포함 | `Resources/Images/Avartar_Ai/*`(실사 인물·로고 유사), `RoomBackground.jpg`, `Lobby_BG.png` | 빌드 포함, 권리 위험 | 삭제 또는 Resources 밖(승인 필요) | S | |
| 19 | 하 | 아틀라스 낭비 | `UiAtlas`, `UiAtlas_Table`, `UiGlowAtlas`, `UiAtlas_Old` | 메모리 | TA 재패킹·압축 | M | |
| 20 | 하 | 프리팹 임시 텍스트 | `MsgBoxUi`, Friends·Mail·UserInfo("Hanriza"), `RankingEntryUi`("YOUYOUYOUYOU"), `LobbyMainUi` | 한 프레임 노출 가능(추정) | 빈 문자열 | S | |
| 21 | 하 | 무료 체크 가능할 때 폴드 확인 없음 | `RoomMainUi.cs:1905-1912` | 오입력 | 확인 또는 체크 권유 | S | |
| 22 | 하 | 카드 하이라이트·로딩 스프라이트가 RPG 잔재 | `CardUi.prefab`(`SpecialDungeon_Img_Select`), LoadingUi(`Home_WarEvent_Image`) | 아틀라스 정리 시 의존성 | 9번과 함께 교체 | S | |

## 개선 제안 (우선순위순)

1. 금액 포맷 수정·통일(1·15) — 1번 완료
2. 상점 치트·에러 테스트 숨김과 서버 검증(2) — 숨김 완료
3. 브랜드 표기 확정 후 오타·저작권·칩 이미지·앱 아이콘 일괄(3·11) — 오타 완료
4. 액션·팝업·닫기 버튼 콜라이더 확대, 폴드 확인(6·21)
5. 세이프에어리어(5)
6. 아랍어 범위 결정(4)
7. 룸 핵심 라벨 확대, 타이머 임박 연출(7·16)
8. 버튼 상태 정의(14)
9. 빈 상태·네트워크 끊김 UI(12·13)
10. 비주얼 통일: RPG 잔재 제거, 버튼·팝업·로딩 한 세트, 배경 cover, 로컬라이즈 설정 정리(8·9·10)

## 결정 필요

- 브랜드 표기: 회사명(RedPinGames / BOLDCON / INDIFLAG), 게임명(Golden Poker / Golden Poker Arena)
- 아랍어 출시 언어 포함 여부
- 금액 표기 `$` 유지 여부

## 확인하지 못한 것

- 실제 렌더링 전체(레터박스 등 YAML 수치 추정)
- 상위 Pivot 스케일까지 포함한 실제 터치 크기
- Never 라벨을 스크립트가 덮어쓰는지
- 아랍어 OS 폰트 폴백 동작
- 플랫폼별 아이콘 슬롯
- 사운드·햅틱 느낌, 소셜 로그인 버튼 가이드 준수
- 직접 본 이미지는 약 30개, 나머지 약 1,100개는 이름·해상도로 판단

## 관련 문서

- [[AD 폴리싱 점검]] · [[TA 점검]] · [[A묶음 변경 내역]] · [[폴리싱 전체 목록]]
