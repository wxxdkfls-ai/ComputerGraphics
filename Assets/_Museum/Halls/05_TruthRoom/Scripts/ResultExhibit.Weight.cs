#if UNITY_EDITOR
using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using MuseumOfLies.Weight;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    public partial class ResultExhibit
    {
        public const string WeightResearchQuestion = "물체가 손을 다르게 따라왔을 때, 그 차이를 물체의 무게라고 느끼는가?";
        const string Missing = "측정되지 않음";

        readonly CanvasGroup[] weightPages = new CanvasGroup[7];
        WeightSessionResult weightSession;
        WeightOrderResult weightOrder;
        WeightProductResult[] weightProducts;
        WeightProductResult? heaviest;
        CanvasGroup currentWeightPage;
        readonly List<TMP_Text> weightBehaviorRows = new List<TMP_Text>();
        float behaviorRevealStart;

        public bool HasWeightSelection => weightOrder?.selectedProducts is { Length: > 0 };

        public bool HasWeightJudgment => heaviest.HasValue;
        public bool HasRepeatedWeightLift => HasData && weightProducts.Any(p =>
            p.hasObservationSettings && p.trackingValid && p.validLiftCount > 1);

        static string N(float value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
        static string ProductLabel(string id) => string.IsNullOrWhiteSpace(id) ? Missing : id;

        void BuildWeight()
        {
            weightSession = WeightResults.ReadObservation();
            var orders = weightSession?.orders?.Where(order => order?.products is { Length: > 0 }).ToArray()
                ?? Array.Empty<WeightOrderResult>();
            weightOrder = orders.FirstOrDefault(o => o.orderCompleted && o.stage == nameof(WeightStage.Special))
                ?? orders.FirstOrDefault(o => o.orderCompleted && o.stage == nameof(WeightStage.Final))
                ?? orders.FirstOrDefault(o => o.orderCompleted && o.stage == nameof(WeightStage.Basic))
                ?? orders.LastOrDefault(o => o.interrupted)
                ?? orders.LastOrDefault();
            weightProducts = weightOrder?.products ?? Array.Empty<WeightProductResult>();
            HasData = weightProducts.Length > 0;
            if (HasData && weightOrder.orderCompleted)
            {
                string id = weightOrder.stage == nameof(WeightStage.Final) ? weightOrder.perceivedOrder?.LastOrDefault()
                    : weightOrder.stage is nameof(WeightStage.Special) or nameof(WeightStage.Basic) ? weightOrder.selectedProducts?.FirstOrDefault()
                    : null;
                foreach (var product in weightProducts)
                    if (!string.IsNullOrEmpty(id) && product.objectId == id) { heaviest = product; break; }
            }

            var original = graphic;
            for (int phase = 0; phase < weightPages.Length; phase++)
            {
                var root = new GameObject($"ObservationPage_{phase + 1}", typeof(RectTransform), typeof(CanvasGroup));
                var rt = (RectTransform)root.transform;
                rt.SetParent(original, false);
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                graphic = rt;
                weightPages[phase] = root.GetComponent<CanvasGroup>();
                weightPages[phase].blocksRaycasts = false;
                DrawWeightPage(phase);
                root.SetActive(false);
            }
            graphic = original;
            if (transform.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text title) title.text = "감각 관찰 기록";
            if (transform.Find("Eyebrow")?.GetComponent<TMP_Text>() is TMP_Text eyebrow) eyebrow.text = "01 / PERCEPTION OBSERVATION RECORD";
            if (transform.Find("Question")?.GetComponent<TMP_Text>() is TMP_Text question) question.text = WeightResearchQuestion;
            SetWeightPhase(0);
        }

        public void SetWeightPhase(int phase)
        {
            if (index != 0 || !weightPages[phase]) return;
            if (currentWeightPage) currentWeightPage.gameObject.SetActive(false);
            currentWeightPage = weightPages[phase];
            currentWeightPage.alpha = 0f;
            currentWeightPage.gameObject.SetActive(true);
            if (phase == 2)
            {
                behaviorRevealStart = Time.unscaledTime;
                foreach (var row in weightBehaviorRows) row.alpha = 0f;
            }
            keyText.text = !HasData ? "감각 관찰 기록 없음" : phase switch
            {
                0 => "개인 기록 호출",
                1 => "상품 감별 · 선택 기록",
                2 => "행동 관찰 · 과정 기록",
                3 => "가상 물체 · 적용 설정",
                4 => "현실 입력 · 가상 반응",
                5 => "관찰 대상 · 플레이어",
                _ => "감각 기록 · 보존 완료"
            };
        }

        void AnimateWeight()
        {
            if (!currentWeightPage) return;
            currentWeightPage.alpha = Mathf.MoveTowards(currentWeightPage.alpha, 1f, Time.unscaledDeltaTime * 2.5f);
            if (currentWeightPage != weightPages[2]) return;
            for (int i = 0; i < weightBehaviorRows.Count; i++)
                weightBehaviorRows[i].alpha = Mathf.Clamp01((Time.unscaledTime - behaviorRevealStart - i * 0.65f) * 3f);
        }

        void DrawWeightPage(int phase)
        {
            WeightText($"PERCEPTION  /  {phase + 1:00}      ARCHIVE CLASS: HUMAN RESPONSE", 0, 12, 1510, 65, 35, dim, en);
            R("Divider", 0, 82, 1510, 3, faint);
            if (!HasData)
            {
                WeightText(Missing, 0, 180, 1510, 120, 68, ivory, krBold);
                return;
            }

            switch (phase)
            {
                case 0:
                    WeightText(MuseumSession.VisitorId ?? Missing, 0, 140, 1510, 180, 104, ivory, numeric);
                    WeightText($"SESSION  {ProductLabel(weightSession.participantId)}", 0, 350, 1510, 80, 38, dim, en);
                    WeightText($"ORDER  {ProductLabel(weightOrder.orderId)}  ·  RECORD LOADED", 0, 475, 1510, 90, 42, accent, en);
                    break;
                case 1:
                    DrawWeightCards(false);
                    WeightText(SelectionText(), 0, 690, 1510, 155, 43, ivory, krBold);
                    break;
                case 2:
                    DrawBehavior();
                    break;
                case 3:
                    DrawWeightCards(true);
                    string physical = weightProducts.All(p => p.hasObservationSettings && p.kinematic)
                        ? $"씬 공통 중력 Y {N(weightProducts[0].sceneGravity.y, "0.00")} m/s² · 잡은 상품은 키네마틱 이동 · 개별 중력 배율 없음"
                        : "측정된 추종 설정만 표시합니다.";
                    WeightText(physical + "\n소리와 진동도 상품의 프로필에 따라 적용됩니다.", 0, 690, 1510, 165, 38, dim, kr);
                    break;
                case 4:
                    DrawMovement();
                    break;
                case 5:
                    WeightText("PRODUCT INSPECTION  /  상품 감별", 0, 144, 1510, 85, 46, dim, kr);
                    R("Rule", 0, 260, 1510, 3, faint);
                    WeightText("PERCEPTION OBSERVATION", 0, 322, 1510, 120, 72, accent, en);
                    WeightText("관찰 대상  " + (MuseumSession.VisitorId ?? Missing), 0, 485, 1510, 110, 58, ivory, krBold);
                    WeightText(SelectionText(), 0, 650, 1510, 130, 38, dim, kr);
                    break;
                default:
                    WeightText("PERCEPTION  /  PRESERVED", 0, 160, 1510, 110, 75, accent, en);
                    WeightText(SelectionText(), 0, 350, 1510, 150, 52, ivory, krBold);
                    WeightText($"RECORD  {ProductLabel(weightSession.participantId)}\n{(weightSession.completed ? "체험 기록 보존" : "확인된 부분 기록 보존")}", 0, 610, 1510, 160, 40, dim, kr);
                    break;
            }
        }

        string SelectionText()
        {
            if (heaviest is WeightProductResult product)
                return $"가장 무겁다고 판단한 상품  {product.label}  ·  {product.objectId}";
            var selected = weightOrder.selectedProducts;
            return selected is { Length: > 0 }
                ? $"확정한 배송 상품  {string.Join(", ", selected)}"
                : "확정한 상품  " + Missing;
        }

        void DrawWeightCards(bool conditions)
        {
            const float width = 476f;
            for (int i = 0; i < Mathf.Min(weightProducts.Length, 3); i++)
            {
                var product = weightProducts[i];
                float x = i * 515f;
                bool selected = heaviest.HasValue ? heaviest.Value.objectId == product.objectId
                    : weightOrder.selectedProducts?.Contains(product.objectId) ?? false;
                R("ProductRecord", x, 120, width, 510, faint);
                R("ProductIdentifier", x, 120, width, 7, selected ? accent : dim);
                WeightText("PRODUCT " + product.label, x + 26, 150, width - 52, 88, 55, ivory, en);
                WeightText(ProductLabel(product.objectId), x + 26, 242, width - 52, 66, 36, dim, numeric);
                if (!conditions)
                {
                    R("BoxOutline", x + 155, 350, 165, 153, selected ? accent : dim);
                    WeightText(selected ? "선택 기록" : "비교 상품", x + 26, 540, width - 52, 64, 35, ivory, kr);
                }
                else if (product.hasObservationSettings)
                {
                    WeightText($"추종 비율  {N(product.movementRatio * 100f, "0")}%\n들기 저항  {N(product.liftResistance * 100f, "0.#")} cm\n속도 상한  {N(product.followSpeed, "0.0")} m/s\n질량 설정  {N(product.mass, "0.##")} kg\n방향 전환 저항  {N(product.inertia, "0.00")}\n진동 기준  {N(product.hapticAmplitude, "0.00")}", x + 26, 313, width - 52, 301, 34, ivory, kr);
                }
                else
                {
                    WeightText($"기록된 추종 비율  {N(product.movementRatio * 100f, "0")}%\n나머지 설정  {Missing}", x + 26, 325, width - 52, 230, 34, ivory, kr);
                }
            }
        }

        void DrawBehavior()
        {
            var ranked = weightProducts.Where(p => p.hasObservationSettings && p.trackingValid)
                .OrderByDescending(p => p.validLiftCount).ThenBy(p => p.objectId, StringComparer.Ordinal).ToArray();
            var rows = ranked.Take(3).Select(p => $"상품 {p.label}  ·  잡기 {p.grabCount}회  ·  유효하게 들어 올리기 {p.validLiftCount}회").ToList();
            if (!string.IsNullOrEmpty(weightOrder.firstConfirmedProduct))
                rows.Add($"최초 확인 요청 시 선택  {weightOrder.firstConfirmedProduct}");
            if (weightOrder.hasActiveDecisionTime)
                rows.Add($"입고 완료부터 선택 확정까지 유효 시간  {N(weightOrder.activeDecisionSeconds, "0.0")}초");
            if (weightSession.hasActiveWorkTime)
                rows.Add($"유효 업무 진행 시간  {N(weightSession.activeWorkSeconds, "0.0")}초");
            if (rows.Count == 0) rows.Add(Missing);
            for (int i = 0; i < rows.Count; i++)
                weightBehaviorRows.Add(WeightText(rows[i], 0, 140 + i * 112, 1510, 100, 43, ivory, kr));
        }

        void DrawMovement()
        {
            var tracked = heaviest is WeightProductResult chosen && chosen.trackingValid && chosen.grabCount > 0
                ? chosen : weightProducts.FirstOrDefault(p => p.trackingValid && p.grabCount > 0);
            if (!string.IsNullOrEmpty(tracked.objectId))
            {
                WeightText($"PRODUCT {tracked.label}  /  잡고 있는 동안의 누적 이동 거리", 0, 130, 1510, 75, 40, ivory, kr);
                float scale = Mathf.Max(0.01f, Mathf.Max(tracked.handPath, tracked.objectPath));
                DrawDistance("실제 손 입력 (양손 사용 시 중점)", tracked.handPath, scale, 255, dim);
                DrawDistance("가상 상자", tracked.objectPath, scale, 435, accent);
                WeightText($"측정된 최대 손–상자 차이  {N(tracked.maxHandGap * 100f, "0.0")} cm", 0, 610, 1510, 80, 36, dim, kr);
            }
            else WeightText("손과 물체의 이동 거리  " + Missing, 0, 185, 1510, 100, 46, dim, kr);
            WeightText("실제 컨트롤러 질량은 상품에 따라 변하지 않았습니다.", 0, 745, 1510, 120, 38, ivory, kr);
        }

        void DrawDistance(string label, float distance, float scale, float y, Color color)
        {
            WeightText($"{label}  {N(distance, "0.00")} m", 0, y, 1510, 78, 42, ivory, kr);
            if (distance > 0f) R("MeasuredDistance", 0, y + 85f, 1280f * distance / scale, 25, color);
        }

        TMP_Text WeightText(string value, float x, float y, float w, float h, float size, Color color, TMP_FontAsset font)
        {
            var text = T(value, x, y, w, h, size, color, font);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            return text;
        }
    }
}
#endif
