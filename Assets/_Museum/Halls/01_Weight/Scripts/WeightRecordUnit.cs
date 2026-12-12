using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Weight
{
    /// <summary>
    /// ZONE E — WEIGHT / UNIT 05 RECORD UNIT. 영업 종료 후 업무 기록표가 출력구에서 단계적으로 나온다(잡아 볼 수 있음).
    /// 출력이 끝나면 초록 "관람 완료" 물리 버튼이 켜진다. 기록표를 잡지 않아도 관람 완료는 막히지 않는다.
    /// </summary>
    public sealed class WeightRecordUnit : MonoBehaviour
    {
        public Transform card;
        public Vector3 cardHidden, cardShown;
        public float printSeconds = 3.2f;
        public RecordCard record;
        public Renderer lamp;
        public Material lampOff, lampOn;
        public TMP_Text screen;
        public PhysicalButton completeButton;
        public AudioSource source;
        public AudioClip printClip;
        public System.Action Printed;

        float t = -1f;
        XRGrabInteractable grab;

        void Awake() { if (card) grab = card.GetComponent<XRGrabInteractable>(); }

        public void Idle()
        {
            t = -1f;
            if (lamp && lampOff) lamp.sharedMaterial = lampOff;
            if (card) { card.SetParent(transform, false); card.localPosition = cardHidden; card.localRotation = Quaternion.identity; card.gameObject.SetActive(false); }
            if (screen) screen.text = "WEIGHT / UNIT 05\nRECORD UNIT\n\n영업 종료 후 업무 기록표가 발급됩니다.";
            if (completeButton) completeButton.SetInteractable(false);
        }

        bool certified;

        public void Issue(bool completed = true)
        {
            certified = completed;
            if (lamp && lampOn) lamp.sharedMaterial = lampOn;
            if (screen) screen.text = "WEIGHT INSPECTION RECORD\n\n기록표를 발급하고 있습니다…";
            if (card) { card.gameObject.SetActive(true); card.localPosition = cardHidden; if (grab) grab.enabled = false; }
            if (source && printClip) source.PlayOneShot(printClip);
            t = 0f;
        }

        void Update()
        {
            if (t < 0f || !card) return;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / printSeconds);
            float stepped = (Mathf.Floor(k * 8f) + Mathf.SmoothStep(0f, 1f, (k * 8f) % 1f)) / 8f;
            card.localPosition = Vector3.Lerp(cardHidden, cardShown, Mathf.Min(stepped, 1f));
            if (k < 1f) return;
            t = -1f;
            if (grab) grab.enabled = true;
            if (screen) screen.text = (certified ? "감각 인증 완료" : "인증 중단") + $"\n퇴실 승인 {MuseumSession.CompletedCount}/3\n\n초록 버튼을 눌러\n중앙 홀로 돌아가세요.";
            if (completeButton) completeButton.SetInteractable(true);
            Printed?.Invoke();
        }
    }
}
