# 에이전트 작업 규칙

## 언어

- 사용자에게 하는 모든 답변·질문·진행 보고·결과 보고는 **항상 한국어**로 쓴다. 요청, 문서, 코드, 도구 출력이 어떤 언어든 예외 없다.
- 코드, 식별자, 코드 주석은 수정하는 파일의 기존 관례를 따른다.

## 저장소와 브랜치

- 원격 `mine`(github.com/1218wb/mine)이 기본 push 대상이다. `origin`(hellotora/Holdem)에는 push하지 않는다.
- `master`가 작업 기준 브랜치다(2026-12-05 `unity6-upgrade`를 빨리감기로 합침). 작업 브랜치를 따로 만들지 않는다.
- 폴리싱 등 변경 작업은 먼저 사본 폴더 `D:\00_Bummy_Work\Holdem_Project_polish`(git 없음)에서 한다. 사용자가 컨펌한 변경만 원본(`D:\00_Bummy_Work\Holdem_Project`, `master`)에 적용하고, push는 사용자가 한다.
- 비밀번호·키·개인 설정은 커밋하지 않는다. 로컬 DB 설정은 `Server/Application/StandAlone/bin/Override/Config.json`(git 대상 아님)에 둔다.

## 작업 방식

- 컴파일·빌드 결과는 **변경이 실제로 반영된 뒤**의 결과로만 보고한다. Unity는 에디터가 포커스를 받거나 컴파일을 요청해야 변경을 반영하므로, 파일 수정 시각과 컴파일 시각을 비교해 확인한다.
- Unity API는 추측하지 말고 실제 에디터(MCP `unity_reflect` 등)로 확인한 뒤 쓴다. Unity 6.3에서 이름이 바뀐 API가 있다(예: `FindObjectsSortMode`).
- 임시 가정이나 우회 코드는 코드 주석과 보고에 명시한다.
- 패키지·프로그램 설치, 데이터 삭제처럼 되돌리기 어려운 작업은 진행 전에 확인을 받는다.

## 프로젝트 메모

- 클라이언트: Unity 6000.3.28f1, UI는 NGUI. 서버: .NET Framework 4.7.2 (`Server/HoldemServer.sln`), MySQL 사용, Redis는 사용하지 않음.
- 서버 CDB(`bin/CDBs/*.cdb`)는 클라이언트 `Assets/Resources/CDB/*.cdb.bytes`와 같은 데이터다. CDB 리더의 필드 순서는 데이터 파일 헤더(필드 수·레코드 크기)와 `*.json.txt`의 `typeInfo` 기준으로 맞춘다.
- 서버 DB 드라이버 MySql.Data 8.0.17은 MySQL 8.0.30+의 `utf8mb3`를 지원하지 않아 `Database.Api.PatchUtf8mb3CharsetMapping()`으로 임시 우회 중이다. 드라이버를 올리려면 Google.Protobuf 3.6.1 의존성 정리가 먼저 필요하다.
