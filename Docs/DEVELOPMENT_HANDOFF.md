# 개발 인수인계 — 2026-12-10

## 현재 실행 환경

- 활성 Unity 프로젝트: `/Users/jiwon/UnityProjects/ComGraph_VR_Museum`
- Unity Editor: `6000.3.29f1`, URP 프로젝트
- XR Interaction Toolkit `3.7.0`, OpenXR `1.19.0`
- Unity MCP 연결 확인. 현재 활성 씬은 `Assets/_Museum/Halls/00_Entrance/Entrance.unity`, Play Mode는 꺼져 있음.
- 작업 시작 기준 커밋: `717dd36`; 이번 수정은 `751d424`로 `cg/main`에 반영됨.
- 별도 Desktop 복사본은 미커밋 변경이 많아 이번 작업에서 수정하지 않음.
- 활성 프로젝트에도 기존 미커밋 폰트 에셋, ProjectSettings 및 미추적 FBX `.meta`가 있었음. 이 파일들은 보존함.

## 기존 구현 상태

| 영역 | 확인된 상태 | 비고 |
|---|---|---|
| 입장/등록 | IMPLEMENTED | 손·머리 움직임 확인, 시간 초과 진행, 설문과 번호 등록이 있음. 최초 대사는 현재 “정상적으로 깨어나셨군요” 계열이며 요청된 반복 문구/동일 음성은 별도 음성 제작이 필요함. |
| 중앙홀/네 방문 순서 | IMPLEMENTED | `Docs/INTEGRATION_STATUS.md`에 통합 흐름과 24가지 순서 자동 검증 기록이 있음. |
| BODY | IMPLEMENTED / NEEDS TEST | 확장 손 퍼즐과 기록 연결은 기존 구현. 사용자 요청 위치 조정 여부는 해당 씬/빌더 Inspector 검증이 필요함. |
| ABILITY | PARTIAL | 반응·공 잡기 라운드, 실제/가상 손 보정, 자기평가, 성공률 및 보정 기록이 있음. 별도 시간 보정은 없었음. |
| DO NOTHING | IMPLEMENTED / NEEDS TEST | HMD 방향 기반 60초 관찰, 이탈 종료, 사유 및 시간 기록, 안전 종료가 있음. 플레이어 위치 추적 눈동자는 있었으나 자동 깜빡임/후반 응시 상태는 빠져 있었음. |
| 결과 인포그래픽 | IMPLEMENTED / PARTIAL | 네 종류의 런타임 그래픽, 실제 기록 연결, 4/4 자동 최종 진행이 있음. 진실의 방에는 보존소와 여섯 개의 일반 아카이브 개체가 있지만, 최종 장면에서 이전 개체의 자기인식 응답을 현재 번호와 이어 공개하지는 않음. |
| FINAL REFLECTION | PARTIAL / NEEDS TEST | 미러 마네킹, 양손 확인, 번호 카드, 인간 여부 질문, 엔딩 및 쿠키 흐름이 있음. “정상적으로 작동하고 있습니다” 동일 음성 반복과 이전 개체 서사는 아직 연결되지 않음. |
| 음성 속도/이동 | IMPLEMENTED / NEEDS TEST | 1.0/1.25/1.5/2.0 속도 UI, pitch 보정, 이동 속도 설정(기본 1.8 m/s)이 있음. 실제 Quest 편안함 검증은 별도. |

## 이번 작업에서 수정한 내용

### ABILITY 시간 보정

- `AbilityGame`에 Boost 라운드 한정 시간 보정 옵션을 추가함.
- 조기 입력 버퍼 기본값 `0.20s`, 늦은 입력 창 `0.15s`, 지연 포착 거리 제한 `0.20m`이며 Inspector에서 조정 가능.
- 정상 판정을 먼저 유지하고, 해당 판정이 성립하지 않을 때만 보정 조건을 확인함.
- Basic/Final 라운드와 손 위치 공간 보정 로직은 유지함.
- 공별 로그에 실제 `early`/`late` 적용 종류를 기록하고, 라운드/세션 합계도 저장함.
- 진실의 방 능력 결과에 실제 조기/지연 보정 횟수를 표시하도록 데이터 키를 연결함.

### DO NOTHING 눈 연출

- `ObservationEyes`가 열린 눈 상태에서 3~7초 간격의 불규칙한 짧은 눈 깜빡임을 수행함.
- 화면 전체 점멸은 사용하지 않음.
- 관찰 50초부터 고정 응시를 적용하고, 관찰 종료 시 해제함.
- 기존 HMD 기반 눈동자 추적과 관찰 규칙은 유지함.

## 변경 파일

- `Assets/_Museum/Halls/03_Ability/Scripts/AbilityGame.cs`
- `Assets/_Museum/Halls/04_DoNothing/Scripts/ObservationEyes.cs`
- `Assets/_Museum/Halls/04_DoNothing/Scripts/ObservationGame.cs`
- `Assets/_Museum/Halls/05_TruthRoom/Scripts/TruthRoomController.cs`
- `Assets/_Museum/Halls/05_TruthRoom/Scripts/ResultExhibit.cs`
- `Docs/DEVELOPMENT_HANDOFF.md`

## 검증 결과 및 한계

- MCP에서 Editor 상태를 확인: Unity `6000.3.29f1`, 비컴파일 상태, Entrance 씬, Play Mode 꺼짐.
- 수정 후 Unity MCP 상태에서 컴파일/도메인 재로드 진행 중은 아니었음. Console에는 `HandleUtility.BeginHandles`에서 발생한 `Can't Generate Mesh, No Font Asset has been assigned.` 오류 2건이 보였음. 스크립트 컴파일 오류 스택은 아니며, 원인은 확인되지 않아 기존 미커밋 폰트 변경과 함께 별도 조사 필요.
- 수정한 C# 파일 5개에 Unity MCP standard script validation 실행: 각 파일 errors 0. 분석기에서 Update 문자열 연결 관련 경고 1건씩 보고했으며, 진단에 파일/행 정보가 없어 기존 구간인지 이번 변경인지 구분 불가.
- `Museum/Validate 24 Visit Orders` 실행 결과 PASS: 24개 방문 순서, 중복 완료, 최종 잠금, 조기 종료, 모듈, 누락 데이터, 세션 ID 검사.
- Play Mode 입력·물리 판정은 아직 확인하지 않았음.
- 현재 컴퓨터에서 `adb`를 찾지 못했고 연결 기기도 확인되지 않아 이번 변경의 Quest 설치/실기 검증은 진행하지 못함.
- 아직 Play Mode 시나리오 테스트, Android 빌드, 실제 Quest 3 착용 테스트는 수행하지 않음.
- Unity MCP가 외부 파일 변경 상태를 보고하고 있어, 씬/빌더의 Inspector 참조와 런타임 화면은 별도 확인해야 함.

## 다음 작업

1. Unity에서 ABILITY 컴파일 후 Boost 라운드에서 조기 입력/지연 입력/완전 실패 경계를 확인하고 로그가 정확한지 검사.
2. Quest 3에서 `0.20s`, `0.15s`, `0.20m` 초기값을 조정. 플레이테스트 전에는 확정값으로 보지 않음.
3. 기존 입장/최종 안내 음성을 확인하고 동일한 “정상적으로 작동하고 있습니다” 음성 에셋을 준비한 뒤 최초 등록과 엔딩에 연결.
4. 진실의 방에 가상 이전 개체 기록을 실제 사용자 기록과 분리해 공개할지 씬 구성과 함께 구현.
5. Unity Play Mode 회귀 확인 후 Android 빌드. Quest 착용 테스트는 별도로 기록.

## 음성 제작 필요 항목

현재 확인한 DialogueData에는 최초·최종에 함께 사용할 요청 문구 “정상적으로 작동하고 있습니다”의 동일 녹음이 없음. 기존 다른 대사의 오디오를 문구만 바꿔 연결하면 자막과 음성이 불일치하므로 그렇게 연결하지 않음. 녹음 또는 승인된 동일 M.O.L. 음성 에셋을 확보한 뒤 양쪽 단계에서 같은 AudioClip을 재사용해야 함.
