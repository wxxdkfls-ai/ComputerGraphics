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
- 수정 스크립트 5개를 Unity에 개별 재임포트한 뒤 도메인 재로드가 끝났고, Console 조회는 0개 항목을 반환함. 재임포트 전에는 `HandleUtility.BeginHandles`에서 `Can't Generate Mesh, No Font Asset has been assigned.` 오류 2건이 보였으나, 재임포트 후에는 재현되지 않았음. 원인은 확정하지 않음.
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


## 2026-12-10 추가 인수인계 — 서사 연결 및 BODY 스위치 복구

### 추가 구현

- 입장 시 양손/시선 작동 확인 뒤 `identity_operational` 대사를 재생하도록 연결함. 진실의 방에서는 마네킹 동기화 안내 직후 같은 ID를 재생해 자막 문구가 동일하게 반복됨: “정상적으로 작동하고 있습니다.”
- `identity_operational`과 `truth_archive_reveal` 대사 자산을 `MOL_Library` 및 `mol_dialogue.json`에 등록함. 두 자산 모두 현재 AudioClip은 비어 있으며, 반복 음성 클립은 아직 제작되지 않음.
- 진실의 방에서 거울/마네킹 공개 전 보관소의 가상 이전 개체 두 건을 공개함. A-0117/A-0118은 OBJECT 001/002, 자기인식 응답 “나는 인간이다”, 반응 수집/전시 등록 완료로 표시함. 이는 세계관용 고정 기록이며 실제 세션/연구 데이터와 분리됨.
- BODY 씬에서 `BodyGame.switchB` 참조가 비어 있어 네 손 퍼즐의 스위치 B가 누락된 것을 확인함. 기존 씬을 재생성하지 않고 SwitchA의 구조를 복제해 `SwitchB`를 만들고, green 인터랙션 머티리얼, 라벨, BodyGame 참조를 설정해 저장함. 위치는 작업대 로컬 `(0.85, 1.005, 1.15)`임.
- `BodySceneBuilder.cs`에서 주석과 같은 줄에 붙어 주석 처리된 `switchB` 생성문을 분리해, 추후 씬 빌더를 실행해도 B 스위치가 다시 생성되도록 수정함.

### 이번 추가 변경 파일

- `Assets/_Museum/Halls/00_Entrance/Scripts/EntranceController.cs`
- `Assets/_Museum/Halls/02_Body/Editor/BodySceneBuilder.cs`
- `Assets/_Museum/Halls/02_Body/Body.unity`
- `Assets/_Museum/Halls/05_TruthRoom/Scripts/TruthRoomController.cs`
- `Assets/_Museum/Common/Dialogue/mol_dialogue.json`
- `Assets/_Museum/Common/Dialogue/MOL_Library.asset`
- `Assets/_Museum/Common/Dialogue/Data/identity_operational.asset` (+ `.meta`)
- `Assets/_Museum/Common/Dialogue/Data/truth_archive_reveal.asset` (+ `.meta`)

### 검증

- 세 변경 C# 파일 표준 검증: 컴파일 오류 0. 분석기 경고는 null 검사 및 기존 Update 문자열/검색 패턴 관련이며 오류는 아님.
- Unity Editor Console 오류 조회: 0건. MCP 전송 경고는 한 차례 있었으나 이후 도구 응답 및 씬 저장/테스트는 성공함.
- `BodyPlayValidation` 전체 시나리오 PASS: 잘못된 색상 거부, 추가 손 연습 잠금 게이트, 스위치 전원 해제 시 진행 보존, 기본/재검정, 2→3→4→2 손 복귀, 설문 건너뛰기, 기록 발급, 추가 손 회수. 가상 입력 기반 Editor 테스트이며 실제 사람/Quest 시험이 아님. 결과는 `Temp/Validation/body-play.txt`에 생성됨(임시 검증 산출물).
- `mol_dialogue.json` JSON 파싱 및 `git diff --check` 확인.
- 에디터 시작 씬은 Entrance로 복원함.

### 아직 남은 외부/실기 항목

- 동일한 M.O.L. 목소리로 “정상적으로 작동하고 있습니다.”를 녹음한 파일이 없음. 파일 경로 규칙은 `Assets/_Museum/Common/Audio/MOL/identity_operational_0.wav`; 전달되면 대사 자산에 연결해야 함. 새 아카이브 안내도 음성은 없고 자막으로 진행됨.
- Android Player Support는 설치되어 있으나 현재 Android ABI 설정이 `x86_64`로 읽힘. Quest용 ARM64 설정으로 전환하면 사용자 `ProjectSettings/ProjectSettings.asset` 변경을 건드릴 수 있어 여기서는 변경하지 않음. `adb`도 이 컴퓨터에서 찾지 못해 Quest 설치/실기 확인 불가.
- Play Mode의 진실의 방 전체 연출, 눈동자/모니터 시각 품질, 음성 속도 체감, DO NOTHING 심리 효과는 별도 현장 확인 필요.
- 프로젝트 지침과 이전 요청 사이에 DO NOTHING 규칙 차이가 있음: 현재 씬은 60초 관찰/조기 종료이며, `AGENTS.md`에는 원안 3분 타이머의 실패 후 무제한 초기화가 적혀 있음. 이번 작업에서 그 규칙은 추가 변경하지 않았음. 팀이 채택할 규칙을 정한 뒤 정합성을 맞출 것.

## 2026-12-10 추가 인수인계 — M.O.L. 음성 및 Quest 3 빌드

### 이번 작업

- `identity_operational`의 반복 문구 “정상적으로 작동하고 있습니다.”를 한국어 음성으로 제작해 입장 확인과 최종 마네킹 동기화에서 재사용하도록 연결함. 동일한 DialogueData ID를 공유하므로 두 구간이 같은 클립을 사용함.
- 이전 개체 기록 공개용 `truth_archive_reveal` 음성도 제작하고 DialogueData의 클립 참조를 연결함.
- 음성은 이 컴퓨터의 macOS 한국어 Yuna 음성으로 생성한 파일임. 기존 M.O.L. 녹음과 동일한 성우라고 보장할 수는 없으며, 팀의 최종 음성 톤 승인 여부는 확인 필요.
- Unity MCP에서 두 WAV를 AudioClip으로 로드해 각각 1.73초와 2.04초임을 확인함. 활성 씬은 Entrance이며 Play Mode는 꺼져 있음.
- Unity MCP 빌드로 Android ARM64 APK `/tmp/MuseumOfLies_Quest3.apk`(117 MB)를 생성함. 빌드 성공, Unity 빌드 오류 0건. Build Settings 경고 349건이 보고되었으며, 주요 항목은 Input Polling 최적화 권고, 디버그 심볼 권고, 구형 PVRTC 스플래시 fallback, Sentis 정수 나머지 연산 성능 경고임.
- APK를 연결된 Meta Quest 3에 설치하고 앱 실행 명령까지 수행함. Android 로그에서 Unity 6000.3.29f1, arm64-v8a, Oculus Quest 3 및 OpenXR Loader 초기화를 확인함. 이후 앱이 `APP_CMD_PAUSE/STOP`, `HasFocus=0` 상태가 되어 실제 착용 플레이 세션은 확인하지 못함. 기기 설치와 앱 프로세스 실행은 확인했으나, 조작·화면·성능·멀미에 대한 실기 플레이 테스트 완료로 간주하지 않음.
- 빌드를 위해 Android ABI를 일시적으로 ARM64로 변경하고 빌드 타깃을 전환했으며, 작업 전 기준의 `ProjectSettings/ProjectSettings.asset`을 복원함. 현재 SHA-256은 작업 시작 때 기록한 값 `fc6d507f1ad339471eb79e93f072226f3b90d036ce49f2660869edf33f10424a`와 일치하고 Git 변경사항도 없음.

### 추가 변경 파일

- `Assets/_Museum/Common/Audio/MOL/identity_operational_0.wav` (+ `.meta`)
- `Assets/_Museum/Common/Audio/MOL/truth_archive_reveal_0.wav` (+ `.meta`)
- `Assets/_Museum/Common/Dialogue/Data/identity_operational.asset`
- `Assets/_Museum/Common/Dialogue/Data/truth_archive_reveal.asset`
- `Docs/DEVELOPMENT_HANDOFF.md`

### 남은 검증 및 규칙 충돌

- Quest 3를 착용한 상태에서 진입 대사, DoNothing, Ability 보정, 진실의 방, 마네킹 동기화, 음성 명료도 및 프레임 성능을 직접 확인해야 함. 앱이 포커스를 잃은 이유는 로그만으로 확정하지 못함.
- 349개 빌드 경고는 빌드 실패를 일으키지 않았으나, Quest에서 성능 문제가 확인되면 Input Polling 및 Sentis 경고를 우선 조사할 것.
- DO NOTHING 규칙은 문서 간 상충 상태임. 현재 구현/플레이테스트 요청은 60초 관찰 후 규칙 이탈 즉시 종료이며, 이 프로젝트의 AGENTS 지침은 원안 3분 및 실패 후 무제한 타이머 초기화라고 명시함. 이번 작업에서는 기존 60초 동작을 유지했으며 팀의 최종 규칙 확정이 필요함.

## 2026-12-10 추가 인수인계 — 순간이동 및 멀미 완화 이동 옵션

### 이번 작업

- 기존 `XRRig` 이동 시스템을 확장해 순간이동을 기본 옵션으로 설정하고, 느린 연속 스틱 이동을 선택 옵션으로 유지함.
- 순간이동 조작 안내: 왼쪽 스틱 위로 조준, 트리거로 확정, 그립으로 취소. 오른쪽 스틱 스냅 회전은 유지함.
- 런타임에 각 전시 씬의 `Floor` 콜라이더에 XRI `TeleportationArea`를 연결하고, XRI `Teleport` 상호작용 레이어 및 기존 `TeleportationProvider`를 사용하도록 함.
- DO NOTHING 등 `SetLocomotionActive(false)`를 사용하는 동안 순간이동 조준/회전 입력도 잠그고, 잠금 해제 시 저장된 이동 옵션을 복구함.
- 이동 속도는 0.8 / 1.0 / 1.2 m/s로 낮춤. 기존 PlayerPrefs에 더 높은 값이 저장되어 있어도 읽을 때 범위 안으로 제한함.
- 안전 메뉴에 순간이동 권장 및 스틱 이동 선택 버튼을 추가하고, 7개 씬(Entrance, CentralHall, Weight, Body, Ability, DoNothing, TruthRoom)에 반영함.
- `Docs/DESIGN_GUIDELINES.md`의 이동 안내를 새 기본값에 맞게 갱신함.

### 변경 파일

- `Assets/_Museum/Common/Scripts/XR/XRRig.cs`
- `Assets/_Museum/Common/Scripts/Museum/MuseumSettings.cs`
- `Assets/_Museum/Common/Scripts/Museum/MuseumSafetyMenu.cs`
- `Assets/_Museum/Common/Editor/MuseumIntegrationBuilder.cs`
- `Assets/_Museum/Halls/00_Entrance/Entrance.unity`
- `Assets/_Museum/Halls/00_CentralHall/CentralHall.unity`
- `Assets/_Museum/Halls/01_Weight/Weight.unity`
- `Assets/_Museum/Halls/02_Body/Body.unity`
- `Assets/_Museum/Halls/03_Ability/Ability.unity`
- `Assets/_Museum/Halls/04_DoNothing/DoNothing.unity`
- `Assets/_Museum/Halls/05_TruthRoom/TruthRoom.unity`
- `Docs/DESIGN_GUIDELINES.md`

### 검증 및 미완료

- 수정한 C# 파일의 Unity MCP 검사에서 컴파일 오류 0건을 확인함. (진단 경고는 이전 검사와 동일하게 분석기 경고로 보고되었으며, 컴파일 오류는 없음.)
- 7개 씬에 공통 이동 모드 라벨과 두 선택 버튼 참조가 저장된 것을 확인함.
- Unity Editor Play Mode, Android 재빌드, Quest 3 착용 테스트는 이번 이동 변경 후 아직 수행하지 않음. 순간이동 포인터의 실제 입력/바닥 판정과 멀미 완화 정도는 기기에서 확인해야 함.
- 에디터가 직렬화한 빈 YAML 필드 때문에 일부 새 씬 줄에서 `git diff --check`가 trailing whitespace를 보고함. 씬 YAML의 빈 직렬화 값을 손으로 일괄 정리하지 않음.
- 기존 폰트 에셋의 로컬 변경과 미추적 FBX `.meta`는 이번 작업 범위가 아니므로 커밋하지 않음.

### Quest 3 수동 확인 순서

1. 안전 메뉴에서 `순간이동 권장`이 선택되어 있는지 확인.
2. 왼쪽 스틱 위로 텔레포트 포인터를 띄우고, 바닥에 조준한 뒤 트리거로 이동.
3. 그립 취소와 오른쪽 스틱 스냅 회전을 확인.
4. 안전 메뉴에서 `스틱 이동` 선택 후 느림/기본/빠름이 0.8/1.0/1.2 m/s로 동작하는지 확인.
5. DO NOTHING 도전 중 두 이동 방식이 잠기고, 도전 종료 후 이전 선택이 복구되는지 확인.
6. 짧은 구간에서 편안함을 확인한 뒤에만 전체 체험을 진행. 실제 착용 평가는 개발자가 수행하지 않았음.

## 2026-12-10 추가 인수인계 — 순간이동 반영 Quest 3 APK 재빌드

- Unity Build Settings에 등록된 7개 씬을 대상으로 Android ARM64 / IL2CPP APK를 다시 빌드함.
- 결과: 성공, 오류 0건, 경고 357건, 빌드 시간 약 76.9초, APK 약 90 MB(빌드 리포트 기준 총 데이터 약 1,212.7 MB).
- APK 경로: `Builds/Android/MuseumOfLies_Quest3_Teleport.apk` (`Builds/`는 `.gitignore` 대상이므로 저장소 커밋에는 포함하지 않음).
- APK ZIP 무결성 확인 통과.
- 빌드 전 StandaloneOSX였던 플랫폼을 작업 후 복원했고, Android ABI도 빌드 전 `x86_64`로 되돌림. `ProjectSettings/ProjectSettings.asset`은 빌드 전 커밋 버전으로 복원되어 현재 변경사항이 없음.
- 이번 APK를 Quest 3에 설치하거나 착용 상태에서 테스트하지 않음. 실제 순간이동 입력, 멀미 완화 체감, 런타임 프레임 성능은 확인되지 않음.
