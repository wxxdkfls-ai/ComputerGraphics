# 서사 실험 (exp/narrative-story) — 2026-12-10

팀 합의 전 개인 실험 브랜치. 팀 저장소(cg)에는 올라가지 않고 개인 백업(origin)에만 올라간다.
기획서 "THE MUSEUM OF LIES — 인간을 보존하려는 박물관" 서사(PROLOGUE → ACT 1–4 → EPILOGUE)를 기존 구현 위에 얹었다.
기존 미니게임 규칙은 바꾸지 않았다. 기획서에 문구가 없는 부분은 **[새 제안]**.

| 단계 | 구현 | 파일 |
|---|---|---|
| PROLOGUE 각성 | 검은 화면에서 3.5초 동안 밝아짐 → M.O.L. "안녕하세요 / 정상적으로 깨어나셨군요 …" (4.5초 뒤 자동, 데스크 접근 시 즉시) → 손 움직이기·주변 둘러보기 확인(각 12초 넘으면 자동 진행) → 안전 안내 → 관람 전 확인 절차 5문항(01–04 1–5 척도, 05 "당신은 인간입니까?" 예/아니오, 한 화면에 한 문항) → "응답이 정상적으로 기록되었습니다 / 관람을 시작하실 수 있습니다" (인간 인증 표현 없음) | `00_Entrance/Scripts/EntranceController.cs`, `RegistrationPanel.cs`, `Editor/EntranceSceneBuilder.cs`, `Common/Scripts/Museum/SceneTransition.cs`(FadeFromBlack) |
| ACT 1 평범한 박물관 | 중앙 홀 첫 대사 교체. 인간 형태 조형물 OBJECT 001(서 있는 마네킹·원형 좌대, 전시 중) / OBJECT 002(의자에 앉은 마네킹, 전시 중) / OBJECT 003(빈 받침대, 등록 대기). 대사로 설명하지 않음 | `00_CentralHall/Editor/CentralHallSceneBuilder.cs`(BuildObjects) |
| ACT 2 네 가지 기록 | 미니게임 유지. 시작·종료 대사를 기획서 문구로 교체. 부서명: 무게 유통 / 신체 확장 / 능력 검정 / 대기 관리 (입장 단계에서 감각·의지 같은 실제 주제를 노출하지 않음). 능력 검정 자기평가 전후 대사 연결 | `Common/Dialogue/mol_dialogue.json`, `MuseumExhibitions.cs`, `AbilityGame.cs` |
| ACT 3 점진적 변화 [새 제안] | 완료 수에 따라: 1+ 마네킹 머리가 플레이어가 보지 않을 때만 천천히 플레이어 쪽으로 돌아감(최대 55°) / 2+ OBJECT 003 받침대 조명 켜짐 / 3+ 표지에 "등록 예정 · 관람객 번호" / 4 "등록 준비 완료". 진행 대사도 '전시물 등록 절차'로 미묘하게 변경 | `00_CentralHall/Scripts/CentralHallObjects.cs` |
| ACT 4 진실의 방 | 기존 기록 공개 유지. 마지막 확신 질문을 등록 03번과 같은 "자신의 판단을 신뢰하십니까?"로 바꿔 직접 비교 | `TruthRoomController.cs` |
| EPILOGUE [새 제안 문구] | M.O.L. "관람객님. / 아니, OBJECT 003. / 귀하는 이 박물관에서 제작된 인간 모사 개체입니다. …" → "마지막으로 한 가지만 확인하겠습니다." → "당신은 인간입니까?" 예/아니오 재질문 → 등록 시·지금 응답 비교, OBJECT 003 등록 카드(관람객 번호), THE FINAL EXHIBIT "마지막 전시물은 당신이었습니다." | `TruthRoomController.cs`, `Common/Editor/MuseumIntegrationBuilder.cs` |

새 기록 키: `Registration.trust_vision / hand_ownership / trust_judgement / self_determination / human / hand_check / look_check`, `Epilogue.human`, `CentralHall.object003_stage`. 입장 확신도(InitialConfidence) = 등록 03번.

검증(에디터): 컴파일 오류 0, 방문 순서 24가지 PASS, 입구 Play(깨어남 → 확인 단계 시간 초과 진행 → 5문항 → 기록 저장 → 문 열림), 진실의 방 Play(확신 → 공개 → 인간 재질문 → 비교·OBJECT 003 카드), 중앙 홀 Play(기록 3개 상태: 표지·조명·머리 회전). 헤드셋 미확인.
BODY 씬(팀원 담당)은 다시 빌드하지 않았다 — 대사만 공통 데이터에서 바뀐다.
