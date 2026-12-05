---
title: A묶음 폴리싱 변경 내역
tags: [폴리싱, 변경내역, 컨펌대기]
created: 2026-12-05
작업 위치: D:\00_Bummy_Work\Holdem_Project_polish\Client (Unity 사본). 처음엔 Holdem_Project_U6에서 고쳤다가 polish로 옮기고 U6는 원래대로 되돌림(2026-12-05)
상태: 원본 master 반영 완료 (2026-12-05, 커밋 전)
---

# A묶음 폴리싱 변경 내역

[[AD 폴리싱 점검]]의 "바로 고칠 수 있는 것" 묶음을 Unity 사본에서 고친 결과다. 원본(`D:\00_Bummy_Work\Holdem_Project`, master)에는 아직 반영하지 않았다.

## 한 일

| # | 항목 | 수정 내용 | 파일 |
|---|---|---|---|
| 1 | "GOLDEN POCKER" 오타 | 영어 번역 `TITLE`을 "GOLDEN POKER"로 수정. 타이틀과 룸 펠트 문구가 이 키를 쓴다. 프리팹 기본 글자도 맞춤 | `Resources/CDB/Local_Ui/UiLocal_en.json.txt`, `UiLocal_en.cdb.bytes`, `Resources/GUI/Room/RoomMainUi.prefab` |
| 1-1 | 한국어 띄어쓰기 | `TITLE_SUB` "챔피언 쉽" → "챔피언십" | `UiLocal_ko.json.txt`, `UiLocal_ko.cdb.bytes` |
| 2 | 상점 개발용 UI 노출 | 치트 구매 버튼과 "Error Test" 묶음을 개발자 옵션(`FrontInfo.DevOptionEnabled`)을 켰을 때만 보이게 함. 룸 개발자 패널과 같은 기준 | `Scripts/Game/View/GUI/Shop/ShopPopupUi.cs` |
| 3 | `PotInfo:` 디버그 라벨 | 고정 글자 라벨을 끔. 팟 상세는 사이드팟이 있을 때(팟 2개 이상)만 보이고 0원 팟은 뺌 | `RoomMainUi.prefab`, `Scripts/Game/View/GUI/Room/RoomMainUi.cs` |
| 4 | `??OPEN_CARD` 미번역 | 번역 키 추가: 영어 "SHOW CARDS", 한국어 "카드 공개", 아랍어 "إظهار الأوراق"(검수 필요) | `UiLocal_en/ko/ar.json.txt`, `.cdb.bytes` |
| 5 | 금액 표기 버그 | 소수부 자리 계산 수정(1,050 → "1.05K"). 테이블 단위보다 작은 금액은 그대로 표시("0K"→"0", "0.5K"→"500"). 소수점 문화권 고정 | `Scripts/Game/Util/I18N.cs` |
| 6 | 팝업 반투명 | 설정·족보표·룸 유저 정보 팝업 본문 배경(`Deco_Dimmer`) 알파 0.44 → 0.95 | `SettingsPopupUi.prefab`, `HandRankPopupUi.prefab`, `UserInfoRoomPopupUi.prefab` |

### 금액 표기 수정 결과 (Unity에서 함수 직접 실행)

| 금액 | 수정 전 | 수정 후 |
|---|---|---|
| 1,050 | 1.5K | 1.05K |
| 1,090 | 1.9K | 1.09K |
| 0 (팟, 단위 1,000 테이블) | 0K | 0 |
| 500 (단위 1,000 테이블) | 0.5K | 500 |
| 2,015,000 | 2.01M | 2.01M (둘째 자리 버림, 부풀려 보이지 않게) |

## 이번에 하지 않은 것과 이유

| 항목 | 이유 |
|---|---|
| 봇 이름 `BOT_1`~`BOT_4` | 이름을 서버가 만든다(`Server/Basis/RoomServer/Room.cs:716`). 클라이언트 사본 범위 밖이라 서버 수정 때 같이 한다 |
| 설정·프로필 빈 닉네임 | 개발자 계정만 닉네임이 비어 있었다. 게스트는 "GUEST4176"처럼 자동 부여된다. 기본 닉네임 정책을 정한 뒤 처리 |
| 펠트의 테이블 이름 중복과 칩 겹침 | 디자인 판단이 필요해 B묶음으로 넘김 |
| 바이인 팝업 반투명 | 이번 확인 중 새로 발견. 같은 방식으로 고칠 수 있음 |
| 아랍어 `TITLE_SUB`("بطل في الرياضة", 직역하면 '스포츠 챔피언') | 번역 품질 문제로 보이지만 확신이 없어 그대로 둠. 아랍어 검수 때 확인 |

## 확인 화면 (수정 후)

- 타이틀: "GOLDEN POKER" ![[screens/after_00_title.png]]
- 상점: 치트 구매·Error Test 없음 (수정 전: ![[screens/06_shop.png]]) ![[screens/after_02_shop.png]]
- 설정: 본문 뒤가 비치지 않음 (같은 화면에서 0.44로 되돌린 비교: ![[screens/compare_settings_044.png]]) ![[screens/after_03_settings_b.png]]
- 룸: 펠트 "GOLDEN POKER CHAMPIONSHIP", `PotInfo:` 없음 (수정 전: ![[screens/13_my_turn.png]]) ![[screens/after_05_room.png]]

## 번역 데이터 수정 방법

번역 바이너리(`*.cdb.bytes`)는 원래 `Client/DataSheet/LocalizeDB.xlsm`의 VBA 매크로로 만든다. 이번에는 매크로를 쓰지 않고 json에서 같은 형식의 바이너리를 만드는 변환기를 썼다.
- 변환기는 기존 json 3개로 기존 바이너리 3개를 **바이트 단위로 똑같이** 재현하는지 먼저 확인한 뒤 사용했다.
- 키 ID는 게임과 같은 방식(UTF-16BE CRC32)으로 계산했다.
- **남은 일:** `LocalizeDB.xlsm`에도 같은 수정(TITLE 오타, TITLE_SUB, OPEN_CARD 추가)을 넣어야 한다. 그래야 다음에 시트에서 다시 내보낼 때 수정이 되돌아가지 않는다.

## 원본 반영 방법 (컨펌 후)

- 스크립트 3개, 번역 json·바이너리 6개는 그대로 복사한다.
- 프리팹 4개는 Unity가 저장하면서 파일 형식을 새로 써서 차이가 수천 줄로 커졌다. 그래서 통째로 복사하지 않고 바뀐 값만 원본에 적용한다.
  - RoomMainUi: `PotInfo'` 오브젝트 비활성, "GOLDEN POCKER" 기본 글자 8곳
  - 팝업 3개: `Deco_Dimmer` 알파 값

## 참고

- 확인 중 로컬 테스트 DB에 게스트 계정(GUEST4176, 10,000칩)이 하나 생겼다.
