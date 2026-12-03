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
