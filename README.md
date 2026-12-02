# Holdem

클라이언트와 서버를 한 저장소에서 관리한다. 구조를 정한 이유와 앞으로의 Shared 전환 계획은 [Docs/RepoStructure.md](Docs/RepoStructure.md)에 있다.

| 폴더 | 내용 |
|---|---|
| `Client/` | Unity 프로젝트 (Unity Hub에서 이 폴더를 연다) |
| `Client/DataSheet/` | 기획 데이터 시트 (.xlsm) |
| `Server/` | 서버 솔루션 `HoldemServer.sln` (.NET Framework) |
| `Server/Protobuf/` | 프로토콜 정의(`Source/*.proto`)와 생성 코드·`Protocol` 프로젝트 |

## 서버 DLL을 클라이언트로 옮기는 절차

클라이언트는 서버 프로젝트 셋을 DLL로 받아 `Client/Assets/Plugins/`에 넣어 쓴다.

| DLL | 서버 프로젝트 |
|---|---|
| `Protocol.dll` | `Server/Protobuf/Protocol/Protocol.csproj` |
| `HandEvaluator.dll` | `Server/Basis/HandEvaluator/HandEvaluator.csproj` |
| `Engine.FrameworkCore.dll` | `Server/Engine/FrameworkCore/FrameworkCore.csproj` |

프로토콜을 바꿀 때:

1. `Server/Protobuf/Source/*.proto` 수정
2. `Server/Protobuf/Make.bat` 실행 → `Protocol/Classes/*.cs` 재생성
3. `Protocol` 프로젝트 빌드
4. 빌드된 `Protocol.dll`을 `Client/Assets/Plugins/`로 복사
5. 1~4의 변경을 **한 커밋**에 담는다

`HandEvaluator`·`FrameworkCore`를 고쳤을 때도 3~5를 같은 식으로 한다.

## 보관하지 않는 것

- 인증서·키(`*.p12` 등, `Server/Extra/ApisKeyBackup/`)는 저장소에 올리지 않는다.
