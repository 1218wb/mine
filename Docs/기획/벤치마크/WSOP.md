---
title: WSOP 벤치마크
tags: [기획, 벤치마크, 홀덤]
created: 2026-12-05
source: Sensor Tower
---

# WSOP Texas Holdem Poker Game

← [[홀덤 장르 벤치마크]]

> [!info] 조회 조건
> 조회일 2026-12-05. 12개월 = 2025-12-01~2026-11-30, 90일 = 2026-09-01~2026-11-30. 수치는 모두 Sensor Tower 추정치. unified app id `55c506cf02ac64f9c000215e`, iOS `719525810`, Android `com.playtika.wsop.gp`.

## 기본 정보

| 항목 | 값 | 출처 |
|---|---|---|
| 퍼블리셔 | Playtika (이스라엘, NASDAQ: PLTK) | get_sub_app_details (iOS, US) |
| 출시 | 2013-11-20 (WW) | 〃 |
| 플랫폼 | iOS, Android, 웹(playwsop.com) | 〃 |
| IP | World Series of Poker (Caesars Entertainment) | Game Intel |
| 연령 등급 | iOS 18+, 설명상 "21세 이상" | 〃 |
| 12개월 매출 WW / US | $55.9M / $39.7M (US 71%) | get_app_performance_metrics |
| 12개월 다운로드 WW / US | 3.24M / 1.74M | 〃 |
| 90일 매출 / 다운로드 | $11.5M / 716K | 〃 |
| RPD | $17.3 | 〃 metric=rpd |
| 평균 DAU / MAU | 72.0K / 491K (DAU/MAU 14.7%) | 〃 dau/mau |
| D1 / D7 / D30 | 23.3% / 8.2% / 2.4% | get_app_retention |
| 사용자층 | 남성 76%, 평균 37세, 25~44세 남성 비중 큼 | get_app_demographics (WW, all_time) |
| iOS 평점 | 4.43 (37만 건) | get_sub_app_details |

> [!note] 해석
> 다운로드는 Zynga·Pokerist와 비슷하지만 매출 1위. D30이 2.4%로 낮은데 매출이 높다는 것은 소수 고과금 이용자에게 매출이 몰려 있다는 뜻으로 보인다(추정).

## 핵심 루프

신규 무료 칩 → 3시간마다 무료 칩·일일 보너스·Daily Blitz → 테이블/토너먼트 → 칩 소진 → 칩 패키지 구매 팝업 또는 광고. 앨범 카드·Legend Chips 수집과 Season Pass가 플레이 동기를 더한다. 출처: 스토어 설명(get_sub_app_details), [App Store](https://apps.apple.com/us/app/id719525810).

## 모드·콘텐츠

- 텍사스 홀덤 캐시 테이블, 토너먼트, 3인 쇼다운, Beat The House, King of the Table, Wild Poker.
- 2026-03 블랙잭 추가, 2026-10 "More Than Texas Holdem"(블랙잭·비디오 포커·오마하) 업데이트. 출처: get_app_update_timeline(US, 인앱 이벤트).
- 미니게임: Lightning Show, Video Poker, Chip Case Bonus, Daily Blitz.
- 반지·브레이슬릿(실제 WSOP 상징) 획득해 프로필에 표시.

## 수익 모델

- iOS 인기 IAP(US): "Chips Package" $0.99~$99.99 단계형(상위: $2.99, $5.99, $99.99, $4.99). 출처: get_app_in_app_purchases.
- Game Intel 태그: Ads, Currency Bundles, Live Ops, Season Pass. 무작위 아이템 판매 고지 있음(스토어 설명).
- Playtika Rewards(자사 게임 공통 로열티) 연동. 출처: [App Store 설명](https://apps.apple.com/app/id719525810).

## 리텐션·라이브옵스

최근 12개월 US 인앱 이벤트(get_app_update_timeline):

| 시작 | 이벤트 | 유형 |
|---|---|---|
| 2025-12-15 | It's Christmas Time! | 시즌 |
| 2025-12-26 | WSOP meets NFL | 콜라보(스포츠) |
| 2026-02-08 | Sam's Adventure 앨범 | 앨범 |
| 2026-03-11 | Blackjack Joins WSOP | 신규 종목 |
| 2026-05-18 | All In Extreme 앨범 | 앨범 |
| 2026-06-01 | WSOP Summer Challenge | 실제 대회 연동 |
| 2026-06-18 | Americana 앨범 | 앨범 |
| 2026-08-03 | The Main Event (무료 플레이) | 실제 대회 연동 |
| 2026-08-04 | Hall of Fame 앨범 | 앨범 |
| 2026-10-22 | More Than Texas Holdem | 종목 확장 |
| 2026-11-27 | Black Friday Kingdom | 세일 |

- 앨범은 약 2~3개월마다 새 시리즈, 그 사이를 시즌·콜라보 이벤트가 채운다.
- 퀘스트 가이드 캐릭터(Agent Mary), 스폰서 진행, Season Pass.

## 소셜

WSOP Clubs(전용 클럽 혜택), Game Tag "Social Clans", PvP, 페이스북 커뮤니티. 출처: Game Intel, [App Store](https://apps.apple.com/app/id719525810).

## UX·연출

- 세로 화면(스크린샷 1242×2688). 2026년 "Purple Redesign" 스크린샷 세트로 로비·앨범 리뉴얼.
- 2026-09-07 앱 이름을 "WSOP Poker: Texas Holdem Game" → "WSOP Texas Holdem Poker Game"으로 변경(ASO).

## 리뷰

- 1~2점 태그(12개월, iOS): monetization 28%, performance_and_bugs 17%, service 14%, advertisements 10%, security 7%.
- 반복 불만(최근 90일 원문): "rigged", "15분 만에 210억 칩 잃음", 접속 시 팝업 8개, 광고 과다, 레벨이 오를수록 바이인·앤티가 너무 커짐, "월 100달러 이상 써야 플레이 가능".

## 정책

"21세 이상 오락 목적, 실제 돈 도박·경품 없음, 플레이 성공이 실제 도박 성공을 뜻하지 않음, 무작위 아이템 포함, 광고 포함" 고지. 출처: 스토어 설명.

## Golden Poker 참고 (가설)

- 앨범 수집과 실제 시즌(스포츠·연휴)을 묶는 월간 캘린더는 IP 없이도 따라 할 수 있는 구조다.
- 고레벨 바이인 인플레이션이 이탈 불만으로 이어지는 점을 경제 설계에서 피해야 한다.
