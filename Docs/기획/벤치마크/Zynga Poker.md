---
title: Zynga Poker 벤치마크
tags: [기획, 벤치마크, 홀덤]
created: 2026-12-05
source: Sensor Tower
---

# Zynga Poker - Texas Holdem Game

← [[홀덤 장르 벤치마크]]

> [!info] 조회 조건
> 조회일 2026-12-05. 12개월 = 2025-12-01~2026-11-30, 90일 = 2026-09-01~2026-11-30. Sensor Tower 추정치. unified `55d20e3902ac64ee7300002b`, iOS `354902315`, Android `com.zynga.livepoker`.

## 기본 정보

| 항목 | 값 | 출처 |
|---|---|---|
| 퍼블리셔 | Zynga (미국, Take-Two 계열) | get_sub_app_details |
| 출시 | 2010-05-14 | 〃 |
| 플랫폼 | iOS, Android, 웹 (계정 연동) | 〃 |
| 지원 언어 | 11개(EN, FR, DE, ID, IT, JA, KO, PT, ZH, ES, TR) | 〃 |
| 12개월 매출 WW / US | $49.9M / $13.0M (US 26%) | get_app_performance_metrics |
| 12개월 다운로드 WW / US | 3.34M / 425K | 〃 |
| 90일 매출 / 다운로드 | $11.2M / 773K | 〃 |
| RPD | $14.9 | 〃 |
| 평균 DAU / MAU | 232K / 1.73M (13.4%) | 〃 |
| D1 / D7 / D30 | 28.4% / 15.8% / 9.7% (대상 중 D30 최고) | get_app_retention |
| 사용자층 | 남성 72%, 평균 37세 | get_app_demographics |
| iOS 평점 | 4.53 (13.5만 건) | get_sub_app_details |
| 연령 등급 | 18+ | 〃 |

> [!note] 해석
> MAU가 다른 대상의 2~3배이고 매출이 미국 밖에서 74% 나온다. 가장 넓은 글로벌 이용자 기반을 가진 앱이다.

## 핵심 루프

다운로드 시 2억 칩 → 일일 보너스 → 캐시/토너먼트 → 칩 소진 → Starter Stack($0.99)·Starter Pack Super Deal 등 저가 진입 상품, 스크래처($0.99) → VIP 등급 상승으로 전용 칩 패키지·특수 모드 해금. 출처: 스토어 설명, IAP.

## 모드·콘텐츠

- 9인/5인 테이블, 빠른/느린 진행 선택, Sit n Go, 고액 바이인 토너먼트, 잭팟, 팟리밋 오마하.
- 리그(Poker Season) 경쟁, Zynga Poker Cup(2026-06).
- 2026-09 Poker Dash 신규 모드, 2026-10 Bomb Pots(전원 강제 베팅으로 큰 팟) 도입. 출처: get_app_update_timeline.

## 수익 모델

- iOS 인기 IAP(US): Starter Stack $0.99, Medium Case $19.99, Big Stack $4.99, Starter Case $9.99, Gold Stack $1.99/$4.99, Big Vault $99.99, 스크래처 5장 $0.99.
- Game Intel 태그: Ads, Currency Bundles, Live Ops, Starter Pack. VIP 프로그램(스토어 설명).
- 시즌 패스 존재(리뷰: "패스 최종 잭팟 보상 미지급" 불만).

## 리텐션·라이브옵스

| 시작 | 이벤트 | 유형 |
|---|---|---|
| 2025-12-01 | Winter Wonderland | 시즌 |
| 2025-12-18 | Jingle Bell Rock | 시즌 |
| 2026-01-22 | Black Diamond Poker | 시즌 |
| 2026-02-18 | Survivor 50 | TV 콜라보 |
| 2026-06-10 | Zynga Poker Cup | 대회 |
| 2026-09-01 | Inner Winner (Keegan-Michael Key) | 광고모델 |
| 2026-09-09 | Poker Dash | 신규 모드 |
| 2026-10-30 | Bomb Pots | 신규 룰 |
| 2026-10-30 | Rose's Halloween | 시즌 |
| 2026-11-22 | Black Friday Deals | 세일 |

출처: get_app_update_timeline(US, key_changes_only). 월 1~3건 이벤트, 연 2~3회 신규 모드·룰 추가. 앨범 카드 수집도 있음(리뷰 "album cards 별 집계 오류").

## 소셜

친구 초대 대결, 리그, 웹·모바일 공통 계정. "가장 강한 커뮤니티" 표방. 리뷰에서는 봇이 많다는 불만도 있다.

## UX·연출

가로 화면(2688×1242). 아이콘을 연중 여러 번 교체(2025-12, 2026-02, 06, 08)하는 ASO 운영.

## 리뷰

- 1~2점 태그: monetization 26%, performance_and_bugs 16%, service 16%, advertisements 9%, security 8%.
- 반복 불만: 광고 과다("입장할 때·플레이 중 광고"), 봇, "칩을 사면 진다", 결제 상품 미지급 후 CS 무응답.

## 정책

성인 대상, 실제 돈·경품 없음, 공인 RNG 고지, 인앱 구매 끄는 방법 안내.

## Golden Poker 참고 (가설)

- D30이 높은 이유는 오래된 이용자층과 리그·시즌·신규 룰을 꾸준히 넣는 운영으로 보인다(추정). 출시 후에도 연 2~3회 "새 룰/모드" 업데이트 여력을 남겨 둘 것.
- 5인 테이블·빠른 진행 옵션은 세션 시간을 줄이는 쉬운 개선안이다.
