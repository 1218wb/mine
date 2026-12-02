# 저장소 구조와 Shared 전환 계획

2026-12-02 클라이언트(`hellotora/SoloHoldem`)와 서버(`hellotora/HoldemServer`)를 이 저장소 하나로 합쳤다. 두 저장소의 히스토리는 가져오지 않고 스냅샷만 옮겼다. 예전 저장소는 읽기 전용으로 둔다.

## 왜 하나로 합쳤나

개발자 1~2명이 클라이언트와 서버를 같이 만지는 규모라서 저장소 하나가 낫다고 판단했다.

- **한 커밋에 양쪽을 같이 바꿀 수 있다.** 프로토콜을 바꿀 때 `.proto`, 서버 코드, 클라이언트 DLL을 한 커밋에 담으면 버전이 어긋날 일이 없다.
- **코드를 같이 쓰기 쉽다.** 족보 판정, 프로토콜 같은 코드를 한 곳에 두고 양쪽이 참조할 수 있다.
- **관리할 곳이 하나다.** 이슈, 태그, 브랜치를 한 곳에서 보고, "클라 몇 버전은 서버 몇 버전과 맞는다" 같은 대응표가 필요 없다.

다음 경우가 생기면 저장소를 다시 나누는 것을 검토한다.

- 클라이언트 에셋을 보면 안 되는 외부 인력(예: 외주 서버 개발자)이 들어올 때
- 서버 CI가 클라이언트 전체를 받는 게 부담일 때. 다만 이 경우는 `git clone --filter=blob:none --sparse`로 `Server/`만 받으면 대부분 해결된다.

## 현재 구조 (합친 직후)

```
Holdem/
├─ Client/          Unity 프로젝트 (Unity Hub에서 이 폴더를 연다)
│  ├─ Assets/Plugins/   서버에서 빌드한 DLL을 손으로 복사해 둔 곳
│  └─ DataSheet/        기획 데이터 시트 (.xlsm)
├─ Server/          HoldemServer.sln (.NET Framework 4.7.2 / 4.8)
│  └─ Protobuf/         .proto 원본, Make.bat(protoc), Protocol 프로젝트
├─ Docs/
└─ README.md
```

클라이언트는 서버 프로젝트 3개를 DLL로 받아 쓴다.

| DLL | 서버 프로젝트 | 타깃 | 의존성 |
|---|---|---|---|
| `Protocol.dll` | `Server/Protobuf/Protocol/Protocol.csproj` | net472 | Google.Protobuf 3.6.1, FrameworkCore |
| `HandEvaluator.dll` | `Server/Basis/HandEvaluator/HandEvaluator.csproj` | net48 | 없음 |
| `Engine.FrameworkCore.dll` | `Server/Engine/FrameworkCore/FrameworkCore.csproj` | net472 | 없음 |

문제점:

- 소스를 고쳐도 클라이언트에 반영하려면 DLL을 손으로 복사해야 한다. 복사를 빠뜨리면 양쪽 버전이 말없이 어긋난다.
- 클라이언트에서 Shared 코드를 디버깅하거나 소스로 따라 들어갈 수 없다.
- 클라이언트 `Assets/Scripts/HoldemLogic/`에도 핸드 진행 로직이 따로 있어서, 서버 쪽 로직과 중복되는지 확인이 필요하다.

## 목표 구조

```
Holdem/
├─ Client/                       Unity 프로젝트
├─ Server/
│  ├─ HoldemServer.sln
│  ├─ Shared/Holdem.Shared.csproj   csproj만 둔다 (소스는 ../../Shared 참조)
│  └─ ...                        기존 서버 프로젝트
├─ Shared/                       양쪽이 같이 쓰는 C# 소스 (UPM 로컬 패키지)
│  ├─ package.json               예: "name": "com.hellotora.holdem.shared"
│  └─ Runtime/
│     ├─ Holdem.Shared.asmdef
│     ├─ Protocol/               .proto에서 생성한 C# (Protocol/Classes)
│     ├─ Rules/                  HandEvaluator, 족보, 베팅 규칙
│     └─ Core/                   FrameworkCore 중 클라이언트가 쓰는 부분
├─ Proto/                        .proto 원본과 생성 스크립트 (Server/Protobuf에서 옮김)
├─ Tools/                        봇, 부하 테스트, 데이터 변환 도구
└─ Docs/
```

### 양쪽에 연결하는 방법

**Unity**: `Client/Packages/manifest.json`의 `dependencies`에 아래 줄을 추가한다. `file:` 경로는 `Packages` 폴더를 기준으로 계산된다.

```json
"com.hellotora.holdem.shared": "file:../../Shared"
```

**서버**: csproj를 `Shared/` 밖인 `Server/Shared/`에 두고 소스를 경로로 포함한다.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <LangVersion>7.3</LangVersion>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="../../Shared/Runtime/**/*.cs" />
  </ItemGroup>
</Project>
```

- netstandard2.0으로 빌드한 라이브러리는 .NET Framework 4.7.2 이상 서버 프로젝트에서 참조할 수 있다.
- `LangVersion`은 Unity 버전이 지원하는 C# 버전에 맞춘다. Unity 2019는 7.3, 2020.2 이상은 8~9다.
- **csproj를 `Shared/` 안에 두면 안 된다.** `dotnet build`가 만드는 `obj/`에 자동 생성된 `.cs` 파일이 생기는데, Unity가 이 파일까지 컴파일해서 중복 정의 에러가 난다.

### Shared 코드 규칙

- **엔진 의존 금지**: `UnityEngine`을 쓰지 않는다. asmdef의 `noEngineReferences`를 켜면 컴파일 단계에서 막힌다. Unity 버전에 따라 이 옵션이 없을 수 있다.
- **서버 전용 API 금지**: `System.Data`, 파일·DB 접근처럼 서버에서만 쓰는 API를 넣지 않는다.
- **보안 경계**: Shared 코드는 클라이언트 빌드에 그대로 들어간다. 그래서 다음은 반드시 `Server/`에만 둔다.
  - 덱 셔플, RNG 시드, 덱 생성
  - 다른 플레이어의 홀 카드를 다루는 코드
  - 결과 확정, 보상 지급, 검증 로직

  족보 판정은 Shared에 둬도 된다. 다만 결과를 확정하는 건 항상 서버다.
- **외부 라이브러리 버전 일치**: Google.Protobuf처럼 양쪽이 같이 쓰는 라이브러리는 버전을 맞춘다. 서버는 NuGet, 클라이언트는 `Assets/Plugins`의 DLL로 각자 들어가 있으니, 하나를 올리면 다른 쪽도 같이 올린다.

## 전환 순서

각 단계를 별도 커밋으로 만들고, 단계마다 양쪽 빌드가 되는 상태를 유지한다.

1. **Unity 버전 확정**: `Client/`를 Unity로 열어 `ProjectSettings/ProjectVersion.txt`를 커밋한다. Shared에서 쓸 수 있는 C# 버전이 여기서 정해진다.
2. **HandEvaluator부터 옮긴다**: 의존성이 없어서 가장 쉽다.
   - 소스를 `Shared/Runtime/Rules/`로 옮긴다.
   - 서버는 기존 `HandEvaluator.csproj`의 Compile 경로만 바꾼다.
   - 클라이언트는 `HandEvaluator.dll`을 지우고 패키지를 연결한다.
3. **FrameworkCore를 나눈다**: 클라이언트가 실제로 쓰는 부분만 `Shared/Runtime/Core/`로 옮긴다. 서버 전용 부분은 `Server/`에 남긴다.
4. **Protocol을 옮긴다**:
   - `Server/Protobuf/Source`를 `Proto/`로 옮긴다.
   - `Make.bat`의 출력 경로를 `Shared/Runtime/Protocol/`로 바꾼다.
   - 클라이언트는 `Protocol.dll`을 지운다.
5. **클라이언트 중복 로직 정리**: `Client/Assets/Scripts/HoldemLogic/`과 서버 로직을 비교해서 겹치는 부분을 Shared로 합친다.

## 운영 규칙

- **커밋 scope**: `client`, `server`, `shared`, `proto`, `tools`, `docs`로 고정한다. 예: `feat(server): ...`, `fix(shared): ...`
- **CI 경로 필터**(CI를 붙일 때):
  - `Client/**`가 바뀌면 Unity 빌드
  - `Server/**`가 바뀌면 서버 빌드와 배포
  - `Shared/**`나 `Proto/**`가 바뀌면 둘 다 빌드
- **인증서·키**: `*.p12` 같은 파일은 저장소에 올리지 않는다. `Server/.gitignore`에서 제외하고 있다. 예전 `HoldemServer` 저장소에는 `Extra/ApisKeyBackup/*.p12`가 올라가 있었으니, 키를 다시 발급할지 검토한다.

## 합칠 때 빠진 파일

예전 저장소에는 올라가 있었지만 새 저장소에서는 ignore 규칙에 걸려 빠진 파일이다. 필요하면 `git add -f`로 올린다.

- **서버**:
  - `Extra/ApisKeyBackup/*.p12`
  - `Application/GMTool/.vs/`
  - `Basis/HandEvaluator/HandEvaluator.csproj.user`
- **클라이언트**:
  - `Assets/` 아래의 `*.mdb`·`*.pdb`(디버그 심볼)와 각 `.meta`
  - `Assets/ThirdParty/AntiCheatToolkit/Integration/*.unitypackage`와 `.meta`
