using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// ABILITY / UNIT 03 — 기록 발급기 (무인 발권기). 검정이 끝나면 램프가 켜지고 기록표가 출력구에서 천천히 나온다.
    /// 기록표는 손으로 잡아 볼 수 있다(추가 연출). 잡지 않아도 기록·관람 완료는 막히지 않는다.
    /// </summary>
    public class RecordUnit : MonoBehaviour
    {
        public Renderer lamp;
        public Material lampOff, lampOn;
        public Transform card;                 // paper + RecordCard canvas
        public Vector3 cardHiddenLocal, cardShownLocal;
        public float printSeconds = 3.2f;
        public RecordCard record;
        public AudioSource source;
        public TMP_Text screenTitle, screenBody;
        public GameObject screenButtons;
        public MuseumButton doneButton, retryButton;
        public ConsoleButton doneConsole;      // physical "관람 완료" button

        public System.Action Done, Retry, Printed;
        public bool Issued { get; private set; }

        float _t = -1f;
        AudioClip _print;
        XRGrabInteractable _grab;
        Rigidbody _rb;

        void Awake()
        {
            _print = AbilitySfx.Print(printSeconds);
            if (card) { _grab = card.GetComponent<XRGrabInteractable>(); _rb = card.GetComponent<Rigidbody>(); }
            if (doneButton) doneButton.Button.onClick.AddListener(() => Done?.Invoke());
            if (retryButton) retryButton.Button.onClick.AddListener(() => Retry?.Invoke());
            if (doneConsole) doneConsole.Pressed += _ => { if (Issued && _t < 0f) Done?.Invoke(); };
        }

        public void Idle()
        {
            Issued = false; _t = -1f;
            if (lamp && lampOff) lamp.sharedMaterial = lampOff;
            if (card)
            {
                if (_rb) { _rb.isKinematic = true; _rb.useGravity = false; }
                card.SetParent(transform, false);
                card.localPosition = cardHiddenLocal; card.localRotation = Quaternion.identity;
                card.gameObject.SetActive(false);
            }
            if (screenTitle) screenTitle.text = "ABILITY / UNIT 03";
            if (screenBody) screenBody.text = "RECORD UNIT\n모든 검정을 마치면 기록표가 발급됩니다.";
            if (screenButtons) screenButtons.SetActive(false);
            if (doneConsole) doneConsole.armed = false;
        }

        bool certified;

        public void Issue(bool completed = true)
        {
            certified = completed;
            Issued = true;
            if (lamp && lampOn) lamp.sharedMaterial = lampOn;
            if (screenTitle) screenTitle.text = "ABILITY CERTIFICATE";
            if (screenBody) screenBody.text = "기록표를 발급하고 있습니다…";
            if (card)
            {
                card.gameObject.SetActive(true);
                card.localPosition = cardHiddenLocal;
                if (_grab) _grab.enabled = false;
            }
            if (source) source.PlayOneShot(_print);
            _t = 0f;
        }

        void Update()
        {
            if (_t < 0f || card == null) return;
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / printSeconds);
            // stepwise feed like a receipt printer (smooth inside each step, no flashing)
            float stepped = (Mathf.Floor(k * 8f) + Mathf.SmoothStep(0f, 1f, (k * 8f) % 1f)) / 8f;
            card.localPosition = Vector3.Lerp(cardHiddenLocal, cardShownLocal, Mathf.Min(stepped, 1f));
            if (k >= 1f)
            {
                _t = -1f;
                if (_grab) _grab.enabled = true;
                if (screenBody) screenBody.text = (certified ? "행동 수행 인증 완료" : "인증 중단") + $"   {MuseumSession.CompletedCount}/3\n관람 완료 버튼을 눌러 중앙 홀로 돌아가세요.";
                if (screenButtons) screenButtons.SetActive(true);
                if (doneConsole) doneConsole.armed = true;
                Printed?.Invoke();
            }
        }
    }
}
