---
title: TA 점검
tags: [점검, TA, 에셋, 성능]
created: 2026-12-05
기준: Holdem_Project_wt_unity6\Client (Unity 6000.3.28f1, NGUI, Built-in 렌더 파이프라인)
방식: 파일 정적 점검 (Unity 실행 안 함, 메모리 수치는 계산 추정)
---

# TA(테크니컬 아티스트) 점검

> [!summary] 요약
> UI 아틀라스 8장이 전부 무압축 RGBA32라 모두 상주하면 GPU 메모리 약 78MB(추정)로 출시 전 가장 큰 위험이다. 다음은 BGM 로드 방식, 오래된 플레이어 설정, 다른 게임에서 온 것으로 보이는 아틀라스(`UiAtlas_Old`)다. 연출은 HOTween·NGUI 트윈·파티클뿐이라 개선 여지가 크다.

## 에셋 용량 (Assets, .meta 제외)

| 폴더 | 용량 | 파일 수 | 비고 |
|---|---|---|---|
| Resources | 65MB | 174 | wav 34.1MB(41), prefab 28.2MB(74: RoomMainUi 8.3MB, LobbyMainUi 5.3MB, LeagueResultPopupUi 5.1MB) |
| GUI | 54MB | 1051 | png 35.2MB(아틀라스 조각), ttf 11.0MB(SourceHanSans_Medium), NGUI 아틀라스 8개 |
| ThirdParty | 49MB | 861 | NGUI(Examples 약 15MB), ShaderForge(Example 13MB), HOTween, AntiCheat, UniWebView |
| Kochava | 17MB | 35 | iOS .a 13.6MB |
| Effect | 14MB | 140 | prefab 11MB(SFX 17), png 1.3MB, fbx 0.5MB |
| GooglePlayGames | 7MB | 202 | aar |
| Scripts | 5MB | 515 | |
| Plugins | 4MB | 83 | |
| Particle Attractor… | 4MB | 23 | 데모 |
| NonBundle | 0.15MB | 29 | 커스텀 셰이더 26, 앱 아이콘 |

| 아틀라스 | 크기 | 압축 | 모바일 오버라이드 | 무압축 메모리 |
|---|---|---|---|---|
| UiAtlas | 2048² | None | 없음 | 16MB |
| UiAtlas_Old | 2048² | None | Android RGBA32 | 16MB |
| UiTableAtlas | 2048² | None | 꺼짐 | 16MB |
| UiGlowAtlas | 2048² | None | 없음 | 16MB |
| CoreUiAtlas | 1024² | None | Android RGBA32 | 4MB |
| UiTrophyAtlas | 1024² | None | 없음 | 4MB |
| NationalFlagAtlas | 1024² | None | 없음 | 3–4MB |
| UiFlashAtlas | 1024×512 | None | 없음 | 2MB |

SpriteAtlas 0개(NGUI라 정상). 에셋번들·Addressables 없음, 런타임 로딩은 사실상 100% `Resources.Load`.

## 발견 항목

| # | 심각도 | 항목 | 경로 | 영향 | 고치는 방향 | 양 |
|---|---|---|---|---|---|---|
| 1 | 상 | UI 아틀라스 전부 무압축 | `Assets/GUI/Atlas/*/*.png.meta` | 저사양 Android 메모리 부족 종료, 로딩 지연 | Android/iOS ASTC(6x6 약 9MB, 4x4 약 20MB), 깨지는 것만 예외 | M |
| 2 | 상 | `UiAtlas_Old`가 다른 게임 리소스로 보임(추정) | `GUI/Atlas/UiAtlas_Old/UiAtlas_Old.png`, 코드 `"Playearth/Kingdom Of War"`(`Scripts/Framework/SceneManager/SceneConfig.cs:251`) | 타이틀·로딩 등 8개 프리팹이 참조해 16MB가 몇 개 스프라이트 때문에 로드. 아트 톤 혼재, **IP·라이선스 문제 가능** | 쓰는 스프라이트만 옮기거나 다시 그린 뒤 참조 제거, 권리 확인 | M |
| 3 | 중 | ProjectSettings가 Unity 6 형식으로 재저장 안 됨 | `ProjectSettings/ProjectSettings.asset`(serializedVersion 18) | 저장소 설정과 실제 빌드 설정 불일치 가능 | Player Settings 열어 저장, 바뀐 값 검토 | S |
| 4 | 상 | Android/iOS 타깃 기준 미달 | `ProjectSettings.asset`(min 16, target 28, iOS 10.0) | 스토어 요구·Unity 6 최소 지원 미달 | target 최신, min 23 이상, iOS 13 이상, SDK 호환 확인 | M |
| 5 | 중 | 릴리스 키스토어 경로 비어 있음 | `AndroidKeystoreName: Keystore/GoldenPoker.keystore` | 릴리스 서명 빌드 실패 | 저장소 밖 보관, 빌드 시 주입 | S |
| 6 | 중 | Android 기본 품질 "Very Low" | `ProjectSettings/QualitySettings.asset` | 밉맵 텍스처가 절반 해상도(룸 배경 흐림, 추정) | 모바일 품질 레벨 신설(텍스처 Full), UI 밉맵 끔 | S |
| 7 | 중 | NPOT 스케일링 재샘플링 | `GUI/Texture/*.png`, `Resources/Images/Shop/*.png` | Intro_Image 1280×720→1024×512 등 화질 저하 | NPOT None + ASTC | S |
| 8 | 중 | UiTableAtlas 절반 빈 공간, 테마 8종이 한 장 | `GUI/Atlas/UiAtlas_Table/UiTableAtlas.png` | 테이블 하나 보려고 16MB 상주 | 테마별 분리 | M |
| 9 | 중 | BGM Decompress On Load | `Resources/Sounds/Ui/BGM_Lobby.wav`, `BGM_League.wav` | 곡당 4~5MB 상주, 디코딩 지연 | Streaming, loadInBackground | S |
| 10 | 하 | 오디오 22050Hz 강제 | `Resources/Sounds/Ui/*.wav.meta` | 승리 연출음 답답함 | BGM·핵심 연출음만 44.1kHz Vorbis | S |
| 11 | 중 | 11MB CJK 동적 폰트 통째 포함 | `GUI/Font/MainFont/SourceHanSans_Medium.ttf` | 빌드 용량, 새 글자마다 폰트 텍스처 재생성 프레임 튐 | 지원 언어 확정 후 서브셋 | M |
| 12 | 중 | 런타임 리소스 전부 Resources, 큰 프리팹 동기 로드 | `Assets/Resources`, `Scripts/Framework/ResourceManager/FrResources.cs` | 화면 전환 끊김 | 출시 전 LoadAsync+로딩 연출, Addressables는 출시 후 | M/L |
| 13 | 중 | 같은 파티클 묶음이 프리팹 3곳에 복사 | LobbyMainUi(44), LeagueResultPopupUi(44), RoomMainUi(56) | 용량·수정 3배 | 공통 이펙트 중첩 프리팹 | M |
| 14 | 중 | 상시 루핑 파티클·가산 오버드로 | 위 프리팹들, TitleMainUi | 발열·배터리 | 측정 후 안 보이는 패널 끄기, 상한(임시 목표: 로비 활성 파티클 200, 드로우콜 60) | M |
| 15 | 중 | 파티클 셰이더 렌더 큐 범위 초과(추정) | `NonBundle/Resources/Shaders/FR UI Particle - Additive.shader` 등 (`Transparent+20000`) | 팝업 앞뒤 순서 꼬임 가능 | Transparent로, NGUI renderQueue 맞춤 컴포넌트 | S~M |
| 16 | 중 | HOTween 노후 | `ThirdParty/HOTween`, 스크립트 21개 | 리플렉션 GC, IL2CPP 스트리핑 위험 | 단기 linker.xml 보존, 중기 대체 라이브러리(승인 필요) | S/L |
| 17 | 하 | 리소스 로드마다 Debug.Log | `FrResources.cs:54` | | 릴리스에서 로그 끔 | S |
| 18 | 하 | 미사용으로 보이는 이펙트·데모 에셋(추정) | `Effect/SFX/*.prefab` 17·fbx 19, Particle Attractor, ShaderForge, NGUI Examples, HOPath Demo | 임포트 시간·저장소 크기 | 참조 재확인 후 승인받고 정리 | S |
| 19 | 하 | 개발용 UI가 Resources에 포함 | `Resources/GUI/RoomDev/*.prefab` | 릴리스 빌드 포함 | Editor 전용으로 이동 | S |
| 20 | 하 | 빌드 씬 목록 정리 | `ProjectSettings/EditorBuildSettings.asset` | TitleScene 중복, Room.unity 미등록 | | S |
| 21 | 하 | 증분 GC 꺼짐 | `gcIncremental: 0` | 트윈 끊김 | 켜고 프로파일링 | S |
| 22 | 하 | 40fps 옵션 | `Scripts/Game/Base/MainFrame.cs:643` | 60Hz에서 떨림 | 30/60(120)만 | S |
| 23 | 하 | AndroidTVCompatibility 켜짐 | `ProjectSettings.asset` | TV 품질 검토 걸림(추정) | 끔 | S |

참고(문제 아님): Gamma 색 공간, IL2CPP Release, ARMv7+ARM64, Vulkan+GLES3 자동은 무난. 레거시 셰이더(`FR *`)는 Vulkan 실기기 확인 필요.

## 연출 개선 아이디어 (우선순위순)

| # | 아이디어 | 양 |
|---|---|---|
| 1 | 카드 뒤집기: 가속 커브, 1.05 들어올림, `LightSweep` 하이라이트 | S |
| 2 | 카드 딜링: 포물선, 회전 후 착지 튕김, 0.05초 시차, 착지음 동기화 | S~M |
| 3 | 칩 이동: 베지어 경로, 팟에 쌓이는 동작, `NumberTween` 카운트업, 피치 랜덤 | M |
| 4 | 승리 연출 족보별 3단계, 위닝 카드 5장 하이라이트 | M |
| 5 | 올인 순간: 비네트, 짧은 슬로모션, 리버 지연 공개 | M |
| 6 | 턴 타이머 색 변화, 마지막 3초 맥동·틱 | S |
| 7 | 로비 상시 파티클을 줄이고 승리·보상 순간에 집중 | S |
| 8 | 화면 전환 페이드·로딩 연출(`screenFader` 재사용) | S |

## 확인하지 못한 것

- 실제 메모리·드로우콜·FPS(Unity 미실행, Library 없음)
- 빌드 시 SDK 버전 자동 상향 여부, Unity 6.3 정확한 최소 API·iOS
- 파티클 기본 활성 상태, 렌더 큐 덮어쓰기 코드
- `UiAtlas_Old` 출처·권리
- 미사용 판정(동적 경로 로드는 놓쳤을 수 있음), 아틀라스별 실제 사용 비율
- 이미지는 2장만 열어 봄

## 관련 문서

- [[AD 폴리싱 점검]] · [[UI 디자이너 점검]] · [[클라이언트 개발자 점검]] · [[폴리싱 전체 목록]]
