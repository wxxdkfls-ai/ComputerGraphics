# 서사 실험 (exp/narrative-story) — 2026-12-10

팀 합의 전 개인 실험 브랜치. 팀 저장소(cg)에는 올라가지 않고 개인 백업(origin)에만 올라간다.
기획서 "THE MUSEUM OF LIES — 인간을 보존하려는 박물관" 서사(PROLOGUE → ACT 1–4 → EPILOGUE)를 기존 구현 위에 얹었다.
기존 미니게임 규칙은 바꾸지 않았다. 기획서에 문구가 없는 부분은 **[새 제안]**.

| 단계 | 구현 | 파일 |
|---|---|---|
| PROLOGUE 각성 | 검은 화면에서 3.5초 동안 밝아짐 → M.O.L. "안녕하세요 / 정상적으로 깨어나셨군요 …" (4.5초 뒤 자동, 데스크 접근 시 즉시) → 손 움직이기·주변 둘러보기 확인(각 12초 넘으면 자동 진행) → 안전 안내 → 관람 전 확인 절차 5문항(01–04 1–5 척도, 05 "당신은 인간입니까?" 예/아니오, 한 화면에 한 문항) → "응답이 정상적으로 기록되었습니다 / 관람을 시작하실 수 있습니다" (인간 인증 표현 없음) | `00_Entrance/Scripts/EntranceController.cs`, `RegistrationPanel.cs`, `Editor/EntranceSceneBuilder.cs`, `Common/Scripts/Museum/SceneTransition.cs`(FadeFromBlack) |
| ACT 1 평범한 박물관 | 중앙 홀 첫 대사 교체. 인간 형태 조형물 OBJECT 001(서 있는 마네킹·원형 좌대, 전시 중) / OBJECT 002(의자에 앉은 마네킹, 전시 중) / OBJECT 003(빈 받침대, 등록 대기). 대사로 설명하지 않음 | `00_CentralHall/Editor/CentralHallSceneBuilder.cs`(BuildObjects) |
| ACT 2 네 가지 기록 | 미니게임 유지. 시작·종료 대사를 기획서 문구로 교체. 부서명: 무게 유통 / 신체 확장 / 능력 검정 / 대기 관리 (입장 단계에서 감각·의지 같은 실제 주제를 노출하지 않음). 능력 검정 자기평가 전후 대사 연결 | `Common/Dialogue/mol_dialogue.json`, `MuseumExhibitions.cs`, `AbilityGame.cs` |
| ACT 3 점진적 변화 | 마네킹은 끝까지 움직이지 않는다. 중앙 홀 "M.O.L. / REGISTRATION SYSTEM" 상태 패널(어두운 패널, 작은 정보)만 바뀐다: CURRENT STATUS VISITOR 관람객 → PARTICIPANT 참여자(1–2) → SUBJECT 관찰 대상(3–4) [1/4–4/4 문구는 새 제안], COLLECTED RECORDS n / 4 막대, 음성 문구 한 줄. 4/4 대사 "모든 기록이 수집되었습니다 / 마지막 전시물의 등록 절차를 시작합니다" | `00_CentralHall/Scripts/CentralHallObjects.cs`, 빌더 `BuildStatusPanel` |
| ACT 4 진실의 방 | A 이전 전시 개체 보관소(입구 쪽 유리 케이스 6개, 같은 마네킹, 표지: 감각 반응·신체 적응·자기평가·행동 기록 — 보존) → B 개체 반응 기록 "M.O.L. / INDIVIDUAL RESPONSE ARCHIVE" 01 감각 · 02 신체 · 03 자아 · 04 의지 (실제 기록만) → 확신 재질문(등록 03번과 같은 문항, 연구 기록) → M.O.L. "인간의 외형을 재현하는 것은 어렵지 않았습니다 … 보존하고자 합니다" → 2.5초 정적 → "귀하의 기록이 정상적으로 통합되었습니다 / 마지막 전시물을 공개합니다" | `TruthRoomController.cs`, `MuseumIntegrationBuilder.cs`(BuildArchive) |
| EPILOGUE | 정면 벽 덮개가 올라가며 전신 거울 공개. 거울 뒤 거울상 공간(실제 지오메트리, 양안 정확) + **HMD·양손을 반사해 따라하는 관절 마네킹**(`MirrorAvatar`: 몸통·다리는 머리에서 추정, 팔은 2관절 IK). 플레이어가 거울 앞(2.6 m)에서 손을 머리 위로 들거나 10초가 지나면 옆 안내판 점등: THE MUSEUM OF LIES · FINAL EXHIBIT / HUMAN 인간 / 개체 분류 인간 모사 개체 · 전시 상태 등록 완료 · 수집 항목 감각·신체·자아·의지 · 인간 여부 판정 불가 / 본 전시물은 스스로를 인간으로 인식할 수 있습니다. → 같은 목소리 "관람해 주셔서 감사합니다. / 아니. / 전시되어 주셔서 감사합니다." (조명·목소리 변화 없음) → M.O.L. / FINAL REGISTRATION "당신은 인간입니까?" → 엔딩 검은 화면: 당신은 느꼈습니다 / 적응했습니다 / 믿었습니다 / 선택했습니다 / 그렇다면 당신을 인간이 아니라고 부를 이유는 무엇입니까? / THE MUSEUM OF LIES → 쿠키: 검은 화면 그대로 "안녕하세요. / 정상적으로 깨어나셨군요." → 종료 메뉴(등록 시·마지막 응답 비교) | `MirrorAvatar.cs`, `EndingSequence.cs`, `TruthRoomController.cs`, `MuseumIntegrationBuilder.cs`(BuildFinalExhibit) |

새 기록 키: `Registration.trust_vision / hand_ownership / trust_judgement / self_determination / human / hand_check / look_check`, `Epilogue.human / mirror_seconds / mirror_hand_raised`, `CentralHall.status`.
전시 주제(진실의 방 공개): PERCEPTION 감각 · EMBODIMENT 신체 · AGENCY 자아 · VOLITION 의지. 대기 관리 부서 대사도 기획서 문구로 교체.
M.O.L. 음성: 바뀐 대사에 맞춰 `Common/Audio/MOL/*.wav` 전부를 macOS `say -v Yuna`(22050 Hz 모노)로 다시 생성(114줄, 쓰지 않는 33개 삭제). 입장 확신도(InitialConfidence) = 등록 03번.

검증(에디터): 컴파일 오류 0, 방문 순서 24가지 PASS, 입구 Play(깨어남 → 확인 단계 시간 초과 진행 → 5문항 → 기록 저장 → 문 열림), 진실의 방 Play(기록 4개 → 확신 → finale → 통합·공개 → 덮개 상승·거울 마네킹 → 거울 앞 손 들기 → 안내판 → 전시 대사 → 인간 질문 → 엔딩 문장 → 쿠키 → 종료 메뉴), 거울 마네킹 손 들기 렌더 확인.
엔딩 검은 화면의 글자 크기·가독성은 머리 고정 화면이라 에디터 캡처로 확인하지 못함 — 헤드셋 확인 필요. 헤드셋 미확인.
BODY 씬(팀원 담당)은 다시 빌드하지 않았다 — 대사만 공통 데이터에서 바뀐다.

## 공용 공간 리디자인 — THE COLD INSTITUTION (2026-12-10)
`Docs/DESIGN_GUIDELINES.md` 마지막 절 참고. 입구 = Dim(각성), 중앙 홀 = Bright(흰 벽·광택 바닥·검은 메시 천장·촘촘한 가로 선형 조명), 진실의 방 = Void(검은 방·빛나는 진열장·세로 조명 슬릿·거울 위만 밝게). 전시실 내부는 그대로.
구현 `Common/Editor/MuseumInstitutionKit.cs`, 토큰 `MuseumPalette.Institution*`, 각 빌더 끝에서 `Restyle()`.
