# THE UNFINISHED EXHIBIT — 메인 게임 메커니즘 (2026-12-13)

플레이어는 처음부터 **관람객**이다. 세 체험관에서 전시 모듈을 모아 중앙 장치에 직접 꽂으면 마지막 전시가 열리고,
마지막에 자신이 그 전시물이었다는 것을 발견한다. 모듈이 플레이어 자신의 기록이라는 사실은 엔딩 전까지 말하지 않는다.

## 흐름
1. **Entrance**: 시작 대기(시작하기 · 조작 방법 · 설정 · 정면 재설정) → SYSTEM CHECK(건너뛰기 가능) → 준비 완료 → `관람 시작` → 중앙 홀
2. **CentralHall**: 오프닝 → 관람 패스 발급기(파란 버튼) → 패스를 중앙 장치 스캐너에 태그 → 체험관 문 개방 · 메인 퀘스트 0/3
3. **체험관**(Weight · Ability · DoNothing): 입장 안내(이유 · 할 일 · 조작 · 종료 · 획득 모듈) → 기존 체험 그대로 → 정상 종료 시 모듈 배출 → 집으면 획득
   - 안전 종료(B/Y 2초, 안전 메뉴)는 모듈 없음. DO NOTHING은 행동 감지로 끝나도 모듈 지급.
4. **CentralHall**: 보관대의 모듈을 같은 번호 슬롯에 삽입(잘못된 슬롯은 거부) → 1/3 · 2/3 · 3/3 → `전시 활성화` 버튼 → 회색 문 개방 → 직접 통과
5. **TruthRoom**(마지막 전시실): 결과 패널 3개(선택) → 유리관 안 표시 위치 → 손 스캐너 → 마네킹 거울 동기화 → 관람 패스 최종 태그
   → (시나리오 확정본) SCENE 01 세 패널로 진실 공개 → 02 기록의 주인 → 03 마네킹 · 유리관 · 손 스캔 · 동기화 → 04 패스 태그 · 봉쇄 · EXHIBIT 등록 · "인간이라고 소개한 적이 없습니다" → 05 외부 고정 시점(A-0117…A-0123 유리관 7개, 마지막이 플레이어 — 발표 자료 15) → "전시되어 주셔서 감사합니다." → END + 선택 질문(YES/NO)

## 상태 (원본은 `MuseumSession` 하나)
- 체험관별 `StateOf(id)`: NotStarted → InProgress → ModuleAvailable(체험 완료) → Collected(모듈 집음) → Registered(슬롯 등록)
- `PassIssued`, `PassTagged`, `RegisteredModules`(진행도 기준), `FinalActivated`(= `FinalUnlocked`, 회색 문), `PassIsExhibit`
- 패스 번호 = 기존 등록 번호 `A-0123`(`PassNumber` = `RegistrationNo`). 엔딩의 EXHIBIT NO.도 같은 번호.
- 새 관람(`MuseumSession.Begin`)은 모두 초기화.

## 코드
| 역할 | 파일 |
|---|---|
| 관람 패스 / 허리 앞 보관대 / 스캐너 | `Common/Scripts/Quest/VisitorPass.cs`, `PassDock.cs`, `PassScanner.cs` |
| 발급기 / 모듈 슬롯 / 모듈 보관대(분실 복구) | `PassDispenser.cs`, `ModuleSocket.cs`, `ModuleTray.cs` |
| 중앙 홀 진행 · 현재 목표 | `Halls/00_CentralHall/Scripts/CentralHallController.cs` |
| 마지막 전시실 엔딩 | `Halls/05_TruthRoom/Scripts/TruthRoomController*.cs`, `MannequinSync.cs`, `HandScanner.cs` |
| 장치 빌더(재생성) | `Common/Editor/MuseumQuestKit.cs` (+ `CentralHallSceneBuilder`, `MuseumIntegrationBuilder.BuildTruth`) |

## Inspector에서 조절
- `XRRig`: `slowSpeed 1.8` / `normalSpeed 2.5` / `fastSpeed 3.0` (m/s, 안전 메뉴의 느리게/보통/빠르게)
- `VisitorPass.returnDelay`, `ModuleTray.returnDelay`: 놓은 뒤 보관대로 돌아오는 시간
- `ModuleSocket.hoverRadius / snapRadius`, `PassScanner.radius`, `HandScanner.holdSeconds`
- `PassDock.drop / forward / side`: 패스 보관대 위치
- `CentralHallController.finalHintAfter`: 회색 문 추가 안내까지의 시간
- `TruthRoomController.discoverSeconds`: 동기화를 스스로 발견할 시간

## 음성
새/수정 대사는 `Common/Dialogue/mol_dialogue.json`의 `ue_*.wav`(임시 TTS, macOS Suhyun). 정식 음성은 같은 파일명으로 교체.

## 테스트
- `Museum ▸ Validate 6 Visit Orders`: 패스 태그 전 등록 불가, 상태 전이, 중복 등록, 활성화 버튼, 새 세션 초기화
- 개발 빌드 이동 메뉴(두 스틱 1초): 중앙 홀 처음 / 모듈 3개 미등록 / 2/3 등록 / 마지막 전시실
