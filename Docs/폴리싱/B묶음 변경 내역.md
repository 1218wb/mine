---
title: B묶음 폴리싱 변경 내역
tags: [폴리싱, 변경내역, 컨펌대기]
created: 2026-12-05
작업 위치: D:\00_Bummy_Work\Holdem_Project_polish (사본)
상태: 컨펌 대기 (원본 master 미반영)
---

# B묶음 폴리싱 변경 내역

[[폴리싱 전체 목록]]의 분야별 항목을 사본에서 고친 결과. 기획 결정이 필요한 항목(`$` 표기, 브랜드, 화려함, 레이크, 타임뱅크, 신규 착석 블라인드)과 프로토콜 변경이 필요한 항목은 제외했다.

## 검증 요약

| 분야 | 변경 파일 | 검증 |
|---|---|---|
| 클라이언트 개발자 | 스크립트 8개 | Play2 Unity 컴파일 오류 0 |
| UI 디자이너 | 프리팹 16개 + 스크립트 1개 | 컴파일 오류 0, 룸 화면 확인(글씨 확대·테이블 이름 흐림) |
| TA | 임포트 설정 30개 + 품질 설정 1개 | 값 확인. 압축 화질은 재임포트 후 화면 확인 필요 |
| 서버 보안 | 27개(새 파일 1개 포함) | 솔루션 빌드 오류 0(경고는 수정 전과 같은 7종) |
| 서버 규칙 | 13개 | 솔루션 빌드 오류 0, 엔진·룸 하네스로 수정 전/후 시나리오 비교 |
| 통합 | 반환금 콜백 연결(코디네이터) | 솔루션 최종 빌드 종료 코드 0. 사본 서버를 포트 5884로 띄워 Play2로 로그인·룸 입장·연습 모드 진행 확인 |

> [!note] 캡처 알파 착시 확인
> UI 담당이 "점검 캡처 PNG에 알파가 남아 팝업이 실제보다 비쳐 보였을 수 있다"고 지적했다. 모니터 화면을 그대로 캡처해 다시 비교한 결과, A묶음 설정 팝업 수정(0.44→0.95) 전에는 실제 화면에서도 "Recommend!", "Stakes $100/$200"이 비쳤다. A묶음 수정은 유효하다.

---

## 1. 클라이언트 개발자

| ID | 항목 | 기존 | 변경 | 파일 |
|---|---|---|---|---|
| C1 | 관전·대기 중 승자 연출 예외 | 내 JudgeInfo가 없으면 `(long)null`에서 예외 → 연출 전체 중단, 라이브에서도 스택트레이스 팝업 | `?.WinMoney ?? 0`, Tracking은 참여 중일 때만 | `RoomMainUi.cs:925-939` |
| C2 | 검증용 예외 3곳 | 족보 점수가 조금만 달라도 라이브에서 예외 팝업, 쇼다운 중단 | 개발 단계(ServiceStage < Submission 또는 DevOption)는 기존처럼 예외, 라이브는 경고 로그 후 진행. 판정·정렬은 서버 값 | `RoomMainUi.cs:902-912, 992-994, 1283-1289, 2649-2665` |
| C3 | 승자 연출 시간 | 팟 대기 0.5초 + 승자당 3.0초 고정 → 서버보다 약 0.49초 길어 마지막 연출이 매번 잘림 | 승자당 시간 = (승자수×3.01 − 0.7) ÷ 승자수, 상한 3초. 1명 2.31초, 2명 2.66초, 5명 2.87초 | `GameConst.cs:20-47`, `RoomMainUi.cs:972-977, 1027` |
| #7 | 관전 중 연출 강제 종료 | RoomStatus 갱신마다 트윈 강제 완료·코루틴 중단(핸들 미정리) | 배치 기준 자리가 실제로 바뀐 경우만 정리, 핸들 null, 승자 파티클·프레임 정리. 첫 빈자리가 아닌 자리에 앉으면 재배치 안 되던 기존 버그도 수정 | `RoomMainUi.cs:115-116, 1171-1173, 2908-2933` |
| #9 | 카드 사운드 | 즉시 재생, 플랍 3장이 중복 필터에 걸려 한 번만 울림 | 착지 시점(delay + 낙하 시간)에 재생, 카드별 dupHint로 3번 | `CommunityCardsController.cs:81-91` |
| #12 | 초상화 캐시 | 중복 키 예외, 해제 시 텍스처 미파괴, 해제 후 늦은 응답이 다시 캐시 | 인덱서·`putToCache`, 소유 텍스처 추적 후 Destroy, 진행 중 요청 취소, 파괴 전 기본 초상화 알림 | `PortraitTextureCache.cs`, `RoomMainUi.cs:519` |
| #15 | KeepAlive setter | `enabled`(MonoBehaviour 속성)를 봄 | `value` 기준. IOControl은 모바일 미지원 위험으로 되살리지 않음(주석) | `NetworkManager.cs:595-599`, `NetworkManager_Tcp.cs:118-126` |
| #16 | 릴리스 로그 | 패킷·핸드 진행마다 Debug.Log(내 홀카드 포함) | 라이브 모드에서 출력 안 함 | `NetworkManager_Tcp.cs`, `..._Defragment.cs`, `RoomMainUi.cs` 여러 곳 |
| #17 | 금액 애니메이션 | float 캐스팅으로 약 1,677만 초과 반올림 | double | `RoomMainUi.cs:2550, 2561` |
| #19 | 말풍선 겹침 | 연달아 말하면 앞 코루틴이 새 말풍선을 끔 | 말풍선마다 숨김 코루틴 하나 | `RoomMainUi.cs:1569-1646` |
| #20 | 연출 랜덤 시드 | `DateTime.Today.Millisecond`(항상 0) | `DateTime.Now.Ticks` | `MainFrame.cs:472-473` |
| #5 | 재접속 후 내 턴 | 타이머·자동 체크/폴드·턴 사운드 미복구 | 상태 변수 초기화, HandAction 복구(턴 연출·버튼·턴 사운드), StartBuffer/WinnerShow 상태 설정 | `RoomMainUi.cs:381-384, 454-477` |

설계만 한 것: #4 재접속 시 요청 폐기 범위 한정, #6 백그라운드 복귀 재동기화.
발견했지만 그대로 둔 기존 버그: `initByRoomStatus`의 `onEnterWaitBuyIn(true)`가 StartCoroutine 없이 호출돼 실행되지 않음.

## 2. UI 디자이너

`arc`는 NGUI의 autoResizeBoxCollider(1이면 콜라이더가 그래픽 크기로 되돌아감). 콜라이더를 키운 위젯은 0으로 바꿈. **그래픽 크기는 바꾸지 않았다.**

| ID | 항목 | 기존 | 변경 | 오브젝트 |
|---|---|---|---|---|
| B1 | 액션 버튼 콜라이더 | 150x50 | 150x80(아래로) | RoomMainUi `Action_Bt/{Fold,Call,Raise}/Button` |
| B1 | 예약 버튼 콜라이더 | 150x50 | 150x80 | `Action_Reserve_Bt/{Fold,Call,Raise}/Button` |
| B1 | 2x/4x/올인 | 130x50 | 130x55(간격상 최대) | `Raise_sub/*` (액션·예약 모두) |
| B1 | 연습 모드 버튼 | 148x38 | 148x80 | `PracticeButtonPanel/*` |
| B1 | SHOW CARDS 버튼 | 140x70 | 140x80 | `MyRoomPlayerUi/ShowHands_Button/Button` |
| B1 | 메뉴·채팅 열기 | 80x70 | 80x80 | `TopLeft Anchor/*` |
| B1 | 베팅 슬라이더 +/− | 60x80 | 80x80 | BettingSliderUi `Slider/Thumb/*` |
| B1 | MsgBox OK/Cancel | 160x50 | 160x80 | MsgBoxUi `Button_Pivot/*` |
| B1 | MsgBox Close | 46x46 | 80x80 | MsgBoxUi `BackFrame/CloseBt` |
| B1 | SysMsgBox 버튼 | 200x50 | 200x80 | SysMsgBoxUi `Layout/*` |
| B1 | 설정 Close | 50x50 | 80x80 | SettingsPopupUi `Popup_Frame/CloseBt` |
| B1 | 설정 LogOut/Change/CS코드 | 110x40 | 110x58 / 60 / 52 | SettingsPopupUi `List/*` |
| B1 | 설정 토글 7개 | 65x32 | 65x54 | SettingsPopupUi `Pivot_1/*`, `Push/Pivot_2/*` |
| B1 | 바이인 PLAY | 240x60 | 240x80 | BuyInPopupUi `Play_Button/OkBt` |
| B6 | 좌석 이름 | 18, 넘치면 늘어남 | 22, 한 줄 축소(136폭) | RoomMainUi `RoomPlayerUi_*/PlayerName` |
| B6 | 직전 액션 | 18 / 배경 25 | 22 / 배경 28 | `*/LastAction`, `*/LastAction/Back` |
| B6 | 족보 이름 | 18 | 22 | WinnerFrame·MyHandRankName·ShowHands |
| B6 | 딜러 "D" | 글자 18 / 원 24 | 글자 24 / 원 32 | `*/Bet_Chip/DealerIcon` |
| B5 | 턴 타이머 | fillAmount만 갱신 | 남은 약 3초부터 빨강 맥동 + 스케일 맥동(최대 1.06배) | `RoomPlayerUi.cs` SetTimer·updateTimerWarning |
| B9 | 펠트 테이블 이름 | 검정 알파 0.4 | 0.25 | `Table0N/StageTitle{1,2}` 16개 |
| B10 | 상점 가격 글씨 | 진녹 | 흰색 + 진녹 외곽선 | ShopItemEntryUi `PurchaseBt/Label` |
| #20 | 임시 텍스트 12곳 | "Hanriza", "YOUYOUYOU" 등 | 빈 문자열 | 친구·메일·설정·유저정보·랭킹·로비·MsgBox |

### 추가: 로비 상점 버튼 반짝이 마스크 (사용자 요청)

| 항목 | 기존 | 변경 | 파일 |
|---|---|---|---|
| 반짝이 마스크 | COLLECT 버튼용 마스크(`LightSweepTest_Mask`, 347×69 사다리꼴)를 250×65로 줄여 재사용 → 비스듬한 변의 기울기가 9분할 버튼과 달라 좌우 모서리 밖으로 반짝이가 삐져나오고, 높이가 5 모자람 | 상점 버튼 이미지(`Button_New_Green_Vertical`, 좌우 보더 30)를 표시 크기 250×70으로 9분할한 모양 그대로 만든 전용 마스크(500×140, 원래 마스크와 같은 형식: 불투명·바깥 검정·안쪽 흰색, 상하 뒤집기 설정에 맞춰 이미지도 상하 반전) | 새 파일 `Assets/GUI/Texture/LightSweepTest_Mask_ShopButton.png`(+meta, 임포트 설정은 원래 마스크와 동일: Clamp·밉맵 끔·Android/iOS ASTC 4x4) |
| LightSweep 위젯 | 마스크 `LightSweepTest_Mask`, 250×65 | 마스크 `LightSweepTest_Mask_ShopButton`, 250×70. 상하 뒤집기는 빛 줄기 방향에도 영향을 주므로 원래 값 유지 | `Resources/GUI/Lobby/LobbyMainUi.prefab` `OpenShopBt/LightSweep` (2줄) |

검증: 반짝이 트윈 위치를 고정해 같은 위치에서 수정 전/후 비교. COLLECT 버튼은 그대로.
![[screens/shop_sweep_before_after.png]]

### 추가: 로비 오른쪽 버튼(친구·우편·광고) 리뉴얼 (사용자 요청)

| 항목 | 기존 | 변경 | 파일 |
|---|---|---|---|
| 아이콘 3종 | 금색 단색 엠보싱(`Friends`, `Post`, `MarketingBM`, 92px) | 금테 + 기능별 색 보석(친구 파랑, 우편 주황, 광고 초록) + 흰색 실루엣 아이콘. 184px(2배)로 제작 | 새 스프라이트 `Lobby_Friends_New`, `Lobby_Mail_New`, `Lobby_AdReward_New` |
| 알림 배지 | 금색 접힌 라벨 `Label_Fold` 40×30 | 흰 테두리 빨간 원 `Lobby_Badge_Red` 40×40(두 자리 숫자면 가로로 늘어남) | `LobbyMainUi.prefab` `Icon_List/{Friends,MailBox}/Label/Frame` |
| 광고 보상 배지 | 흰 알약 `circle-64` 64×30, 검은 글자 "$2K" | 금색 배지 `Lobby_Badge_Gold` 80×34, 진한 갈색 글자 "+3K" | `LobbyMainUi.prefab` `Icon_List/Movie/AdRewards`, `LobbyMainUi.cs:55`("$"→"+") |
| UI 아틀라스 | 165 스프라이트, 2048×2048 | 170 스프라이트, NGUI 재배치로 **2048×1024** | `GUI/Atlas/UiAtlas/UiAtlas.png`·`.asset`, 원본 이미지 `AtlasImages/Lobby_*_New.png`, `Lobby_Badge_*.png` |

- 아이콘은 C# 그리기 코드로 만든 1차 아트(생성 코드: 스크래치패드 `icons/IconGen.cs`). 사용자 피드백 반영: 친구 몸통을 원 아래까지 채움, 머리 1.2배·아래로.
- Android·iOS 압축(ASTC 6x6, 최대 2048)은 아틀라스 재생성 후에도 유지 확인. 아틀라스 `.png.meta`는 Unity가 새 형식으로 다시 써서 차이가 크다(값은 동일).
- 아틀라스 갱신 전 원본 백업: 스크래치패드 `atlas_backup/`.
- 원본 반영 시 아틀라스 텍스처·데이터는 통째로 교체해야 한다(재배치로 모든 스프라이트 좌표가 바뀜). A·B묶음의 다른 아틀라스 변경과 겹치지 않는지 함께 확인.

![[../아트/screens/lobby_right_buttons_applied.png]]

하지 않은 것: B8 바이인 반투명(배경 이미지 자체가 알파 90%, 실제 비침 약 3% — 이미지 수정 또는 단색 교체 결정 필요), 타이머 단색 링(이미지에 무지개색 포함 — 새 이미지 필요), B10 상점 정렬(데이터는 수량순, 2줄 열 우선 배치라 섞여 보임 — 배치 변경 결정 필요), B11 빈 화면 안내(새 라벨·번역 키 필요).

## 3. TA

| ID | 대상 | 기존 | 변경 | 효과(추정) |
|---|---|---|---|---|
| F1 | UiAtlas | 무압축 | ASTC 6x6 (Android·iOS) | 16 → 1.87MB |
| F1 | UiAtlas_Old | Android RGBA32 | ASTC 4x4 | 16 → 4MB |
| F1 | UiTableAtlas | 무압축 | ASTC 6x6 | 16 → 1.87MB |
| F1 | UiGlowAtlas | 무압축 | ASTC 4x4 | 16 → 4MB |
| F1 | CoreUiAtlas | Android RGBA32 | ASTC 4x4 | 4 → 1MB |
| F1 | UiTrophyAtlas | 무압축 | ASTC 6x6 | 4 → 0.47MB |
| F1 | NationalFlagAtlas | 무압축 | ASTC 4x4 | 4 → 1MB |
| F1 | UiFlashAtlas | 무압축 | ASTC 4x4 | 2 → 0.5MB |
| F3 | Android 기본 품질 | Very Low(텍스처 절반) | Low(텍스처 원본, 그림자·픽셀라이트 0) | 밉맵 텍스처 선명 |
| #7 | Intro_Image | NPOT 강제(1280×720→1024×512), 최대 1024 | NPOT None, 최대 2048, ASTC 4x4 | 첫 화면 흐림 제거 |
| #7 | 텍스처 10개, 상점 이미지 6개 | NPOT 강제 | NPOT None + ASTC | 원본 비율·해상도 |
| F4 | BGM 2곡 | 로드 시 압축 해제, 22kHz | 스트리밍, 백그라운드 로드, 44.1kHz | 상주 약 9MB 절감, 음질 회복 |
| F4 | 승리음 3종 | 22kHz | 44.1kHz | 음질 회복 |

아틀라스 메모리: **약 78MB → 약 14.7MB(81% 감소, 계산 추정)**. ASTC 형식 값은 설치된 Unity 6 라이브러리에서 직접 확인(4x4=48, 6x6=50).
하지 않은 것: 아바타·타이머 링(원본 128px — 다시 그려야 함), iOS 기본 품질(설정 항목 없음), 파티클 정리·폰트 서브셋(실행안만).

## 4. 서버 보안

| ID | 항목 | 기존 | 변경 | 파일 |
|---|---|---|---|---|
| E2 | SQL 인젝션 | 닉네임·기기 ID·영수증 등을 SQL 문자열에 직접 삽입 | 전부 파라미터 바인딩(새 헬퍼) | `Database/MySqlCommandExtensions.cs`(새 파일), Queries 12개 |
| E2 | 봇 우회 | `ClientVer == -1`이면 어디서나 검사 생략 | Live가 아닐 때만 | `Login.m.cs:43` |
| E4 | 재접속 입력 | RoomUid·StageId 무검증 | 스테이지 존재·MaxStage·같은 스테이지 방·개발자 방 검증 | `UserTask.cs:384`, `Login.m.cs:259-267` |
| E4 | 재접속 오류 코드 | 입장 실패도 성공 처리 | 입장 결과 코드 사용 | `Login.m.cs:271` |
| E4 | 룸 메인 스레드 | 잘못된 RoomUid 하나로 스레드 종료 → 전체 정지 | 요청 단위 try/catch, 실패 요청에 RoomNotFound 응답 | `RoomLayer.cs:106-155` |
| E4 | 룸 작업 스레드 | 예외 시 스레드 종료, 방 멈춤 | 방 단위 try/catch·로그·상태 복구, 60초 5회 예외 시 그 방 격리(임시 기준) | `RoomLayer.cs:189-360` |
| E4 | RoomContainer | 배열 직접 접근, 락 밖 범위 검사 | null 반환, 락 안 검사 | `RoomContainer.cs` |
| E5 | 재접속 바이인 | 클라 값 그대로 | 스테이지 Min/Max·보유 머니로 제한 | `UserTask.cs:425, 445` |
| #19 | 입장 MaxBuyIn | 검사 없음 | 초과 거부, StageId 선검증 | `EnterRoom.m.cs` |
| E7 | BuyProduct | 결제 없이 지급, Live 차단 없음 | Live면 거부 | `BuyProduct.m.cs:24` |
| E7 | ErrorTestCode | Live에서도 동작 | Live에서 무시 | `EndPurchase.m.cs:17-20` |
| E6 | 상품 ID 대조 | 없음 | 시작·완료 모두 대조 | `BeginPurchase.m.cs:34`, `EndPurchaseQuery.q.cs` |
| E6 | 리그 티어 | 클라 값 | 서버 값 | `BeginPurchase.m.cs:61` |
| E6 | 구매 상태 | 미확인 | 취소·보류 거부 | `PurchaseVerification.cs:250` |
| E6 | 영수증 재사용 | 가능 | 구매 ID 대조, 같은 토큰 재사용 거부, 조건부 UPDATE로 한 번만 지급 | `PurchaseVerification.cs`, `EndPurchaseQuery.q.cs` |
| E6 | 테스트 앱 영수증 | Live에서도 허용 | Live에서 거부, 형식 선검사 | `EndPurchase.m.cs:22-50` |
| E6 | 자격증명 권한 | Analytics 권한(검증 실패 구조) | androidpublisher 권한 | `PurchaseVerification.cs:222` |
| #11 | 시간 보상 | 연타로 두 번 | 조건부 갱신 | `UpdateMoney.q.cs`, `GetTimeRewards.m.cs:57` |
| #11+ | 메일 보상(추가 발견) | 남의 메일 수령 가능, 두 번 지급 | 수신자 조건·잠금·영향 행 확인 | `ConsumeMailQuery.cs`, `ConsumeMail.m.cs` |
| #12 | 응답 대기 고착 | 예외 시 알림 무한 적재 | 오류 응답 후 해제 보장, 로그 | `UserTask.cs:26` |
| #16 | 메일 수 | 쿼리 미실행 + 쿼리 자체 오류(없는 컬럼) | 실행, 컬럼 수정 | `Login.m.cs:191-202`, `GetPersonalMailsCountQuery.cs:33` |
| #16 | 상점 이벤트 보너스 | 미지급 | 반영 | `EndPurchaseQuery.q.cs` |
| #19 | 채팅 길이 | 무제한 | 100자(임시 값) | `Speech.m.cs` |
| #19 | 로그인 입력 | 잘못된 Type·ID에 예외 | 범위 검사·TryParse·빈 ID 거부 | `Login.m.cs` |
| #10 | 브로드캐스트 | 스트림 하나를 전원이 공유 | byte[] 한 번 만들고 수신자별 스트림 | `RoomCallbacks.cs:70-90` |

> [!warning] 결정 필요: 상품 ID 강제
> `Server/Basis/CDB/ShopCDB.cs:20`이 모든 상품 ID를 테스트용 `coin_2000`으로 강제한다. 이번에 상품 ID 대조를 켰으므로 이대로면 정식 상품 결제가 거부된다. 원래 데이터 값을 쓸지, Live가 아닐 때만 강제할지 정해야 한다.

하지 않은 것: 비밀 값 분리(위치·구조안만), 영수증 토큰 UNIQUE 인덱스(스키마 변경), Google consume/acknowledge·iOS 검증, 스레드 경합 수정(설계만), 로그인 토큰 검증(범위 밖).

## 5. 서버 규칙

| ID | 항목 | 기존 | 변경 | 파일 |
|---|---|---|---|---|
| R1 | 사이드팟·콜 받지 않은 베팅 | 올인 때만 팟 재계산. 나중에 콜한 사람은 자격 없음. 콜 받지 않은 금액은 올인한 사람이 가져감 | 매 액션마다 플레이어별 총 기여액으로 팟 재구성. 핸드 종료 시 단독 최고 기여자에게 (최고액 − 두 번째)를 반환 | `PotManager.cs:121, 159`, `HandEngine.cs:245`, `BetManager.cs:534`, `Winner.cs` |
| R1 | 팟 자격 인원 | 자격 없던 사람도 카운트에서 뺌 | 자격 배열에서 직접 셈 | `Pot.cs` |
| R2 | 스플릿 | 몫을 올림 → 칩 생성 | 몫 내림, 남는 칩은 버튼 왼쪽 첫 승자부터 1칩씩 | `Pot.cs:77, 127`, `PotManager.cs:210` |
| R2 | 칩 합계 검증 | 없음 | 핸드 시작·정산 합계 비교, 다르면 ChipMismatch 로그 | `HandEngine.cs:295`, `Room.cs:1389`, `Room_UpdateState.cs:339` |
| R3 | 테이블 칩 이중 가산 | 액션 때 상금 포함 값 + WinnerShow에서 상금 또 더함 | WinnerShow에서 한 번만 반영 | `Room_UpdateState.cs:274` |
| R4 | 모자란 올인 레이즈 | 이미 행동한 사람에게 재레이즈 권한 | 마지막 행동 이후 누적 인상액이 최소 레이즈 이상일 때만 레이즈, 아니면 콜로 보정(표준 규칙, 임시 가정) | `BetManager.cs:77, 113, 310, 349` |
| R4 | 콜 보정 버그(작업 중 발견) | 레이즈를 콜로 보정해도 레이즈로 처리 | 액션 종류를 콜로 확정 | `BetManager.cs:284` |
| R14 | SB 블라인드 올인 | BB가 자동 폴드 | 올인 블라인드도 포스트로 셈 | `BetManager.cs:404` |
| R5 | 헤즈업 블라인드 | 버튼이 BB | 버튼=SB, 프리플랍 버튼 선행동, 이후 BB 선행동 | `HandEngine.cs:99` |
| R5 | 딜러 이동 | 빈 좌석만 건너뜀 | 이번 핸드 참가 좌석으로만 이동 | `Room.cs:1317` |
| 6 | 폴드 승리 카드 공개 | 항상 공개 | 설정(`HideFoldWinnerHoleCards`)으로 비공개 가능. **클라이언트 가드가 필요해 기본값 false(현재는 그대로 공개)** | `Const.cs:38`, `Room.cs:1495, 1515` |
| 7 | 타임아웃 | 무조건 폴드 + 즉시 강퇴·연결 종료 | 체크 가능하면 체크, 아니면 폴드. 자동 횟수가 최대치 이상이면 핸드 종료 후 퇴장(연결 유지). 직접 액션 시 횟수 리셋(임시 가정) | `Room_UpdateState.cs:204`, `Room.cs:951-953, 1238` |
| 8 | 잘못된 액션 | 다른 액션으로 바꾸고 기록 없음 | 보정은 유지하되 ActionCorrected 로그(클라가 거부를 처리하지 못해 거부 대신) | `HandEngine.cs:370`, `RoomEvent.cs`, `Room.cs:1389` |
| 9 | 셔플 RNG | System.Random(시드 예측 가능) | RNGCryptoServiceProvider 기반, 핸드마다 52장 Fisher-Yates | `HandRandom.cs`, `HandEngine.cs:470, 484` |
| 10 | Debug 빌드 홀카드 전송 | 응답·동기화 4곳에 전원 홀카드 JSON | 전송 제거, 서버 파일 로그만 | `Room.cs:1182, 1225, 1256`, `Room_UpdateState.cs:91` |
| 11 | 재바이인 검증 | 최대값만 비교 | Min ≤ 금액 ≤ Max, 금액 ≤ 보유 머니. 아니면 InvalidValue / NotEnoughMoney | `Room.cs:825, 855` |
| 11 | 입장 바이인 | 클라 값 그대로 | 새 좌석(재접속 포함)도 같은 검증, 실패 시 입장 거부 | `Room.cs:328` |
| 보안 이관 | 요청 단위 예외 처리 | 없음 | 요청마다 try/catch, 콜백 반드시 반환 | `Room.cs:985` |
| 신규 | 반환금 DB 지급 콜백 | 없음 | `Api.OnRoomRefund` 추가. **코디네이터가 Application에 연결**: 계정 머니만 더하고 승리 횟수·경험치·리그 머니에는 넣지 않음 | `RoomServer.Api.cs:63`, `RoomResultSaveContext.cs`, `Application/Game/RoomCallbacks.cs`, `Game.Api.cs:86` |

### 하네스 시나리오 수정 전/후

| 시나리오 | 수정 전 | 수정 후 |
|---|---|---|
| S4 모자란 올인 레이즈 후 BTN 2,000 레이즈 시도 | 재레이즈 허용 | 콜 50으로 보정, 로그 |
| S5 서로 다른 올인 100/300/600 | 메인 400·사이드 600·600 정상 | 같음 |
| S6 UTG 500 올인 → BTN 콜 → 블라인드 폴드(BTN 승) | 진 UTG가 1,150 수령, BTN 0 | BTN 1,150 수령 |
| S7 올인 500 → BTN 2,000 → SB 콜 | 팟 하나 4,600, BTN 자격 없음 | 메인 1,600 + 사이드 3,000 |
| 콜 받지 않은 베팅(500 올인 → 2,000 레이즈 → 폴드) | 올인자가 2,650 전부 | 레이저에게 1,500 반환, 메인 1,150 |
| 스플릿 1,050 / 2명 | 600 + 600 (칩 150 생성) | 525 + 525 |
| 3명 스플릿 400 | 200×3 (칩 200 생성) | 134 / 133 / 133 |
| 헤즈업 | 버튼이 BB | 버튼이 SB |
| 무작위 5,000핸드 칩 합계 | 불일치 224건 | 0건 |
| 테이블 칩 이중 가산(40핸드) | 12회 +300 | 0회 |
| 타임아웃(체크 가능) | 폴드 + 즉시 강퇴 | 체크, 자리 유지 |
| 바이인 범위 밖·머니 부족 | 모두 허용 | 모두 거부 |
| 룸 무작위 300핸드×2(테이블 칩 = DB 반영) | 118건, 119건 불일치 | 0건 |

설계만 한 것(프로토콜 변경 필요): 쇼다운 공개 순서·머크·올인 선공개, 내 좌석 `CanRaise`, 반환 칩 연출용 `RefundMoney`, 잘못된 액션 거부와 액션 순번.

**클라이언트에 필요한 후속 작업**
1. 승자 카드가 숨겨진(-1) 경우 족보 계산 건너뛰기 → 이후 `HideFoldWinnerHoleCards`를 켤 수 있음
2. 폴드 승리 시 `WinMoney`가 반환분을 뺀 순수 팟 금액이 됨 → 승리 연출·Tracking 확인
3. 타임아웃 때 열린 베팅 슬라이더 금액으로 베팅되는 문제 → 금액 없이 닫고 체크/폴드
4. 재접속 입장 실패 시 방 UI 닫기(`RoomMainUi.OnRelogin`)

## 6. 사본 서버 실행 확인

- 서버 데이터 파일(`Server/Application/StandAlone/bin/CDBs`, 8개)은 Git 제외 대상이라 `wt_unity6` 폴더에만 있었다. 사본 실행 폴더로 복사한 뒤 실행했다. **원본 master에서 서버를 돌릴 때도 같은 복사가 필요하다.**
- 사본 서버를 포트 5884로 띄우고(원래 서버 5883은 그대로) Play2를 접속시켜 게스트 로그인 → 룸 입장 → 연습 모드 핸드 진행까지 정상 동작을 확인했다. 확인 후 사본 서버는 종료했다.
- 두 서버가 같은 로컬 MySQL DB를 쓰므로 테스트는 게스트 계정으로 짧게 했다.

| 화면 | 확인 |
|---|---|
| ![[screens/settings_044.png]] | 설정 팝업, 원래 값 0.44: 뒤 화면 비침(모니터 직접 캡처) |
| ![[screens/settings_095.png]] | A묶음 값 0.95: 비치지 않음 |
| ![[screens/b_room_turn.png]] | 룸: 글씨 확대, 딜러 원 확대, 테이블 이름 흐림, "SHOW CARDS" |
| ![[screens/b_timer_warning2.png]] | 액션 버튼·글씨 확대 상태의 내 차례 |

**화면으로 확인하지 못한 것**: 턴 타이머 마지막 3초 경고(도구 응답 지연으로 시점을 두 번 놓침), ASTC 압축 화질(Android 빌드 필요), 사이드팟·스플릿·헤즈업을 실제 여러 명으로(하네스로만 검증), 결제·재접속·메일 보상 시나리오.

## 사본 전용 변경 (원본 미반영)

| 파일 | 목적 |
|---|---|
| `Client/Assets/_CopyOnly/Editor/Play2WindowTitle.cs` | Unity 창 제목에 "Play2" |
| `Server/Application/Game/Game.Api.cs` (리슨 포트) | `HOLDEM_LISTEN_PORT` 환경변수로 포트 변경(기본 5883). 원래 서버와 동시 실행용 |
| `Server/Application/StandAlone/bin/CDBs/*` | 실행용 데이터 복사(Git 제외 대상) |

## 결정 필요 모음

- 상품 ID `coin_2000` 강제 처리
- 바이인 팝업 배경: 이미지 수정 / 단색 / 그대로
- 턴 타이머 단색 링 이미지 제작 여부
- 상점 목록 배치(열 우선 유지 / 행 우선)
- 친구·메일 빈 화면 문구
- 채팅 길이 제한 값(임시 100자)
- iOS 기본 품질
