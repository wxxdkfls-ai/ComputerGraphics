using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace MuseumOfLies.Common
{
    /// <summary>Immediate independent menu (left controller menu button/Escape), usable during speech.</summary>
    public class MuseumSafetyMenu : MonoBehaviour
    {
        public GameObject panel;
        public GameObject developmentPreview;
        InputAction menu;
        bool open;
        void Awake()
        {
            if (developmentPreview) developmentPreview.SetActive(Debug.isDebugBuild);
            menu = new InputAction("MuseumMenu", InputActionType.Button);
            menu.AddBinding("<XRController>{LeftHand}/menuButton"); menu.AddBinding("<Keyboard>/escape");
        }
        void OnEnable() { menu.Enable(); }
        void OnDisable() { menu.Disable(); }
        void OnDestroy() { menu.Dispose(); if (open) Time.timeScale = 1f; }
        void Update()
        {
            if (menu.WasPressedThisFrame()) Toggle();
            if (open && panel && Camera.main)
            {
                var head = Camera.main.transform;
                float distance = Physics.Raycast(head.position, head.forward, out var hit, 1.6f, ~0, QueryTriggerInteraction.Ignore)
                    ? Mathf.Clamp(hit.distance - .15f, .4f, 1.5f) : 1.5f;
                panel.transform.localScale = Vector3.one * (.001f * distance / 1.5f);
                panel.transform.position = head.position + head.forward * distance;
                panel.transform.rotation = Quaternion.LookRotation(head.forward, Vector3.up);
            }
        }
        public void Toggle()
        {
            open = !open; panel.SetActive(open);
            if (open) RefreshLabels();
            Time.timeScale = open ? 0f : 1f;
        }
        // ── ACCESSIBILITY / 체험 설정 (피드백 06)
        public TMPro.TMP_Text voiceLabel, moveLabel, movementModeLabel;
        void RefreshLabels()
        {
            if (voiceLabel) voiceLabel.text = $"음성 안내 속도  {MuseumSettings.VoiceRate:0.##}×";
            if (moveLabel) moveLabel.text = $"스틱 이동 속도  {MuseumSettings.MoveSpeed:0.0} m/s";
            // 버튼 라벨도 실제 값과 맞춘다 (씬에 저장된 예전 숫자 대신)
            if (panel)
                foreach (var t in panel.GetComponentsInChildren<TMP_Text>(true))
                {
                    string[] names = { "느리게", "보통", "빠르게" };
                    for (int i = 0; i < 3; i++)
                        if (t.text.StartsWith(names[i]) && t != moveLabel) t.text = $"{names[i]} {(XRRig.Instance ? XRRig.Instance.SpeedFor(i) : MuseumSettings.MoveSpeeds[i]):0.0}";
                }
            if (movementModeLabel) movementModeLabel.text = MuseumSettings.HoldToTeleport ? "이동 방식  걷기 + 순간이동" : "이동 방식  스틱 이동";
        }
        public const string Instructions = "왼쪽 메뉴 버튼 / Esc로 열기·닫기\n왼쪽 스틱 이동 · 오른쪽 스틱 회전\n트리거 선택 · 그립 잡기";
        void Start()
        {
            if (panel)
            {
                var info = panel.transform.Find("Info")?.GetComponent<TMP_Text>();
                if (info) info.text = Instructions;
            }
            RefreshLabels();
        }
        public void Voice100() { MuseumSettings.VoiceRate = 1.0f; RefreshLabels(); }
        public void Voice125() { MuseumSettings.VoiceRate = 1.25f; RefreshLabels(); }
        public void Voice150() { MuseumSettings.VoiceRate = 1.5f; RefreshLabels(); }
        public void Voice200() { MuseumSettings.VoiceRate = 2.0f; RefreshLabels(); }
        public void MoveSlow() { MuseumSettings.MoveLevel = 0; RefreshLabels(); }
        public void MoveNormal() { MuseumSettings.MoveLevel = 1; RefreshLabels(); }
        public void MoveFast() { MuseumSettings.MoveLevel = 2; RefreshLabels(); }
        public void UseTeleportMovement() { MuseumSettings.HoldToTeleport = true; RefreshLabels(); }
        public void UseSmoothMovement() { MuseumSettings.HoldToTeleport = false; RefreshLabels(); }
        public void ReplayVoice() => DialogueManager.Replay();
        public void SkipVoice() => DialogueManager.Skip();

        public void ReturnHall()
        {
            Time.timeScale = 1f;
            MuseumSession.SetRecord((MuseumSession.CurrentHall ?? "Museum") + ".interruption", "safety_exit");
            MuseumSession.Export();
            SceneTransition.Load("CentralHall");
        }
        public void PreviewTruth()
        {
            if (!Debug.isDebugBuild) return;
            Time.timeScale=1f;
            MuseumSession.SetRecord("Museum.development_preview", "TruthRoom; missing records remain unmeasured");
            MuseumSession.Export(); SceneTransition.Load("TruthRoom");
        }
        public void EndVisit()
        {
            Time.timeScale = 1f;
            MuseumSession.FinishMuseum();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
