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
                panel.transform.position = head.position + head.forward * 1.5f;
                panel.transform.rotation = Quaternion.LookRotation(head.forward, Vector3.up);
            }
        }
        public void Toggle()
        {
            open = !open; panel.SetActive(open);
            Time.timeScale = open ? 0f : 1f;
        }
        // ── ACCESSIBILITY / 체험 설정 (피드백 06)
        public TMPro.TMP_Text voiceLabel, moveLabel, movementModeLabel;
        void RefreshLabels()
        {
            if (voiceLabel) voiceLabel.text = $"음성 안내 속도  {MuseumSettings.VoiceRate:0.##}×";
            if (moveLabel) moveLabel.text = $"스틱 이동 속도  {MuseumSettings.MoveSpeed:0.0} m/s";
            if (movementModeLabel) movementModeLabel.text = MuseumSettings.HoldToTeleport ? "이동 방식  걷기 + 순간이동" : "이동 방식  스틱 이동";
        }
        public const string Instructions = "왼쪽 메뉴 버튼 / Esc로 열기·닫기\n왼쪽 스틱 이동 · 오른쪽 스틱 회전\n트리거 선택 · 그립 잡기";
        void Start()
        {
            // 순간이동 없음 — 이동 방식 선택 줄을 숨기고 안내문을 맞춘다 (이미 만들어진 씬의 메뉴도 그대로 적용)
            if (panel)
            {
                var info = panel.transform.Find("Info")?.GetComponent<TMP_Text>(); if (info) info.text = Instructions;
                if (movementModeLabel) movementModeLabel.gameObject.SetActive(false);
                if (voiceLabel) voiceLabel.gameObject.SetActive(false);   // 음성 속도 조절 없음 — 항상 원래 속도
                foreach (var b in panel.GetComponentsInChildren<MuseumButton>(true))
                {
                    var t = b.GetComponentInChildren<TMP_Text>(true)?.text ?? "";
                    if (t.Contains("×")) b.gameObject.SetActive(false);
                }
                foreach (var b in panel.GetComponentsInChildren<MuseumButton>(true))
                {
                    var t = b.GetComponentInChildren<TMP_Text>(true)?.text ?? "";
                    if (t.Contains("순간이동") || t.StartsWith("스틱 이동")) b.gameObject.SetActive(false);
                }
            }
            RefreshLabels();
        }
        public void Voice100() { MuseumSettings.VoiceRate = 1.0f; RefreshLabels(); }
        public void Voice125() { MuseumSettings.VoiceRate = 1.25f; RefreshLabels(); }
        public void Voice150() { MuseumSettings.VoiceRate = 1.5f; RefreshLabels(); }
        public void Voice200() { MuseumSettings.VoiceRate = 2.0f; RefreshLabels(); }
        public void MoveSlow() { MuseumSettings.MoveSpeed = MuseumSettings.MoveSpeeds[0]; RefreshLabels(); }
        public void MoveNormal() { MuseumSettings.MoveSpeed = MuseumSettings.MoveSpeeds[1]; RefreshLabels(); }
        public void MoveFast() { MuseumSettings.MoveSpeed = MuseumSettings.MoveSpeeds[2]; RefreshLabels(); }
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
