using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 개발자 이동 메뉴 — 개발 빌드(Development Build)와 에디터에서만 동작한다. 실제 관람 빌드에서는 생성되지 않는다.
    /// 열기: 두 컨트롤러의 스틱을 동시에 눌러 1초 유지 (에디터: F1). 레이로 버튼을 누르면 해당 지점으로 바로 이동한다.
    /// 바로가기로 만든 기록에는 Museum.development_jump가 남아 실제 관람 기록과 구분된다.
    /// </summary>
    public class DevJumpMenu : MonoBehaviour
    {
        const float HoldSeconds = 1f;
        static DevJumpMenu _instance;
        /// <summary>체험관 개발용 상태 표시 (개발 빌드에서만, 메뉴에서 켜고 끈다)</summary>
        public static bool ShowDebug;
        InputAction _left, _right, _key;
        float _held;
        GameObject _panel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Debug.isDebugBuild || _instance) return;
            var go = new GameObject("[DevJumpMenu]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DevJumpMenu>();
        }

        void Awake()
        {
            _left = new InputAction("DevL", InputActionType.Button, "<XRController>{LeftHand}/{Primary2DAxisClick}"); _left.Enable();
            _right = new InputAction("DevR", InputActionType.Button, "<XRController>{RightHand}/{Primary2DAxisClick}"); _right.Enable();
            _key = new InputAction("DevKey", InputActionType.Button, "<Keyboard>/f1"); _key.Enable();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => Close();
        }

        void OnDestroy() { _left?.Dispose(); _right?.Dispose(); _key?.Dispose(); }

        void Update()
        {
            if (_key.WasPressedThisFrame()) { Toggle(); return; }
            bool both = _left.IsPressed() && _right.IsPressed();
            if (!both) { _held = 0f; return; }
            if (_held < 0f) return;                       // 이미 토글됨 — 손을 뗄 때까지 대기
            _held += Time.unscaledDeltaTime;
            if (_held >= HoldSeconds) { _held = -1f; Toggle(); }
        }

        void Toggle() { if (_panel) Close(); else Open(); }
        void Close() { if (_panel) Destroy(_panel); _panel = null; }

        // ───────────── 이동 ─────────────
        static void Prepare(string what)
        {
            Time.timeScale = 1f;
            if (!MuseumSession.Started || MuseumSession.Completed.Count == 0 && !MuseumSession.Registered) MuseumSession.Begin();
            if (!MuseumSession.Registered) MuseumSession.Register(3);
            MuseumSession.IssuePass(); MuseumSession.TagPass();
            MuseumSession.SetRecord("Museum.development_jump", what);
            DialogueManager.StopAll();
        }

        static void ToHall(string hall)
        {
            Prepare(hall);
            if (SceneTransition.CanLoad(hall)) SceneTransition.Load(hall);
        }

        /// <summary>중앙 홀 — completed개의 체험을 마친 상태(모듈은 보관대에 있고 아직 등록 전). registered개는 이미 등록.</summary>
        static void ToCentralHall(int completed, int registered = 0)
        {
            MuseumSession.Begin(); Prepare($"CentralHall modules {completed} registered {registered}");
            for (int i = 0; i < completed && i < MuseumSession.HallIds.Length; i++)
            {
                var h = MuseumSession.HallIds[i];
                MuseumSession.EnterExhibition(h); MuseumSession.CompleteExhibition(h);
                if (i < registered) MuseumSession.RegisterModule(h);
            }
            MuseumSession.CurrentHall = null;
            SceneTransition.Load("CentralHall");
        }

        /// <summary>진실의 방 — 네 검증 완료 상태 + 개발용 샘플 기록 (명백히 표시됨). skipToFinal이면 네 기록 확인을 건너뛰고 최종 등록부터.</summary>
        static void ToTruth(bool skipToFinal)
        {
            MuseumSession.Begin(); Prepare(skipToFinal ? "TruthRoom final" : "TruthRoom");
            foreach (var h in MuseumSession.HallIds) { MuseumSession.EnterExhibition(h); MuseumSession.CompleteExhibition(h); MuseumSession.RegisterModule(h); }
            MuseumSession.ActivateFinal();
            MuseumSession.CurrentHall = null;
            void R(string k, string v) { if (MuseumSession.Record(k) == null) MuseumSession.SetRecord(k, v); }
            R("Registration.self_trust", "어느 정도 신뢰합니다.");
            R("Ability.status", "complete"); R("Ability.self_assessment", "그렇습니다"); R("Ability.corrected_trials", "5"); R("Ability.corrected_catches", "4");
            R("Ability.early_assists", "2"); R("Ability.late_assists", "1");
            R("DoNothing.status", "행동 감지"); R("DoNothing.duration", "46.30"); R("DoNothing.after_stimulus", "yes"); R("DoNothing.reason", "궁금해서");
            MuseumSession.SetRecord("Dev.skip_to_final", skipToFinal ? "1" : "");
            SceneTransition.Load("TruthRoom");
        }

        // ───────────── UI (실행 중 생성 — 씬마다 따로 만들 필요 없음) ─────────────
        void Open()
        {
            var cam = Camera.main; if (!cam) return;
            _panel = new GameObject("DevJumpPanel");
            var canvas = _panel.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = 100;
            _panel.AddComponent<TrackedDeviceGraphicRaycaster>();
            var rt = (RectTransform)_panel.transform; rt.sizeDelta = new Vector2(1000, 1240); rt.localScale = Vector3.one * 0.001f;
            var f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up); if (f.sqrMagnitude < 1e-4f) f = Vector3.forward; f.Normalize();
            rt.position = cam.transform.position + f * 1.1f; rt.rotation = Quaternion.LookRotation(f);
            Img(rt, MuseumPalette.Charcoal, 0, 0, 1000, 1240);
            Txt(rt, "DEVELOPER  ·  개발자 이동", 40, MuseumPalette.Ivory, 40, 30, 920, 60, FontStyles.Bold);
            Txt(rt, "개발 빌드에서만 보입니다. 두 스틱 동시 누르기 1초 / F1로 닫기", 24, Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.6f), 40, 92, 920, 40);
            var items = new List<(string, System.Action, Color)>
            {
                ("중앙 홀  (처음 · 오프닝)", () => { MuseumSession.Begin(); MuseumSession.SetRecord("Museum.development_jump", "CentralHall opening"); SceneTransition.Load("CentralHall"); }, MuseumPalette.Ivory),
                ("중앙 홀  (모듈 3개 · 미등록)", () => ToCentralHall(3, 0), MuseumPalette.Ivory),
                ("01  무게", () => ToHall("Weight"), MuseumExhibitions.Weight.Color),
                ("02  능력", () => ToHall("Ability"), MuseumExhibitions.Ability.Color),
                ("03  행동", () => ToHall("DoNothing"), MuseumExhibitions.DoNothing.Color),
                ("마지막 전시실  (샘플 기록)", () => ToTruth(false), MuseumPalette.Ivory),
                ("중앙 홀  (2/3 등록)", () => ToCentralHall(3, 2), MuseumPalette.Ivory),
                ("프롤로그  (처음부터)", () => { MuseumSession.Begin(); SceneTransition.Load("Entrance"); }, MuseumPalette.Ivory),
                (ShowDebug ? "디버그 표시 끄기" : "디버그 표시 켜기", () => ShowDebug = !ShowDebug, MuseumPalette.LightGray),
                ("닫기", Close, MuseumPalette.LightGray),
            };
            for (int i = 0; i < items.Count; i++)
            {
                var (label, act, col) = items[i];
                float x = 40 + (i % 2) * 470, y = 160 + (i / 2) * 175;
                var b = Img(rt, col, x, y, 450, 150);
                var btn = b.gameObject.AddComponent<Button>();
                var colors = btn.colors; colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f); btn.colors = colors;
                var a = act; btn.onClick.AddListener(() => { a(); if (a != (System.Action)Close) Close(); });
                Txt(b.rectTransform, label, 34, MuseumPalette.Black, 0, 0, 450, 150, FontStyles.Bold, TextAlignmentOptions.Center);
            }
        }

        static Image Img(RectTransform parent, Color c, float x, float y, float w, float h)
        {
            var go = new GameObject("Img", typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
            var i = go.AddComponent<Image>(); i.color = c; return i;
        }

        static TMP_Text Txt(RectTransform parent, string s, float size, Color c, float x, float y, float w, float h, FontStyles style = FontStyles.Normal, TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
        {
            var go = new GameObject("Text", typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
            var t = go.AddComponent<TextMeshProUGUI>(); t.text = s; t.fontSize = size; t.color = c; t.fontStyle = style; t.alignment = al; t.raycastTarget = false; return t;
        }
    }
}
