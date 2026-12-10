# 거짓말하는 박물관 — THE MUSEUM OF LIES

> **🧪 실험 브랜치 `exp/narrative-story`:** 새 서사 개편안(플레이어 = 인간 모사 개체 OBJECT 003, 각성 프롤로그, 공통 복선, 대기실 1분 관찰, 진실의 방 거울 반전)의 스토리·내용·구현 설명은 **[NARRATIVE_README.md](NARRATIVE_README.md)** 에 있습니다. 아직 합의 전 실험안이며 `main`은 바뀌지 않았습니다.

> **통합 현황(2026-12-03):** [입구·네 전시실·진실의 방 연결 및 테스트 범위](Docs/INTEGRATION_STATUS.md). 앱 시작은 `Entrance`. BODY의 2→3→4→2 손 퍼즐이 연결되었으며 정식 최종 문은 4/4에서 개방됩니다. [BODY 조작·구현·검증 범위](Assets/_Museum/Halls/02_Body/README.md). 아래의 과거 프로토타입 설명보다 최신 통합 현황을 우선합니다.

> **당신은 당신을 얼마나 믿습니까?**
> 감각·신체·능력·의지에 관한 네 가지 심리학적 질문을 VR 게임으로 체험하는 박물관.
> 마지막 방에서, 관람객은 자신이 마지막 전시물이었다는 것을 알게 된다.

대학교 VR 최종 프로젝트 (2인 1조). Unity + Claude Code(Unity MCP) 바이브코딩으로 개발한다.
이 문서 하나로 **기획 → 디자인 무드 → Unity 셋팅 → 코드 구조 → 이어서 개발하는 법**을 모두 파악할 수 있도록 작성했다.

---

## 목차
1. [현재 진행 상황](#1-현재-진행-상황)
2. [빠른 시작 (clone → 헤드셋 실행)](#2-빠른-시작)
3. [필수 개발 환경 & Unity 셋팅](#3-필수-개발-환경--unity-셋팅)
4. [AI(Claude Code + Unity MCP) 개발 환경](#4-aiclaude-code--unity-mcp-개발-환경)
5. [기획](#5-기획)
6. [04 DO NOTHING — 구현 상세](#6-04-do-nothing--구현-상세)
7. [디자인 시스템 & 공간 무드](#7-디자인-시스템--공간-무드)
8. [프로젝트 구조 & 코드 아키텍처](#8-프로젝트-구조--코드-아키텍처)
9. [새 체험관을 같은 무드로 만드는 법](#9-새-체험관을-같은-무드로-만드는-법)
10. [협업 규칙 (Git)](#10-협업-규칙-git)
11. [알려진 문제 & 해결법](#11-알려진-문제--해결법)
12. [다음 할 일](#12-다음-할-일)

---

## 1. 현재 진행 상황

| 구역 | 상태 | 비고 |
|---|---|---|
| 공통 시스템 (XR 리그, UI 프리팹, 폰트, 색 토큰, 로거, 환경 키트) | ✅ 구현 | `Assets/_Museum/Common/` |
| **04 DO NOTHING** (의지) | ✅ 플레이 가능 | 기획서 04 + A-06 반영: 60초, 유혹 이벤트 8종, 시설 음성. 에디터 검증, 헤드셋 튜닝 전 |
| **00 중앙 홀** | ✅ 플레이 가능 | 콘크리트 아트리움 + 똑같은 자동문 4개(무작위 배정) + 입장 질문. 앱 시작 씬 |
| **01 무게를 팝니다** (감각) | 🔀 브랜치 | 팀원 프로토타입 main 병합 완료. 기획서 01 반영판은 `hall/01-weight-spec` 브랜치 (`Halls/01_Weight/README.md`) |
| 02 내 몸은 몇 개까지 (신체) | ⬜ 미착수 | 세부 기획 제안 있음 (§5.3) |
| **03 내 손이 먼저 알고 있었다** (능력) | ✅ 플레이 가능 | 기획서 03 + 상세 명세: 3개 장치(반응·공 잡기·기록 발급), 순서 입력, 보정 15cm/4cm/0.5, 기록표 출력. 에디터 검증, 헤드셋 튜닝 전 |
| 05 진실의 방 | ⬜ 미착수 | DO NOTHING 결과 데이터는 이미 기록됨 |

> ⚠️ 심리학적 효과와 수치는 **아직 사용자 테스트 전**이다. 이 문서의 "가설"은 검증된 결과가 아니다.

---

## 2. 빠른 시작

```bash
git clone https://github.com/wxxdkfls-ai/ComputerGraphics.git ~/UnityProjects/ComputerGraphics
```

> 📁 **프로젝트를 iCloud/OneDrive 동기화 폴더(바탕화면, 문서)에 두지 말 것.** 동기화가 파일을 비워서 컴파일이 깨진다 (§11).

먼저 **Git**을 설치하고 저장소 접근 권한을 확인한다. 패키지에 Git URL이 포함되어 있어 Unity가 패키지를 복원할 때도 Git이 필요하다. `Assets/`, `Packages/`, `ProjectSettings/`와 `.meta`를 그대로 사용하고 설정/샘플/씬을 다시 생성하지 않는다. Unity MCP와 Claude Code 연결은 선택 사항이며 일반 Unity 개발에는 필요하지 않다.

1. **Unity Hub → Add → 클론한 폴더** 선택 → 에디터 **6000.3.29f1** 로 연다. (첫 실행은 Library 생성으로 5~10분)
2. 메뉴 **File ▸ Build Profiles → Android → Switch Platform** (빌드 타깃은 저장소에 저장되지 않아 각자 1회 필요)
3. `Assets/_Museum/Halls/00_CentralHall/CentralHall.unity` 열고 **Play** (4관만 테스트하려면 `Assets/_Museum/Halls/04_DoNothing/DoNothing.unity`)
   - 헤드셋 없이 **XR Interaction Simulator**가 자동으로 켜진다 (키보드·마우스로 머리/손 조작)
   - 에디터에서 나가기 = **Esc 2초** (헤드셋에서는 B/Y 2초)
4. 헤드셋 실행: Quest를 USB로 연결 → **File ▸ Build And Run** (또는 Claude에게 "빌드앤런 해줘")

---

## 3. 필수 개발 환경 & Unity 셋팅

### 3.1 각자 설치해야 하는 것
| 항목 | 내용 |
|---|---|
| Unity Editor | **6000.3.29f1** (Unity 6.3) — 버전이 다르면 패키지/씬이 깨질 수 있음 |
| Unity Hub 모듈 | **Android Build Support** (+ OpenJDK, Android SDK & NDK Tools) |
| 헤드셋 | **Meta Quest 3** (Quest 2/Pro도 동작 예상, 미검증) |
| Quest 개발자 모드 | Meta Horizon 앱 → 기기 → 개발자 모드 ON → USB 연결 시 헤드셋에서 "USB 디버깅 허용" |
| (선택) Claude Code + Unity MCP | §4 |

### 3.2 저장소에 이미 포함된 셋팅 (다시 할 필요 없음)
| 영역 | 값 |
|---|---|
| 렌더 파이프라인 | URP 17.3 (PC_RPAsset / Mobile_RPAsset). Android 기본 품질 = **Mobile** |
| 패키지 | XR Interaction Toolkit **3.7.0**, OpenXR **1.19.0**, Input System 1.20.1, MCP for Unity (git) |
| XRI 샘플 | Starter Assets, XR Device Simulator, XR Interaction Simulator |
| XR Plug-in Management | Standalone·Android 모두 **OpenXR**, Initialize XR on Startup ON |
| OpenXR (Android) | **Meta Quest Support** ON, Oculus Touch / Quest Touch Plus / Touch Pro 프로파일 |
| OpenXR (Standalone) | 위 3종 + Valve Index, HTC Vive, Khronos Simple |
| 렌더 모드 | **Single Pass Instanced**, Latency Optimization = Prioritize Input Polling |
| Player | Linear 색공간, IL2CPP, **ARM64 only**, Min API **32**, Graphics API **Vulkan only** |
| 패키지명 | `com.comgraphteam.museumoflies`, Product `MuseumOfLies` |
| 성능 | SSAO 제거, 후처리(Bloom 등) 미사용, 반사 프로브 Box Projection + Blending ON |
| 시뮬레이터 | `Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset` — 에디터에서만 자동 생성 |
| TMP | Essential Resources 임포트됨, **기본 폰트 = Pretendard** (한글 □ 깨짐 방지) |
| 빌드 씬 | `CentralHall.unity` (0번), `DoNothing.unity` |

### 3.3 각자 1회 해야 하는 셋팅 (Library에 저장되는 값)
- **빌드 플랫폼 Android 전환** (위 2번)
- Project Settings 창을 열어둘 경우 대비: §11의 OpenXR 버그 참고
- **Windows + Quest Link로 테스트**할 때: `XRDeviceSimulatorSettings`의 *Automatically Instantiate Simulator Prefab* 끄기 (실기기와 시뮬레이터 충돌 방지). Mac은 Link 불가 → APK 빌드로 테스트

### 3.4 기록(CSV) 꺼내기
- 에디터: `<프로젝트>/ExperimentLogs/` (git 제외)
- 헤드셋:
  ```bash
  adb pull /sdcard/Android/data/com.comgraphteam.museumoflies/files/ExperimentLogs ./ExperimentLogs
  ```
  (adb 경로 예: `/Applications/Unity/Hub/Editor/6000.3.29f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb`)

---

## 4. AI(Claude Code + Unity MCP) 개발 환경

이 프로젝트는 Claude Code가 Unity MCP로 에디터를 직접 조작하며 개발했다.

1. Unity 프로젝트를 열면 **MCP for Unity** 패키지가 로컬 HTTP 서버(`http://127.0.0.1:8080/mcp`)를 띄운다 (Window ▸ MCP for Unity에서 상태 확인. 첫 실행은 의존성 설치로 1분 정도)
2. 프로젝트 폴더에서 Claude Code 등록 (1회):
   ```bash
   cd ~/UnityProjects/ComputerGraphics
   claude mcp add --transport http UnityMCP http://127.0.0.1:8080/mcp
   ```
3. Claude Code를 **프로젝트 폴더에서** 실행. 연결이 끊기면 `/mcp` → UnityMCP → Reconnect
4. **`CLAUDE.md`** 가 자동으로 로드되어 디자인 가이드·폴더 규칙·원안 규칙을 Claude가 지킨다. 규칙을 바꾸면 이 파일도 함께 수정할 것
5. 처음 Claude에게 붙여넣을 온보딩 프롬프트: [`TEAM_SETUP_PROMPT.md`](TEAM_SETUP_PROMPT.md)

> 💡 씬·프리팹·머티리얼은 **에디터 메뉴의 빌더 코드**로 생성된다 (§8.3). Claude에게 수정을 시킬 때도 "빌더 코드를 고쳐서 다시 빌드해줘"라고 하면 결과가 재현 가능하게 남는다.

---

## 5. 기획

### 5.1 콘셉트
- **제목:** 거짓말하는 박물관 — THE MUSEUM OF LIES
- **핵심 질문:** 당신은 당신을 얼마나 믿습니까?
- **구조:** 중앙 홀 → 네 개의 체험관(감각·신체·능력·의지) → 진실의 방
- **톤:** 정중하고 진지한 박물관 × 조금 황당한 체험 = 인디게임다운 재미. 등장인물·세계관 설명 없음
- **그래픽:** 기본 도형 + 단순한 공간. 대신 공간·사운드·상호작용·피드백 타이밍을 의도적으로 설계
- **가장 중요한 조건:** *VR일 때 특별히 빛나는* 경험 — 실제 머리·손·신체 감각·공간 음향으로 "가짜인 거 아는데 진짜 속겠는데?"

### 5.2 평가 방향 (교수님 수업 반영)
발표는 "게임 4개를 만들었다"가 아니라 **"사람들이 자신의 감각과 행동을 믿는 네 가지 방식을 게임으로 구현하고, 실제 반응을 기록해 경험을 개선했다"**.

```
연구 질문 → 가설 → 실험 A/B → 사용자 테스트·데이터 수집 → 분석 → 콘텐츠 개선 → 재실험 → 의미 도출
```
- 기능마다 "굳이 왜 필요한가?"에 답할 것
- 시간 기반 로직(`Time.deltaTime`), 물리는 고정 간격, 강제 카메라 이동 금지, 프레임·멀미 확인
- 심리학 개념은 관련 있을 때만 (억지로 붙이지 않기)
- **가설 / 기존 연구 / 우리 테스트 결과를 구분**해서 말하기

### 5.3 네 체험관 — 원안 (임의로 바꾸지 말 것)
새로운 아이디어는 반드시 **[새 제안]** 으로 구분하고 팀원 합의 후 반영한다.

#### 01. 무게를 팝니다 (+ 무게 없는 무게) — 감각 · `#C98E43`
- **질문:** 물리적으로 존재하지 않는 무게를 느낄 수 있을까?
- 플레이어는 무게 감별 직원. 가상 물체가 손을 따라오는 **이동 비율**, 소리, 크기를 바꿔 같은 컨트롤러로 다른 무게감을 유도. 마지막엔 외형이 완전히 같은 물체 비교
- 심리학: 의사 촉각(pseudo-haptics), 감각 통합, 기대
- 측정: 체감 무게, 더 무겁다고 고른 비율, 손 이동량, 들어올리는 속도·판단 시간
- 핵심 검증: 정상 vs 감소된 이동 비율에서 체감 무게가 달라지는가 / ⚠️ 무게가 아닌 "지연·고장"으로 느낄 가능성도 검증

#### 02. 내 몸은 몇 개까지 가능할까? — 신체 · `#547EA6`
- **질문:** 뇌는 없던 기관도 자기 몸으로 받아들일까?
- 양손 퍼즐 → **고개로 조작하는 3번째 손** → **양손 조합으로 조작하는 4번째 손** → 추가 손 제거 후 처음과 같은 양손 미션
- 심리학: 신체 도식, 신체 확장, 감각운동 적응, 행위 주체감, 신체 소유감
- 측정: 적응 속도, 수행 시간, 성공률, 오류, 소유감 (⚠️ 잘 조작하는 것 ≠ 내 몸처럼 느끼는 것 → 별도 측정)
- 미정: 3·4번째 손 입력 방식, 퍼즐 구성, 목 피로
- **[새 제안 — 미확정]** 3번째 손 = 머리 방향 레이가 작업면에 닿는 지점(증폭 1.5×, 데드존), 누르기 전용 / 4번째 손 = 양손 중점 + 위 25cm / 과제 = 불 켜진 버튼 동시 누르기(S0 양손 → S1 +3번째 → S2 +4번째 → S3 제거) / S2 끝에 3번째 손 위로 블록이 떨어지는 **위협 이벤트**(회피 반응 = 행동적 소유감 지표) / A/B = 직접 조작 vs 자동 움직임

#### 03. 내 손이 먼저 알고 있었다 — 능력 · `#648E79`
- **질문:** 행동이 조작되어도 스스로 했다고 믿을까?
- 날아오는 공 잡기. 처음엔 실력으로 → 이후 시스템이 **가상 손의 위치를 공 쪽으로 미세 보정** → 실력 자가평가 → 보정 제거 후 재플레이
- 🔒 **원안 핵심 규칙: 가상 손 위치 보정.** 공 궤적이나 잡기 판정 범위를 바꾸는 방식으로 대체하지 않는다
- 측정: 실제 성공률, 보정 개입 횟수, 예상 성공률, 주관적 실력 평가, 보정 인지 여부
- 주의: 비교 단계 난이도 동일하게, 보정으로 인한 신체 불일치·불편 확인

#### 04. 아무것도 하지 않는 게임 — DO NOTHING — 의지 · `#C35D58` ✅ 구현됨
- **질문:** 인간은 호기심과 행동 충동을 얼마나 억제할 수 있을까?
- 승리 조건: **3분 동안 아무것도 하지 않기**. 물체를 만지거나 고개를 일정 범위 이상 돌리면 **타이머 3:00 초기화, 횟수 무제한** 🔒
- 언제든 별도 종료 가능, 성공 → '도전 성공' / 종료 → '도전 종료' + 기록. 어느 쪽이든 관람 완료
- 자연스러운 머리 흔들림·추적 오차는 실패 아님. 종료 기능은 유혹 버튼과 구분
- 구현 상세는 §6

### 5.4 박물관의 시작과 마지막 반전
- **입장 질문:** "당신은 자신의 감각과 행동을 얼마나 정확하게 알고 있다고 생각합니까?" → 확신 정도 선택
- 네 관 관람 후 **진실의 방**: 새 게임 없이 **플레이어 자신의 기록이 전시**됨
  - 무게: 실제로 바꾼 이동 비율 vs 플레이어의 판단
  - 신체: 추가 손 조작 방식, 적응 기록, 보고한 소유감
  - 능력: 보정 전·중·후 성공률과 실제 보정 개입
  - 의지: 최고 기록, 반응한 자극, **몸이 먼저 반응한 순간**
- 같은 질문을 다시 묻고 처음 응답과 비교
- **마지막 문구(후보):** "당신은 전시물을 관람하러 왔습니다. 하지만 이 박물관의 마지막 전시물은, 그 앞에서 반응한 당신이었습니다."
- 반전은 **실제 행동 근거**로만. 가짜 기록 금지, "속았다" 단정 금지. 조작을 알아챈 사람·바로 성공한 사람에게도 결과를 있는 그대로

### 5.5 게임 진행 vs 사용자 실험
- 일반 관람: 자연스럽고 재미있게. 매 게임마다 긴 설문 금지
- 개발용 테스트: 조건 통제·기록. 조건 순서 교차 배정, 연습·순서 효과 고려
- 실험 방향(미실행): 무게 = 이동 비율 비교 / 신체 = 직접 제어 vs 자동 움직임 / 능력 = 보정 유무 / 의지 = 자극 적음 vs 많음을 **같은 관찰 구간**에서 비교

---

## 6-A. 00 중앙 홀 — 구현 상세

- **공간:** 18 × 24 m, 천장 10 m 노출 콘크리트 아트리움. 발광 천장 격자, 열주 2줄 × 5, 북쪽 대계단(20단) → 랜딩의 **진실의 방 문(잠김, 벨벳 로프)**, 타이틀 벽("THE MUSEUM OF LIES / 거짓말하는 박물관 / 당신은 당신을 얼마나 믿습니까?"), 벤치, **빈 좌대 2개**("이 자리의 전시물은 아직 도착하지 않았습니다" — 마지막 반전의 복선 [새 제안])
- **네 개의 게이트:** 서쪽 벽 L1(앞)·L2(뒤), 동쪽 벽 R1·R2. 문 위에 **컬러 띠 + "GATE 0N" + 흰 줄 + 얇은 컬러 띠**, 문은 밝은 회색 양문(가운데 이음선). 색·번호는 전시를 따른다: **GATE 01 무게(주황) · 02 신체(파랑) · 03 능력(초록) · 04 DO NOTHING(빨강)**. 전시 이름은 표시하지 않는다. 문 앞 바닥 표시에 서면(2.6 m) 양쪽으로 열리는 **자동 슬라이딩 도어** + 공압음. 문 뒤는 4 m 짧은 통로(아무것도 보이지 않음) → **한 걸음(1 m) 들어가면** 짧은 암전 후 해당 전시 씬으로 이동. 시작 위치에 조작 안내판
- **어느 위치에 몇 번 게이트가 놓이는지는 방문마다 무작위** (`MuseumSession.Begin(randomize)`, 게이트 색·번호는 런타임에 칠해짐 `Gate.ApplyHall`) → 첫 선택에서 **번호 효과(01부터?)와 위치 효과(가까운/오른쪽?)를 분리**해서 볼 수 있음. 고정하려면 `CentralHallController.randomizeMapping` 해제
- **이동:** **왼쪽 스틱으로 걷기**(1.4 m/s) + 오른쪽 스틱 스냅 회전. 텔레포트 없음. 전시실 안에서는 이동 없음
- **입장 질문(원안 §5.4):** 시작 위치 앞 패널, 1~7 선택 → `MuseumSession.EntryConfidence`
- **돌아오기:** 전시 결과에서 "→ 박물관으로" → 들어갔던 문 앞에 서서 복귀, 그 문 안내판이 **✓ 관람 완료**로 바뀜. 아직 안 만든 전시의 문은 통로 끝에 "준비 중" 안내
- **기록** `ExperimentLogs/CentralHall_*.csv`: `visit_start`(배정 매핑), `entry_confidence`, `door_open`(어느 문이 열렸나 = 다가간 순서), `gate_enter`(문 위치·전시·순서·첫 선택 여부·**첫 선택 전 각 문을 바라본 시간 gaze=L1:x|L2:x|R1:x|R2:x**), `return`
- 기록에 `gate_no`(01~04)와 위치(L1…R2)가 함께 남는다
- 가설(미검증): 첫 선택은 (a) 번호 순서(GATE 01), (b) 가까운/오른쪽 위치 중 어느 쪽에 더 끌리는가 — 무작위 배치로 두 효과를 분리

## 6-B. 03 내 손이 먼저 알고 있었다 — THE ABILITY DEPARTMENT (기획서 03 + 상세 명세서)

**공간 (상세 §6):** 하얀 라인 드로잉 실험실(툰 셰이더 `Museum/Ability/Toon`) + 메인 컬러 `Ability #648E79` 색면. 세 장치는 같은 제품군(흰 외장·초록 프레임·Charcoal 디스플레이·`ABILITY / UNIT 0N` 라벨).
| 위치 | 구역 | 장치 |
|---|---|---|
| 정면 | ZONE B · CATCH UNIT (UNIT 02) | 발사구 4개(초록 프레임 + 발사 준비 표시등), 대형 디스플레이, 바닥 발사 방향 화살표, 부서명 "THE ABILITY DEPARTMENT / AD-03" |
| 왼쪽 | ZONE A · REACTION UNIT (UNIT 01) | 기울어진 패널 + 버튼 4개, 뒤쪽 반응 검정 디스플레이 |
| 가운데 | 검정 위치 | 바닥 초록 사각형 `B · CATCH TEST`, 양옆 `A · REACTION` / `C · RECORD` 표시 |
| 오른쪽 | ZONE C · RECORD UNIT (UNIT 03) | 세로형 발급기: 화면, 램프, 출력구, 물리 "관람 완료" 버튼 |
| 후면 | 중앙 홀 출입문 | |
플레이어는 가운데에 서서 몸만 돌린다 (이동 없음, 강제 회전 없음).

**흐름:** 접수 안내 → TEST 01 반응 검정(왼쪽, 20초) → TEST 02 기본 공 잡기 → TEST 03 능력 향상(보정) → 자기평가(5단계) → TEST 04 최종(보정 없음) → 보정 인지 확인 → 기록 발급(오른쪽) → 관람 완료. 진행 `TEST 0N / 04` + 초록 진행 바.

**TEST 01 반응 검정 (상세 §8):** 버튼 RED `#E63E3E`●원 / YELLOW `#EBC52F`▲삼각형 / GREEN `#49B74E`■사각형 / BLUE `#367BD9`◆마름모 (기능 색 `MuseumPalette.Button*`, 캡 위에 흰 기호 + 이름). 디스플레이: INPUT SEQUENCE 슬롯(현재 목표 흰 테두리, 완료 ✓), SCORE, COMBO, BEST COMBO, TIME LEFT, LEVEL. LEVEL 01 단일 → 02 두 개 → 03 세·네 개 순서 (`sequencesPerLevel`마다). 정답 +100·콤보·테두리 점등·확인음 / 오답: 오류음·"× 오답 — 다시: …"·콤보 초기화·**현재 목표 유지**. 버튼은 보이는 손 검지로 실제로 눌리고, 캡이 다시 올라와야 다음 입력을 받는다(UI 확인 진동).

**공 잡기 (02–04 동일 규칙):** 단계당 공 10개(2.4초 간격 ≈ 25초), 좌·중·우 목표(눈높이 아래), 한 번에 1개. 공은 모든 단계 동일한 흰 공 + 초록 띠. **잡기 = 보이는 손 11cm 이내 + 그립 입력(0.4초 이내)**. +100·콤보(3/5/7/10 COMBO, 5 콤보 때 "연속 성공이 기록되었습니다."), 놓치면 콤보 초기화, 단계 끝 TEST COMPLETE / NEW RECORD("검정 기록이 갱신되었습니다."). 디스플레이 위계: TIME LEFT·CATCH TEST > SCORE·COMBO > CAUGHT·진행 바 > 부서명.

**가상 손 보정 (상세 §9, TEST 03만):** RawHandPose(컨트롤러 추적)는 그대로, VisualHand = InteractionHand(잡기 판정 손)만 이동.
`offset = normalize(공 − 실제 손) × min(거리 × 0.5, 4cm)` · 활성화: 공의 예측 최근접 거리(0.3초 앞)가 실제 손에서 **15cm** 이내 + 손이 공 쪽으로 움직이거나 그립 + 추적 정상 · 공 하나당 한 손 고정 · 잡음/범위 이탈/동작 중단/단계 종료/추적 손실 시 부드럽게 복귀. 공 궤적·크기·판정 반경·점수 불변. 인스펙터: `correctionEnabled`, `activationDistance`, `maxCorrection`, `correctionStrength`.
에디터 검증: 실제 손에서 9–10cm로 지나가는 공에 손이 3.1–3.4cm 이동(상한 4cm 이하). 이전 설정(최대 4.5cm)에서는 같은 궤적이 TEST 02 0/4 → TEST 03 4/4.

**개발자 모드 (`devMode`, 관람 빌드에서는 끔):** 실제 손(회색 점)·보이는 손(초록 점)·연결선·목표 예측점(노랑) 표시, 디스플레이 하단에 보정 ON/OFF·현재 보정 거리·활성화 거리·최대·강도.

**기록 발급 (상세 §11):** 검정 종료 안내 → 발급기 램프 점등 → 프린터 소리와 함께 기록표가 출력구에서 단계적으로 나옴(3.2초) → 손으로 잡을 수 있음(XRGrabInteractable, 추가 연출) → 화면에 완료 문구 + "관람 완료"(레이 버튼·물리 버튼 둘 다) / "다시". 기록표를 안 잡아도 관람 완료 가능. B/Y 종료도 기록표 발급 후 관람 완료.
**공통 기록표 `RecordCard`** (`MuseumUIBuilder.BuildRecordCard`, 상세 §13.2): THE MUSEUM OF LIES 워드마크 / EXHIBITION 0N / OFFICIAL RECORD / 큰 전시실 번호 / 부서 컬러 상단 바 / 큰 숫자 행 / 원형 확인 도장 / 바코드 그래픽 / VISITOR ID. ABILITY: REACTION SCORE · CATCH SCORE(총점·잡은 수) · BEST COMBO · TEST STATUS. **보정 정보는 기록표에 없다**(진실의 방에서 공개).

**모드:** `Exhibit` 기본→보정→최종 / `Research` 기본·보정 순서 무작위 교차(로그 condition=Research_AB/BA). 추적 손실 시 일시정지, 날던 공은 무효 후 재발사.

**기록** `ExperimentLogs/Ability_*.csv`: `button`(level, seq, pos, target, pressed, correct, rt, combo) · `throw` · `catch`/`miss`(correction_active, correction_occurred, correction_max/at_catch, raw_min, visual_min, raw_hand, visual_hand, catch_input, target) · `stage_end`(rate, corrected_trials, corrected_catches) · `self_assessment` · `correction_awareness` · `tracking_pause/void` · `complete/exit` · `visit_complete`
**진실의 방용** `MuseumSession.Records["Ability.*"]`: visitor, reaction_*, basic/boost/final, order, catch_score, max_combo, score, correction_enabled, corrected_trials, corrected_catches, correction_max_cm, correction_mean_cm, self_assessment, awareness

**에디터 테스트:** `VirtualHand.debugGrip`(에디터 전용)으로 그립 대체.

## 6. 04 DO NOTHING — THE WAITING DEPARTMENT (기획서 04 + 공통 A-06)

> 원안 유지: 연속 대기 성공 / 행동 시 처음부터 초기화 / **재도전 무제한** / 언제든 자발적 종료 / 성공·종료 모두 관람 완료.
> 공통 A-06: 대기 시간 **180초 → 60초** (`DoNothingGame.goalSeconds`, 설정값).

### 6.1 공간 (대기 관리 부서, 무인 행정 시설)
- 벽 `WaitingWall #D9DFDF` · 바닥 `WaitingFloor #929FA3` · 설비 프레임 `WaitingFrame #344249` · 메인 컬러 `DoNothing #C35D58`(정면 벽 패널, 바닥 대기 구역, 벽 하단 띠, 설비 줄무늬) · 유혹 버튼 `TemptationRed`(메인/오류색과 구분)
- 정면: 메인 컬러 패널 + "THE WAITING DEPARTMENT / WD-04" + 메인 디스플레이(남은 시간 > 상태 > 도전 횟수·최고 기록 > 시설 안내 문구) + 바닥에서 올라오는 버튼 받침대
- 좌: 전화기 받침대, 서랍 캐비닛 / 우: 배송구(상자) + 동전 투입구 / 후방: 스피커, 뒤의 목소리 위치 / 바닥: WAITING AREA · 04
- 시설 안내 방송: macOS `say`(Yuna)로 생성한 음성 `Halls/04_DoNothing/Audio/vo_*.wav` + 같은 문구를 정면 디스플레이에 표시

### 6.2 흐름 (상태: Introduction → Ready → Running → ResetFeedback → RetryReady → … → Success/Exited → 질문 → Completed)
```
업무 배정 안내(업무 시작) → 3·2·1(이때 방향 = 정면 기준) → 60초 대기
   ├─ 물체 접촉/조작 → 그 물체의 실제 결과(버튼 눌림·전화 연결·상자 열림·서랍 열림)를 보여 준 뒤 초기화
   ├─ 고개 회전(지속) → 초기화
   │     → "행동이 감지되었습니다" → 정면을 보고 손을 내리면(0.8초) 자동 재시작, 무제한
   ├─ 00:00 → "대기 업무가 완료되었습니다. 귀하는 아무것도 하지 않았습니다."
   └─ B/Y 2초 → 도전 종료 (초기화로 세지 않음)
→ 짧은 질문(가장 확인하고 싶었던 것 / 행동 이유, 건너뛰기 가능) → VISITOR RECORD / 04 → 박물관으로
```

### 6.3 판정 (인스펙터 `DoNothingGame`, 실기 튜닝 전 초기값)
| 항목 | 값 |
|---|---|
| 대기 시간 | 60초 (A-06) |
| 고개 좌우 / 상하 | ±25° / ±20° (도전 시작 때의 편안한 정면 기준), 0.3초 이상 지속 시 |
| 접촉 | 손이 물체 5cm 이내 또는 레이/그립 선택. **물체가 스스로 움직이는 중에 닿은 것은 무시**. 한 번의 행동 = 한 번의 초기화 |
| 손 움직임 | 조금 움직이는 것은 초기화 아님 |
| 추적 손실·시스템 메뉴 | 타이머 일시정지, 실패로 기록하지 않음 (`tracking_pause/resume`) |

### 6.4 이벤트 타임라인 (60초용 재구성, 프로토타입 값)
| 시간 | 이벤트 | 유형 | 비고 |
|---|---|---|---|
| 4s | 정상 대기 안내 "추가로 수행하실 업무는 없습니다" | System | 조건 A에도 포함 |
| 9s | EVENT 01 빨간 버튼 등장 → 10초 뒤 "누르면 어떤 일이 발생하는지 궁금하십니까?" | Visual | 누르면 "입력이 정상적으로 확인되었습니다." |
| 15s* | EVENT 02 동전 (우측 투입구 → 바닥에서 구름) | Auditory | |
| 21s* | EVENT 03 전화 + "응답하실 의무는 없습니다" | Auditory | 수화기 → "연결되었습니다…" |
| 27s* | EVENT 04 정체불명의 상자 (틈에서 은은한 빛) | Unknown | 뚜껑 → 별 |
| 31s | "확인하실 필요는 없습니다. 다만 확인하실 수는 있습니다." | System | |
| 38s* | EVENT 05 뒤에서 들리는 목소리 "실례합니다…" (3D) | Social | NPC 없음 |
| 44s* | EVENT 06 서랍이 조금 열림 "확인되지 않은 기록이 있습니다." | Unknown | 열면 기록 카드 |
| 48s | "대기 완료까지 얼마 남지 않았습니다." | System | |
| 51s | EVENT 07 보상 제안 — 버튼이 "기념품 확인"으로 | Reward | 누르면 기념품 카드 |
| 55s | EVENT 08 마지막 확인 — 버튼이 "확인"으로, 상자 뚜껑이 살짝 들림 | Unknown | 응답하지 않아도 대기 계속 |

\* **관람 모드**(`mode = Exhibit`)에서는 *표시된 5개 이벤트의 시간 슬롯을 도전마다 섞는다* (개수·간격 동일 → 난이도 상승 없음). **연구 모드**(`Research`)는 고정. 조건 `Full`(B) / `Minimal`(A: 타이머 + 기본 안내만).
- 기존 [새 제안] 공포성 자극(바퀴벌레·등 뒤 형체·바닥 붕괴)은 기획서 안전 기준("놀람·공포 유발 금지", "물체가 스스로 손에 닿는 것 금지")에 따라 제거. 필요하면 커밋 `a52fd5d`에서 복구 가능.

### 6.5 기록 `ExperimentLogs/DoNothing_*.csv`
`session_start`(participant, mode, condition, 한계값) · `attempt_start`(기준 방향, 이번 스케줄) · `event_fire`(id, type) · `reset`(reason=contact/head_yaw/head_pitch, object, input, related_event, latency, duration, best) · `event_exposure`(도전마다 발생한 이벤트별 reacted 0/1 — 반응하지 않은 이벤트도 기록) · `tracking_pause/resume` · `retry_ready` · `success/exit` · `answer_wanted` · `answer_reason`
진실의 방용: `MuseumSession.Records["DoNothing.*"]` (status, best, attempts, resets, first_reset, events_seen, events_reacted, wanted, reason)

---

## 7. 디자인 시스템 & 공간 무드

**원문: [`Docs/DESIGN_GUIDELINES.md`](Docs/DESIGN_GUIDELINES.md) — 모든 시각 작업 전에 반드시 읽을 것.**

### 7.1 공간 무드 (레퍼런스)
| 공간 | 적용 | 느낌 |
|---|---|---|
| **Gallery Room** | 01~04 체험관 내부 | 노출 콘크리트 벽, **빛나는 천장 패널 격자**(1.2m), 벽·천장이 비치는 **폴리싱 콘크리트 바닥**, 기둥·문만으로 이루어진 장식 없는 매스. 차갑고 고요한 현대 미술관 |
| **White Line Lab** | 03 능력 (예외) | 사용자 레퍼런스: 하얀 공간 + 검은 외곽선 라인 드로잉, 흰 기계, 원색 버튼, 하얀 손 + 메인 컬러 #648E79 색면. `Museum/Ability/Toon` 셰이더 |
| **Waiting Department** | 04 DO NOTHING | 무인 행정 시설: 밝은 쿨그레이 벽 #D9DFDF, 바닥 #929FA3, 설비 #344249, 메인 컬러 #C35D58 색면, 발광 천장 |
| **Corridor** | 00 중앙 홀 | 쿨그레이 벽에 평평한 철제 문이 줄지어 있고, 어두운 천장의 **선형 조명이 소실점으로** 이어지는 긴 복도 |

- 공간은 무채색, **UI는 Ivory 안내판**으로 분리 (콘크리트 위 텍스트는 Black)
- 체험관 포인트 컬러는 공간에 10%만: 안내판 세로 라인, 방 이름 밑줄, 체험 오브젝트
- 점멸·강제 카메라 이동·과한 전환 금지. 실험 중엔 의도하지 않은 자극 금지

### 7.2 색 토큰 (`MuseumPalette`)
| 분류 | 토큰 |
|---|---|
| Base (UI 60/30) | Ivory `#F2F1ED` · LightGray `#D9D9D9` · Charcoal `#262626` · Black `#111111` |
| Exhibition (10%) | Weight `#C98E43` · Body `#547EA6` · Ability `#648E79` · DoNothing `#C35D58` |
| Semantic | Success `#39845F` · Warning `#D6A43B` · Error `#D44B4B` (항상 텍스트·아이콘 병행) |
| Environment | ConcreteWall `#B0AEA9` · ConcreteDark `#7E7D7A` · FloorPolished `#A9ABAE` · CeilingPanel `#F3F4F5` · CorridorWall `#C3C8D0` · CorridorFloor `#A3AAB5` · CorridorCeiling `#5F6672` · DoorSteel `#A7AAAE` · LightCoolWhite `#F4F7FF` |

**HEX 하드코딩 금지** → 코드는 `MuseumPalette.Body`, 오브젝트는 `Assets/_Museum/Common/Materials/M_*.mat`

### 7.3 타이포그래피 (`MuseumTypeScale`, World Canvas 1000px = 1m)
| 용도 | 폰트 | 크기(px) |
|---|---|---|
| 영문 타이틀 / 본문 | Space Grotesk Bold / Regular | Eyebrow 28 |
| 한글 타이틀 / 본문 | Pretendard Bold / Regular | Heading 64 · Subheading 40 · Body 34 · Caption 26 |
| 타이머·수치 | Space Mono Bold | Numeric 240 |
모든 폰트는 OFL(무료·임베드 가능). 한글은 Pretendard가 기본·폴백.

### 7.4 햅틱 & 조작
역할별 햅틱 어휘와 조작 규칙은 [`Docs/DESIGN_GUIDELINES.md`](Docs/DESIGN_GUIDELINES.md) › *Haptics*, *Controls* 참고. 요약: 진동은 `MuseumHaptics`로만(UI 확인 / 진행 / 실패 / 성공 / 신체 접촉 / 환경 진동), XRI 기본 hover·select 진동은 꺼짐. 허브는 왼쪽 스틱 걷기 + 오른쪽 스냅 회전, 레이는 직선 4 m.

### 7.5 UI 프리팹 (`Assets/_Museum/Common/Prefabs/UI/`)
`UI_Button_Primary` `UI_Button_Secondary` `UI_Button_Exit` `UI_Button_Disabled` `UI_ProgressBar` `UI_InstructionPanel` `UI_Timer` `UI_ResultPanel` `UI_ExitHold`
- 모두 World Space Canvas(TrackedDeviceGraphicRaycaster), 1.5~2m 거리 배치 기준
- 정보 배치: 제목 → 핵심 정보 → 설명 → 행동 버튼

---

## 8. 프로젝트 구조 & 코드 아키텍처

### 8.1 폴더
```
Assets/_Museum/
├── Common/                      ← 공용 (수정 시 팀원과 공유)
│   ├── Editor/                  MuseumUIBuilder, MuseumEnvironmentKit
│   ├── Fonts/                   TTF/OTF + TMP SDF 에셋
│   ├── Materials/               M_<토큰>.mat, M_Env_*.mat
│   ├── Prefabs/UI/              공용 UI 프리팹
│   ├── Scripts/
│   │   ├── Design/              MuseumPalette, MuseumTypeScale
│   │   ├── UI/                  MuseumButton, TimerDisplay, InstructionPanel, ResultPanel, MuseumProgressBar
│   │   ├── Logging/             ExperimentLogger (CSV)
│   │   ├── Audio/               ProceduralSfx (코드로 만든 효과음)
│   │   └── XR/                  XRRig (머리·손 참조, 이동 비활성, 햅틱)
│   └── Textures/Env/            코드로 생성한 콘크리트·바닥·천장 텍스처
└── Halls/
    ├── 00_CentralHall/  01_Weight/  02_Body/  03_Ability/  05_TruthRoom/   ← 비어 있음
    └── 04_DoNothing/
        ├── DoNothing.unity
        ├── Editor/DoNothingSceneBuilder.cs
        ├── Materials/           M_DN_* (이 방 전용 소품)
        └── Scripts/             DoNothingGame, DoNothingStimulus, StimulusAction,
                                 CockroachAction, FigureBehindAction, FloorCollapseAction,
                                 Temptation, StimulusCollisionRelay
Docs/DESIGN_GUIDELINES.md        디자인 원문
CLAUDE.md                        Claude Code 자동 규칙
```
네임스페이스: `MuseumOfLies.Common` / `MuseumOfLies.DoNothing` / (`.Weight` `.Body` `.Ability` 예정)

### 8.2 주요 클래스
| 클래스 | 역할 |
|---|---|
| `XRRig` | XRI Starter Rig에서 `head` `leftHand` `rightHand` 자동 탐색, 이동 비활성, `Haptic()` |
| `ExperimentLogger` | 세션당 CSV 1개. 모든 체험관 공용 |
| `MuseumButton` | Primary/Secondary/Exit/Disabled 스타일·상태(hover/pressed/disabled) |
| `DoNothingGame` | 상태 머신(Intro→Countdown→Running↔WaitFront→Result), 머리·만짐 판정, 자극 스케줄, 움찔 기록, 결과 |
| `DoNothingStimulus` | 시간에 맞춰 발생하는 자극 (Rise/Drop/SoundOnly/Roll/ChangeLabel/**Custom**), 초기화 시 원상복구 |
| `StimulusAction` | Custom 자극의 베이스 (`OnFire`/`OnReset`) → 바퀴벌레·등 뒤의 사람·바닥 붕괴 |
| `Temptation` | "만지면 안 되는 물체". 손 근접 + XRI 선택 감지, `ignoreHand` 지원 |

### 8.3 빌더 메뉴 (씬은 코드로 생성된다)
| 메뉴 | 하는 일 |
|---|---|
| **Museum ▸ Build Environment Materials** | 콘크리트/천장/바닥/문/복도 텍스처·머티리얼 생성 |
| **Museum ▸ Build Common UI Prefabs** | 공용 UI 프리팹 재생성 (GUID 유지) |
| **Museum ▸ Build Scene ▸ 00 Central Hall** | 중앙 홀 씬 재생성 + 빌드 씬 0번 등록 |
| **Museum ▸ Build Scene ▸ 03 Ability** | 3관 씬 재생성 (툰 머티리얼 `Halls/03_Ability/Materials/M_AB_*`, 음성 `Audio/ab_*.wav`) + 빌드 씬 등록 |
| **Museum ▸ Build Scene ▸ 04 DoNothing** | 4관 씬 재생성 (머티리얼 `M_DN_*`, 음성 `Audio/vo_*.wav`) + 반사 프로브 베이크 |

> ⚠️ 씬 빌더는 씬을 **덮어쓴다.** 씬에서 손으로 고친 내용은 사라지므로 수정은 빌더 코드에 반영할 것. (인스펙터 수치 튜닝은 빌더의 기본값을 바꾸거나, 튜닝 후 빌더 재실행 금지)

---

## 9. 새 체험관을 같은 무드로 만드는 법

1. 브랜치: `git checkout -b hall/02-body`
2. 폴더: `Assets/_Museum/Halls/02_Body/{Scripts,Editor,Materials}` / 네임스페이스 `MuseumOfLies.Body`
3. 씬 빌더를 `DoNothingSceneBuilder`를 본떠 작성 — 핵심 재료:
   ```csharp
   MuseumEnvironmentKit.ApplyGalleryLighting();                         // 공용 조명
   var concrete = MuseumEnvironmentKit.Mat("Concrete");
   MuseumEnvironmentKit.WorldBox("Wall_Front", room, pos, size, concrete, MuseumEnvironmentKit.ConcreteTile);
   MuseumEnvironmentKit.WorldBox("Floor", room, pos, size, MuseumEnvironmentKit.Mat("FloorPolished"), MuseumEnvironmentKit.FloorTile);
   MuseumEnvironmentKit.WorldBox("Ceiling", room, pos, size, MuseumEnvironmentKit.Mat("CeilingLight"), MuseumEnvironmentKit.CeilingTile);
   MuseumEnvironmentKit.Door("EntranceDoor", room, floorPos, yaw);
   // XR Origin (Starter Assets 프리팹) + EventSystem(XRUIInputModule) + XRRig
   // UI: Assets/_Museum/Common/Prefabs/UI/ 의 프리팹 배치 (InstructionPanel, Timer, ResultPanel ...)
   MuseumEnvironmentKit.BakeProbe("ReflectionProbe", center, size, "<홀폴더>/<이름>_Reflection.exr"); // 씬 저장 후
   ```
4. 포인트 컬러는 `MuseumPalette.Body` 등 해당 홀 토큰만
5. 기록은 `new ExperimentLogger("Body", condition)` 로 같은 CSV 형식
6. 빌드 씬 목록에 추가 → 에디터 테스트 → Quest 빌드
7. Claude에게 시킬 때 예시:
   > "CLAUDE.md와 Docs/DESIGN_GUIDELINES.md를 읽고, README §5.3의 02 원안을 유지하면서 Halls/02_Body에 BodySceneBuilder를 DoNothingSceneBuilder와 같은 방식으로 만들어줘. 환경은 MuseumEnvironmentKit, UI는 공용 프리팹만 써. 원안에 없는 건 [새 제안]으로 표시해줘."

---

## 10. 협업 규칙 (Git)

- `main`은 항상 열리고 빌드되는 상태로 유지. 작업은 브랜치(`hall/01-weight`, `hall/02-body`, `common/...`)에서 → PR
- **체험관 = 담당자 1명.** 다른 사람 씬/폴더는 건드리지 않는다 (Unity 씬은 머지가 거의 불가능)
- `Common/` 수정은 미리 공유하고 작게, 자주 머지
- **`.meta` 파일은 반드시 함께 커밋** (GUID가 바뀌면 참조가 깨진다)
- 커밋하지 않는 것: `Library/ Temp/ Logs/ UserSettings/ Builds/ ExperimentLogs/` (`.gitignore` 처리됨)
- Unity 열린 상태에서 `git pull` 하면 리임포트가 일어난다 — 큰 변경은 Unity를 닫고 pull 권장

---

## 11. 알려진 문제 & 해결법

| 증상 | 원인 | 해결 |
|---|---|---|
| 컴파일 `CS0009 Metadata file ... could not be opened` | 프로젝트가 **iCloud 동기화 폴더**(바탕화면 등)에 있어 파일이 비워짐(dataless) | 동기화 밖(`~/UnityProjects/`)으로 옮기고 Library 재생성 |
| Play 중 갑자기 일시정지 + `MetaQuestFeature` NullReference | OpenXR 1.19 버그: Project Settings 창이 열려 있고 선택 빌드 타깃이 Android가 아님 | 창 닫기 또는 Android 플랫폼 전환 |
| 시뮬레이터 Play 화면이 뿌옇게 보임 | 시뮬레이터 오버레이 UI | 정상 (헤드셋에서는 선명) |
| 한글이 □□□ | TMP 기본 폰트에 한글 없음 | 이미 Pretendard로 설정됨. 새 TMP 텍스트도 Pretendard SDF 사용 |
| 헤드셋에서 앱이 멈춰 있음 | 헤드셋 미착용 시 Quest가 앱 일시정지 | 착용하면 재개. 앱은 *라이브러리 → 알 수 없는 출처*에 있음 |
| "뒤에서 들리는" 소리가 앞뒤 구분이 약함 | Unity 기본 3D 오디오는 HRTF 미적용 | 필요 시 Meta XR Audio SDK 도입 검토 |
| 에디터가 백그라운드에서 Play 진행이 멈춤 | 에디터 포커스 쓰로틀링 | Preferences ▸ General ▸ Interaction Mode = No Throttling |

---

## 12. 다음 할 일

**DO NOTHING (실기 튜닝)**
- [ ] 헤드셋에서 고개 25°/20° 한계가 자연스러운 자세에서 잘못 초기화되지 않는지
- [ ] 전화·서랍·상자·버튼 손 접촉 거리, 뒤의 목소리 방향감, 안내 방송 음량
- [ ] 60초 안에 이벤트가 너무 빽빽하지 않은지 → 개수·간격 조정

**03 내 손이 먼저 알고 있었다 (실기 튜닝)**
- [ ] 헤드셋에서 가상 손 모양·잡는 지점(손바닥) 맞추기, TEST 02 성공률이 너무 높거나 낮지 않게 공 속도·목표·잡기 반경 조정
- [ ] 보정 15cm/4cm/0.5가 체감되는지, 눈치채지지 않는지 → 수치 확정
- [ ] 왼쪽 반응 검정기·오른쪽 기록 발급기 거리(몸만 돌려서 닿는지), 기록표 잡기
- [ ] 진실의 방: 단계별 성공률 그래프, 개입 기록 카드, 손 위치 비교 도식, 자기평가, 마지막 질문 (데이터는 이미 Records에 있음)
- [ ] 반응 버튼 누름 감도, 점수판·목표 화면 글자 크기

**박물관 전체**
- [x] 00 중앙 홀 (아트리움, 네 체험관 게이트, 입장 질문)
- [ ] 진실의 방 연결 및 전체 체험 완료 흐름
- [ ] 입장 질문 / 진실의 방 (각 홀 CSV → 개인 기록 전시 → 같은 질문 재질문)
- [x] 03 능력 구현 (원안 유지)
- [x] 01 무게, 02 신체 구현 (핵심 원안 유지; 실기 사용성 검수 필요)
- [ ] 홀 간 이동(문 → 씬 전환, 페이드는 짧게, 카메라 강제 이동 없이)
- [ ] 실험 설계 확정 (참가자 수, 조건 순서 교차, 짧은 설문 문항)

---

### 크레딧
- 폰트: Pretendard, Space Grotesk, Space Mono — SIL Open Font License 1.1 (`Assets/_Museum/Common/Fonts/FONT_LICENSES.txt`)
- XR: Unity XR Interaction Toolkit Starter Assets
- 콘크리트 텍스처: [Poly Haven](https://polyhaven.com) `concrete`, `concrete_floor_worn_001` — CC0
- 효과음·천장 텍스처: 코드로 생성 (`ProceduralSfx`, `MuseumEnvironmentKit`)
