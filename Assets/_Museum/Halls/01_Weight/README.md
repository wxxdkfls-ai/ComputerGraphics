# WEIGHT — 무게를 팝니다 (3라운드 개편, 2026-12-16)

> **현재 진행 방식은 이 절이 기준이다.** 아래의 이전 절(5주문·감별 슬롯·SHIP 버튼)은 기록용으로 남겨 둔다.
> 연구 질문: **“알고 있는 것과 직접 느끼는 것이 다를 때, 인간은 무엇을 믿는가?”**

## 진행
1. 노란 **INSPECTOR** 버튼(작업대 앞 가운데) → 첫 라운드 상품이 바로 작업대(A·B·C)에 놓인다. 입고 버튼·대기 없음.
2. 선택 화면 “들어 보기 전에 어떤 상품이 가장 무거울 것 같습니까?” — 상품별 버튼. **최초 판단 전에는 잡을 수 없다**(건너뛰기 없음).
3. 판단 등록 → 잡기 활성화. 자유롭게 들어 비교.
4. 가장 무겁다고 판단한 상품을 **포장 상자**(작업대 오른쪽)에 넣고 **손을 놓으면** 최종 판단. 들고 상자 위를 지나가거나 상자 위에서 들고만 있으면 제출되지 않는다.
5. 제출 즉시 잡기·도킹이 잠긴다(중복 제출 방지) → 뚜껑이 닫히고 상자가 배송 장치로 들어감(약 1.5초) → **확인 버튼 없이** 다음 라운드 상품이 나타난다.
6. 3라운드 후 “상품의 무게를 판단할 때 무엇을 가장 신뢰하셨습니까?”(4지선다, 건너뛰면 “미응답”) → 전시 모듈 지급 → 기록표 출력 → 초록 버튼으로 중앙 홀.
- 감별 슬롯·INBOUND·SHIP·LIGHT/MEDIUM/HEAVY 칸은 없앴다. 빨강 RESET(상품을 A·B·C로 복구, 판단은 유지)과 B/Y 2초 중단(모듈 없음)은 유지.
- 정답/오답 피드백 없음. 어떤 상품을 넣어도 정상 진행.

## 라운드 (Data/Spec/R01–R03, 위치는 라운드마다 무작위)
| 라운드 | 상품 (외형) | 설정 무게 | 프로필 |
|---|---|---|---|
| 01 크기 | 큰 나무 상자 22 cm / 작은 나무 상자 11 cm (같은 나무) | 큰 = 가벼움, 작은 = 무거움 | WP_R1_WoodLarge / WP_R1_WoodSmall |
| 02 재질 | 금속 상자 / 나무 상자 (둘 다 15 cm) | 금속 = 가벼움, 나무 = 무거움 | WP_R2_Metal / WP_R2_Wood |
| 03 복합 | 금속 / 나무 / 스티로폼 (모두 15 cm) | 금속 < 나무 < 스티로폼 | WP_R3_Metal / WP_R3_Wood / WP_R3_Foam |

## 무게 체감 (기존 시스템 재사용)
- 상품은 `XRGrabInteractable`이 아니라 `XRSimpleInteractable` 기반 `WeightCube`가 위치를 직접 계산한다(Movement Type 해당 없음). Rigidbody 질량·중력은 잡는 동안 영향이 없으므로 **바꾸지 않았다.**
- 무게 = 상품별 `WeightProfile` 에셋(Data/Profiles/WP_R*): 이동 비율, 들기 저항, 최대 속도, 가속/감속, 방향 전환 저항, 손 차이 상한, 양손 배율, 햅틱, 소리. **시각 재질과 완전히 독립** — 주문 에셋(R01–R03)의 상품마다 프로필을 바꾸거나 프로필 값을 Inspector에서 조절한다. 빌더는 있는 에셋을 덮어쓰지 않는다.
- 현재값(2026-12-16, 차이를 크게): LIGHT 1.0 / 0 cm / 5 m/s · MEDIUM 0.58 / 4.5 cm / 1.5 m/s · HEAVY 0.28 / 10 cm / 0.65 m/s, 손 차이 상한 2 / 10 / 18 cm, 햅틱 0.05 / 0.35 / 0.75, 무거운 상품은 들고 움직이는 동안 약한 진동.
- 상품 `maxTravel` 2.5 m(작업대 끝 → 포장 상자로 팔을 뻗어도 추적 이상으로 취소되지 않게).
- 에디터 측정: `Museum ▸ Validate ▸ 01 Weight Profiles (Play mode)` → `Docs/Validation/WEIGHT_PROFILE_EDITOR_RESULTS.txt` (같은 손 경로를 재생해 가상 물체 이동량만 잰다 — 체감 결과가 아님).

## 재질 (Materials/WT_Wood · WT_Metal · WT_Foam)
`Editor/WeightMaterialKit.cs`가 512 px 알베도 + 256 px 노멀을 절차적으로 만든다: 나무(나뭇결·가로 판재 4장·테두리 각재·못, 비금속, 거칠기 높음) / 금속(브러시드 결·판금 접합부·리벳, 금속성 0.85) / 스티로폼(아이보리 비드 표면, 반사 거의 없음). 실시간 반사 없음, 기본 큐브 메시.
**재질 에셋이 이미 있으면 빌더가 덮어쓰지 않는다** → 팀이 준비한 재질로 WT_*.mat 을 바꾸거나 텍스처만 교체하면 된다. 다시 생성: `Museum ▸ Weight ▸ Rebuild Product Materials (overwrite)`.

## 기록 (`MuseumSession.Records["Weight.*"]`, CSV `ExperimentLogs/Weight_*.csv`)
라운드별 `r{n}_title`, `r{n}_products`(라벨|이름|재질|크기|프로필|이동 비율|들기 저항|속도), `r{n}_initial`, `r{n}_final`, `r{n}_changed`(변경/유지), `r{n}_initial_seconds`, `r{n}_compare_seconds`, `r{n}_lifts`(상품별 들어 올린 횟수), `r{n}_heaviest_setting` + `rounds_completed`, `changed_count`, `trust`. 일어나지 않은 값은 키를 만들지 않는다(마지막 전시실은 “측정되지 않음”).
마지막 전시실 WEIGHT 패널: 라운드별 “예상 → 최종”, 판단을 바꾼 주문 수, 판단 기준 응답, “현실의 컨트롤러 무게 변화 없음”. 제목은 상품 감별 기록 → 감각 반응 기록.

## 실기(Quest 3) 확인 필요
무게 차이 체감 정도와 “지연/오류처럼 느껴지지 않는지”, 포장 상자 높이·크기, 손 놓기 판정, 큰 상자(22 cm) 잡기, 양손 들기(에디터 측정에서 한 번 놓친 적 있음), 재질 인식(텍스처 해상도), 선택 패널 위치.

---

# WEIGHT — THE WEIGHT DEPARTMENT (기획서 01 반영판, 브랜치 `hall/01-weight-spec`)

> 팀원 프로토타입(`hall/01-weight`, 5주문 물류 게임)의 **상품 메커니즘은 그대로** 쓰고, 진행·공간·장치를 기획서 01에 맞춰 재구성했다.
> 유지: `WeightCube`(수직 이동 비율 = pseudo-haptics, 최대 시각 차이 제한, 실제 추적 보존, 들어 올리기/이동량 기록, 추적 손실 처리), `WeightSlot` 도킹, `WeightResults` API, 팀원 프리팹·주문 에셋(Data/Order_00x, Prefabs/*.prefab — 그대로 남아 있음).

`Weight.unity`를 열고 Play → 업무 시작. 빌더: `Museum ▸ Build Scene ▸ 01 Weight` (Data/Spec, Prefabs/Spec 에셋은 있으면 유지 → 튜닝값 보존).

## 진행 (기획서 §8)
| 단계 | 내용 | 이동 비율 |
|---|---|---|
| 직원 등록 | 안내 패널(역할·행동 지침·조작·안전 안내) → 업무 시작 | — |
| TUTORIAL | 연습 상품 들기 → 노란 표시 위치 → 노란 INSPECT 버튼 (기록은 본 데이터와 분리) | 1.00 |
| BASIC 000 | 작은 금속 / 큰 플라스틱 — 더 무거운 쪽을 감별 슬롯 → INSPECT. 들어 보지 않으면 "상품을 직접 확인해 주십시오." | 1.00 / 1.00 |
| ORDER 001 | "가볍게 느껴지는 상품 하나" (노랑 작음 / 초록 큼) | 1.00 / 1.00 |
| ORDER 002 | "더 무겁게 느껴지는 상품" (빨강 작음 / 초록 중간) | 1.00 / 1.00 |
| ORDER 003 SPECIAL | 외형·크기·색·소리·질량 동일한 파란 큐브 2개 | 1.00 / 0.65 (위치 무작위) |
| ORDER 004 FINAL | 동일 큐브 3개 → LIGHT·MEDIUM·HEAVY 칸 | 1.00 / 0.80 / 0.60 (위치 무작위) |
| 영업 종료 | 짧은 확인 2문항 → UNIT 05에서 기록표 출력 → 관람 완료 버튼 | |

- 주문 흐름: 파란 **INBOUND**(입고, 중복 생성 없음) → A·B·C에 도착 → 직접 들어 보기(**감별 인정: 실제 손 8cm 이상 상승 + 0.5초 유지**, 주문 단말기에 ✓) → 배송 상자 칸에 놓기 → 초록 **SHIP**(조건 충족 시에만 활성) → 뚜껑 닫힘 + 배송 장치 안으로 이동. 빨강 **RESET** = 상품을 A·B·C로 복구(주문은 유지, 횟수 기록).
- 판정은 업무 조건(수량·슬롯·감별 완료)만 확인. 어떤 상품을 골라도 정상 처리. 무게 수치·정답은 표시하지 않음.
- 조작: 왼쪽 스틱 이동(1.3 m/s, 벽·작업대 충돌) · 오른쪽 스냅 회전 · 그립 = 잡기 · 버튼은 손(컨트롤러 끝)으로 누르거나 레이+트리거 · B/Y 2초 = 종료(기록 발급 후 관람 완료).
- 스틱 이동·회전은 XR Origin 기준 손 이동량으로 계산해 들어 올리기 측정에 섞이지 않는다.
- 상품을 드는 동안 컨트롤러 모델(렌더 전용)이 상품 쪽으로 같이 옮겨져 손과 상품이 떨어져 보이지 않는다. 놓으면 부드럽게 복귀. 실제 추적은 그대로.

## 공간 (기획서 §5–6) — 긴 작업대 하나
UNIT 01 입고 장치(왼쪽, 컨베이어) · UNIT 02 감별 작업대(A·B·C + 노란 감별 슬롯) · UNIT 03 주문 단말기(영수증, 작업대 뒤) · UNIT 04 배송 장치(LIGHT/MEDIUM/HEAVY 칸 상자 + 배송 장치) · UNIT 05 기록 발급기(오른쪽). 정면 벽 #C98E43 색면 + 영업 상태 디스플레이(SHIFT STATUS / CURRENT ORDER / ORDERS PROCESSED / 현재 할 일 한 문장). 바닥 A~E 구역 표시. 버튼 색: 파랑 INBOUND · 노랑 INSPECT · 초록 SHIP · 빨강 RESET (라벨·아이콘 병기, 공통 `PhysicalButton`).

## 색 (공통 INTERACTION COLOR SYSTEM)
공간·작업대 프레임 = `MAT_Exhibition_Weight`(골드), 외장·상판·디스플레이 = `MAT_Base_*`, 손으로 조작하는 것(버튼·일반 상품·연습 상품) = `MAT_Interaction_*` 원색 + 베벨 큐브. 기본 감별의 작은 금속 상품은 재질 기대 효과용으로 금속 외형 유지. 특수 비교 큐브는 모두 같은 Signal Blue·같은 소리.

## 기록
CSV `ExperimentLogs/Weight_*.csv` (detail = JSON): `shift_start`, `inbound`(위치↔조건), `inspected`, `product_reset`, `order_completed`(stage, selectedProducts/Gains, perceivedOrder/Gains, inspectionSeconds, 상품별 movementRatio·rawHandDisplacement·objectDisplacement·grab/lift·inspected·gainLimitHits·resetCount·trackingValid), `tutorial_complete`(본 데이터와 분리), `order_interrupted`, `shift_completed/interrupted`(경험 응답, 완료 상태), `visit_complete`.
진실의 방: `WeightResults.Latest` + `MuseumSession.Records["Weight.*"]` (special_products, special_selected, final_products, final_order_light_to_heavy, experience_*, gain_limit_hits 등). 기록표에는 착각 결과를 표시하지 않는다.

## 실기 확인 필요
이동 비율 체감(1.00/0.65, 1.00/0.80/0.60), 최대 시각 차이 10cm, 감별 기준(8cm·0.5초), 버튼 손 누름, 상품 크기·잡기 반경, 작업대 높이, 스틱 이동 중 잡기.

## 체감 무게 시스템 (2026-12-04)

### 분석 (변경 전)
- 상품은 `XRGrabInteractable`이 아니라 `XRSimpleInteractable` 기반 `WeightCube`가 직접 위치를 쓴다. Rigidbody는 잡는 동안 kinematic이라 질량이 체감에 영향을 주지 않는다.
- 연습·기본·일반 주문 상품의 이동 비율이 모두 1.0이었다 → 무게 차이가 아예 없었다. 특수/최종 주문만 세로 방향 비율(0.65–0.8)이 있었고, 그 차이도 최대 10 cm로 잘렸다.

### 구조
- `Scripts/WeightProfile.cs` (ScriptableObject, `Data/Profiles/WP_*.asset`): WeightClass, MovementGain, LiftResistanceDistance, MaxFollowSpeed, Acceleration, Deceleration, InertiaStrength(방향 전환 저항), RotationFollow, MaxHandOffset, TwoHandMultiplier, OneHandDragOnly, DragResistance, HapticAmplitude/Duration, Impact/Grab AudioClip·Pitch·Volume, PlatformSink, BenchImpact. 이동 비율·들기 저항·속도 제한·관성은 각각 켜고 끌 수 있다.
- `WeightCube`: 잡은 시점의 실제 손 위치(XR Origin 기준)를 기준점으로 변위 × 비율 → 들기 저항 → 속도/가속 제한 → 작업대 지지 → 손 차이 상한 순서로 가상 물체만 움직이고, 가상 손 모델을 잡기 지점에 붙인다. 실제 추적 컨트롤러·HMD·카메라는 수정하지 않는다. 손을 놓으면 가상 손은 `visualReturnSpeed`로 실제 위치에 복귀한다.
- 양손: 두 번째 손으로 같은 상품을 잡으면 두 손의 중점을 기준점으로 다시 잡고, 이동 비율·속도는 ×TwoHandMultiplier, 들기 저항은 ÷, 손 차이 상한은 ÷√배율.
- 초중량(EXTREME): 한 손으로는 들리지 않고 작업대 위에서 끌린다. 한 손으로 무리하게 들어 올리면 상품이 손에서 미끄러져 작업대에 남는다(가상 손을 더 늘이지 않음).
- 피드백: 잡기/들기 저항 중 짧은 펄스(잡기당 최대 2.5초)/바닥에서 떨어지는 순간/끌기/내려놓기 충격 — `MuseumHaptics.Weight`(0.2초 이하). 내려놓기 소리는 등급별 클립·피치·음량. 무거운 상품을 작업대에 놓으면 상판·검사대가 최대 9 mm, 0.5초 이하로 흔들리고, 배송 상자는 담긴 상품의 무게만큼 눌렸다가 스프링처럼 돌아온다. 카메라는 움직이지 않는다.
- 모든 시간 계산은 `Time.deltaTime` 기반. 안전 메뉴로 일시정지하면 상품도 멈춘다.

### 초기 프로필 (과장된 프로토타입 값 — Quest 3 실기 조정 필요)
| | Gain | 들기 저항 | 최대 속도 | 가속/감속 | 방향 전환 저항 | 손 차이 상한 | 양손 배율 | 배송대 눌림 | 작업대 흔들림 |
|---|---|---|---|---|---|---|---|---|---|
| LIGHT | 1.0 | 0 m | 4 m/s | 40/40 | 0 | 3 cm | ×1 | 2 mm | 0 |
| MEDIUM | 0.6 | 0.03 m | 2 m/s | 12/14 | 0.2 | 9 cm | ×1.4 | 7 mm | 2 mm |
| HEAVY | 0.25 | 0.08 m | 0.8 m/s | 3.5/4 | 0.5 | 16 cm | ×2.2 | 16 mm | 5 mm |
| EXTREME | 0.12 | 0.12 m | 0.4 m/s | 1.6/2 | 0.7 | 22 cm | ×3.5, 한 손 끌기 | 28 mm | 9 mm |

빌더는 프로필 에셋이 이미 있으면 덮어쓰지 않는다(실기 튜닝 보존).

### 특수 주문 통합 (기존 6단계 흐름 유지)
| 단계 | 주문 | 상품 |
|---|---|---|
| 연습 | TRAINING | MEDIUM |
| 기본 감별 | BASIC INSPECTION | 작은 금속 HEAVY / 큰 플라스틱 LIGHT |
| 일반 001 | ORDER 02 · DON'T JUDGE BY SIZE (크기에 속지 마십시오) | 작은 상품 HEAVY / 큰 상품 LIGHT |
| 일반 002 | ORDER 03 · HANDLE WITH CARE (취급 주의) | EXTREME(양손 또는 끌기) / MEDIUM |
| 특수 003 | ORDER 01 · TWIN PRODUCTS (쌍둥이 상품) | 동일 외형 LIGHT / HEAVY |
| 최종 004 | ORDER 04 · WEIGHTLESS WEIGHT (무게 없는 무게) | 동일 외형 LIGHT / MEDIUM / HEAVY 정렬 |

동일 외형 상품은 색·크기·라벨 위치가 같다(무게 등급을 색으로 암시하지 않음). 기존 주문 에셋은 `specVersion` 2로 제자리 갱신(GUID 유지).

### GAME / RESEARCH 모드
- `WeightGame.researchMode = false`(기본, GAME): 각 상품 프로필의 시각·청각·햅틱·관성·환경 반응을 모두 적용.
- `researchMode = true`: 모든 상품에 `WP_ResearchBase`(같은 소리·햅틱·관성·환경 반응)를 쓰고 `researchVariable`(MovementGain / LiftResistance / MaxFollowSpeed) 하나만 상품 프로필 값으로 바꾼다. 동일 상품 위치는 역균형.

### 기록 (실제 플레이에서만)
상품별 CSV/JSON: 상품 ID, 적용 프로필·등급, 이동 비율, 실제 손 이동 거리, 가상 물체 이동 거리, 최고 들기 높이(손/물체), 손–잡기 지점 최대 차이, 첫 들기까지 시간, 양손 사용 여부·시간, 끌기 거리, 잡기/들기 횟수, 선택한 상품. 업무 종료 후 질문 5개(차이 여부, 느낌, 체감 무게 차이 1–5, 조작 자연스러움 1–5, 지연·오류처럼 느껴졌는지) — 모두 건너뛰기 가능, 미응답은 "미응답"으로 남긴다. 체감 차이를 임의로 판정하거나 생성하지 않는다.

### 에디터 검증
메뉴 **Museum ▸ Validate ▸ 01 Weight Profiles (Play mode)** → `Docs/Validation/WEIGHT_PROFILE_EDITOR_RESULTS.txt`. 컨트롤러 추적을 끄고 같은 손 경로를 스크립트로 재생해 가상 물체의 이동량만 잰다. 체감 결과가 아니다.


### 진실의 방 · 감각 관찰 기록

연구 질문은 **“물체가 손을 다르게 따라왔을 때, 그 차이를 물체의 무게라고 느끼는가?”**이다. 가상 상품은 잡은 동안 Rigidbody의 중력에 따라 추종하지 않는다. `WeightCube`가 가상 상품 위치를 직접 계산하며, `WeightProfile`의 추종 비율·들기 저항·속도 제한·방향 전환 저항·햅틱·음향과 가상 손 위치 보정이 함께 작동한다. 기존 상품 프리팹의 질량과 중력 플래그는 유지한다. 상자별 독립 중력 배율은 이 구현에 없다. 씬 중력 표시와 추종 설정은 별도 항목이다.

기존 상자별 잡기 횟수와 손·물체 누적 이동 거리에 더해, 물체가 지지면에서 떨어져 2 cm 이상 올라온 잡기 횟수와 실제 적용 설정을 저장한다. 유효 업무 시간과 입고 완료~선택 확정 시간은 메뉴 일시정지, 포커스 손실, 안전 종료 입력 구간을 제외한다. 상자 추적이 끊긴 주문의 판단 시간은 공개하지 않는다. 최초 확인 요청 시 선택은 특수 상품 화면이 열린 시점의 슬롯 상품이다. 중간 슬롯 교체는 선택 변경 횟수로 추정하지 않는다.

진실의 방은 해당 방문 세션에서 완료한 특수 주문을 우선 호출한다. 없으면 완료한 정렬 또는 기본 감별 기록을 사용하고, 선택이 없는 부분 기록에는 선택 결과를 표시하지 않는다. 실제 누적 거리 그래프는 경로 재연과 구분한다. 새 공개 음성은 기존 Yuna 음성으로 제작하고, 개인별 수치는 기록 화면에 표시한다.
