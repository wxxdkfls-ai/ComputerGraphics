using System;
using System.Collections;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.Weight
{
    public sealed class WeightGame : MonoBehaviour
    {
        [Serializable]
        public class Stage
        {
            public WeightCube left;
            public WeightCube right;
            public string title;
            [TextArea] public string instructions;
            public AudioClip narration;
        }

        enum Phase { Tutorial, Predict, Compare, Confidence, Transfer, Complete, Leaving }

        public Stage[] stages;
        public TMP_Text heading, instructions, panelHeading, leftGrade, rightGrade;
        public MuseumButton[] choices, confidenceButtons;
        public MuseumButton confirm, exit;
        public Transform doorLeaf;
        public XRRig rig;
        public Transform exitThreshold;
        public Light workLight;
        public AudioSource narration, effects;
        public AudioClip nextNarration, completedNarration, uiClick;
        [Min(0f)] public float preparationSeconds = 2.5f;
        [Min(0.1f)] public float doorSpeed = 1.2f;
        public Vector3 doorOpenOffset = new(-1.1f, 0f, 0f);

        static readonly WeightChoice[] choiceValues = { WeightChoice.Left, WeightChoice.Similar, WeightChoice.Right };
        static readonly string[] choiceLabels = { "왼쪽이 더 무겁다", "비슷하다", "오른쪽이 더 무겁다" };
        const string CompleteMessage = "모든 상품의 무게가 결정되었습니다. 감별에 협조해 주셔서 감사합니다.";

        Phase phase;
        int stageIndex, confidence;
        WeightChoice prediction, choice;
        float started, predictionSeconds, decisionSeconds;
        Vector3 doorClosed;
        ExperimentLogger logger;
        string runId;
        AudioClip stageDone;
        Stage Current => stages[stageIndex];
        bool Busy => Current.left.Busy || (Current.right && Current.right.Busy);
        bool BothLifted => Current.left.LiftCompleted && Current.right && Current.right.LiftCompleted;

        void Start()
        {
            doorClosed = doorLeaf.localPosition;
            stageDone = ProceduralSfx.Ding();
            for (int i = 0; i < choices.Length; i++)
            {
                var selected = choiceValues[i];
                choices[i].Button.onClick.AddListener(() => { PlayClick(); Choose(selected); });
            }
            for (int i = 0; i < confidenceButtons.Length; i++)
            {
                int rating = i + 1;
                confidenceButtons[i].Button.onClick.AddListener(() => { PlayClick(); Rate(rating); });
            }
            confirm.Button.onClick.AddListener(() => { PlayClick(); Confirm(); });
            exit.Button.onClick.AddListener(() => { PlayClick(); Exit(); });
            ResetExperience();
        }

        [ContextMenu("Restart Weight Experience (Play Mode)")]
        public void ResetExperience()
        {
            if (!Application.isPlaying || !stageDone || phase == Phase.Leaving) return;
            phase = Phase.Transfer;
            StopAllCoroutines();
            WeightResults.BeginRun();
            runId = Guid.NewGuid().ToString("N");
            try { logger ??= new ExperimentLogger("Weight", "pseudo_haptics"); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            { Debug.LogWarning($"Weight CSV unavailable: {e.Message}", this); }
            foreach (var stage in stages)
            {
                Reset(stage.left);
                Reset(stage.right);
            }
            doorLeaf.localPosition = doorClosed;
            workLight.enabled = true;
            BeginStage(0);
        }

        void Reset(WeightCube cube)
        {
            if (!cube) return;
            cube.Changed -= OnCubeChanged;
            cube.ResetCube();
            cube.gameObject.SetActive(false);
        }

        void BeginStage(int index)
        {
            Reset(Current.left);
            Reset(Current.right);
            stageIndex = index;
            prediction = choice = WeightChoice.None;
            confidence = 0;
            predictionSeconds = decisionSeconds = 0f;
            leftGrade.text = rightGrade.text = "";
            started = Time.unscaledTime;
            phase = index == 0 ? Phase.Tutorial : index == 1 ? Phase.Predict : Phase.Compare;
            SetCube(Current.left, phase != Phase.Predict);
            SetCube(Current.right, phase != Phase.Predict);
            heading.text = $"STEP {index}   {Current.title}";
            instructions.text = Current.instructions;
            PlayNarration(Current.narration);
            Refresh();
        }

        void SetCube(WeightCube cube, bool canGrab)
        {
            if (!cube) return;
            cube.enabled = canGrab;
            cube.Changed -= OnCubeChanged;
            cube.Changed += OnCubeChanged;
            cube.gameObject.SetActive(true);
        }

        void OnCubeChanged()
        {
            if (phase == Phase.Tutorial && Current.left.LiftCompleted && !Busy) RecordAndAdvance();
            else Refresh();
        }

        void Choose(WeightChoice selected)
        {
            if (phase == Phase.Predict && selected != WeightChoice.Similar) prediction = selected;
            else if (phase == Phase.Compare && BothLifted && !Busy &&
                     (selected != WeightChoice.Similar || stageIndex == 3)) choice = selected;
            Refresh();
        }

        void Rate(int rating)
        {
            if (phase != Phase.Confidence || rating < 1 || rating > 5) return;
            confidence = rating;
            Refresh();
        }

        void Confirm()
        {
            switch (phase)
            {
                case Phase.Predict when prediction != WeightChoice.None:
                    predictionSeconds = Time.unscaledTime - started;
                    phase = Phase.Compare;
                    SetCube(Current.left, true);
                    SetCube(Current.right, true);
                    instructions.text = "두 상품을 들어 보고 받침대로 돌려보낸 뒤, 더 무겁게 느낀 쪽을 선택해 주세요.";
                    break;
                case Phase.Compare when !Busy && BothLifted && choice != WeightChoice.None:
                    decisionSeconds = Time.unscaledTime - started;
                    if (stageIndex != 3) { RecordAndAdvance(); return; }
                    phase = Phase.Confidence;
                    Current.left.enabled = Current.right.enabled = false;
                    instructions.text = "방금 내린 판단에 얼마나 확신하십니까?";
                    break;
                case Phase.Confidence when confidence > 0:
                    RecordAndAdvance();
                    return;
            }
            Refresh();
        }

        void RecordAndAdvance()
        {
            phase = Phase.Transfer;
            Current.left.enabled = false;
            if (Current.right) Current.right.enabled = false;
            var result = new WeightStageResult
            {
                museumVisitId = MuseumSession.VisitId,
                runId = runId,
                stage = stageIndex,
                left = new WeightCubeResult(Current.left),
                right = new WeightCubeResult(Current.right),
                prediction = prediction,
                choice = choice,
                confidence = confidence,
                predictionSeconds = predictionSeconds,
                decisionSeconds = stageIndex == 0 ? Time.unscaledTime - started : decisionSeconds
            };
            WeightResults.Store(result);
            try { logger?.Log(stageIndex, result.decisionSeconds, "stage_complete", JsonUtility.ToJson(result)); }
            catch (System.IO.IOException e) { Debug.LogWarning($"Weight CSV write failed: {e.Message}", this); }
            if (stageIndex < 3)
            {
                if (stageIndex > 0)
                {
                    leftGrade.text = choice == WeightChoice.Left ? "무거움" : "가벼움";
                    rightGrade.text = choice == WeightChoice.Right ? "무거움" : "가벼움";
                }
                instructions.text = stageIndex == 0 ? "연습 완료. 첫 상품을 준비합니다." : "감별 완료. 다음 상품을 준비합니다.";
                effects.PlayOneShot(stageDone);
                if (stageIndex > 0) PlayNarration(nextNarration);
                StartCoroutine(PrepareStage());
            }
            else
            {
                phase = Phase.Complete;
                Current.left.gameObject.SetActive(false);
                Current.right.gameObject.SetActive(false);
                heading.text = "감별 완료";
                instructions.text = CompleteMessage;
                PlayNarration(completedNarration);
                effects.PlayOneShot(stageDone);
                if (MuseumSession.CurrentHall == "Weight") MuseumSession.CompleteCurrentHall();
                leftGrade.text = rightGrade.text = "출고 완료";
            }
            Refresh();
        }

        IEnumerator PrepareStage()
        {
            float duration = stageIndex > 0 && nextNarration ? Mathf.Max(preparationSeconds, nextNarration.length) : preparationSeconds;
            yield return new WaitForSecondsRealtime(duration);
            BeginStage(stageIndex + 1);
        }

        void Update()
        {
            if (phase != Phase.Complete && phase != Phase.Leaving) return;
            doorLeaf.localPosition = Vector3.MoveTowards(doorLeaf.localPosition, doorClosed + doorOpenOffset, doorSpeed * Time.unscaledDeltaTime);
            if (rig.head && exitThreshold)
            {
                var head = exitThreshold.InverseTransformPoint(rig.head.position);
                if (head.z < -0.12f && Mathf.Abs(head.x) < 0.48f) Exit();
            }
        }

        void Exit()
        {
            if (phase != Phase.Complete || !SceneTransition.CanLoad("CentralHall")) return;
            phase = Phase.Leaving;
            Refresh();
            SceneTransition.Load("CentralHall");
        }

        void PlayClick()
        {
            if (uiClick) effects.PlayOneShot(uiClick, 0.65f);
        }

        void PlayNarration(AudioClip clip)
        {
            narration.Stop();
            if (clip) narration.PlayOneShot(clip);
        }

        void Refresh()
        {
            bool comparing = phase == Phase.Compare;
            bool predicting = phase == Phase.Predict;
            bool rating = phase == Phase.Confidence;
            bool ready = comparing && BothLifted && !Busy;
            panelHeading.text = phase switch
            {
                Phase.Tutorial => Busy ? "큐브를 놓아 받침대로 돌려보내세요" : "큐브에 손을 가까이 대고 그립으로 잡으세요",
                Phase.Predict => "외형만 보고 예상해 주세요",
                Phase.Compare => ready ? "체감 무게를 선택해 주세요" : Busy ? "큐브를 놓아 받침대로 돌려보내세요" : "두 큐브를 한 번씩 들어 보세요",
                Phase.Confidence => "확신 정도   1 낮음 · 5 높음",
                Phase.Transfer => "다음 상품 준비 중",
                Phase.Complete => "출구가 열렸습니다",
                _ => "중앙 홀로 이동 중"
            };
            for (int i = 0; i < choices.Length; i++)
                Paint(choices[i], choiceLabels[i], (predicting || comparing) && (i != 1 || stageIndex == 3),
                    predicting || ready, choiceValues[i] == (predicting ? prediction : choice));
            for (int i = 0; i < confidenceButtons.Length; i++)
                Paint(confidenceButtons[i], (i + 1).ToString(), rating, rating, confidence == i + 1);
            Paint(confirm, predicting ? "예상 확정" : "판단 확정", predicting || comparing || rating,
                (predicting && prediction != WeightChoice.None) || (ready && choice != WeightChoice.None) || (rating && confidence > 0), style: MuseumButton.Style.Primary);
            Paint(exit, "중앙 홀로 돌아가기", phase == Phase.Complete || phase == Phase.Leaving,
                phase == Phase.Complete && SceneTransition.CanLoad("CentralHall"), style: MuseumButton.Style.Exit);
        }

        static void Paint(MuseumButton button, string label, bool visible, bool enabled, bool selected = false,
            MuseumButton.Style style = MuseumButton.Style.Secondary)
        {
            button.gameObject.SetActive(visible);
            if (!visible) return;
            button.SetStyle(enabled ? style : MuseumButton.Style.Disabled);
            button.SetText(label, selected ? "선택 ·" : "");
            if (selected && enabled) button.GetComponent<Image>().color = MuseumPalette.Weight;
        }

        void CloseLogger()
        {
            var closing = logger;
            logger = null;
            try { closing?.Close(); }
            catch (System.IO.IOException e) { Debug.LogWarning($"Weight CSV close failed: {e.Message}", this); }
        }

        void OnDestroy()
        {
            CloseLogger();
            if (stageDone) Destroy(stageDone);
        }
    }
}
