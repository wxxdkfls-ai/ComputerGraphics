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
