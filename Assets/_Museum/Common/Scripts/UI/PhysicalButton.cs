using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 공통 물리 버튼 — 손(컨트롤러 끝)으로 직접 누르거나, 레이를 대고 트리거/그립으로 누른다.
    /// 실제로 내려갔다 올라오고(캡이 다시 올라와야 다음 입력), 클릭음 + UI 확인 진동 + 테두리 점등.
    /// 비활성 상태는 채도를 낮춘 캡 + 라벨 유지 (색만으로 상태를 구분하지 않는다). 생성: MuseumDeviceKit.RoundButton().
    /// </summary>
    public class PhysicalButton : MonoBehaviour
    {
        public Transform cap;
        public float pressDepth = 0.012f;
        public float radius = 0.055f;
        public float capHalfHeight = 0.012f;
        [Tooltip("Points that can press the button (auto: the controllers' poke points)")]
        public Transform[] pokers;
        public Renderer capRenderer;
        public Material activeMat, disabledMat;
        public Renderer ring;
        public Material ringNormal, ringLit;
        public TMP_Text label;
        public AudioSource source;
        public AudioClip click, deny;
        public bool interactable = true;
        [Header("Interaction color (MAT_Interaction_*) — set in the prefab instance")]
        public MuseumPalette.Signal signal = MuseumPalette.Signal.Red;
        public Material[] signalMats = new Material[4], signalOffMats = new Material[4];
        [Tooltip("Latching switch: the cap stays down while true")]
        public bool holdDown;
        public UnityEvent onPressed = new UnityEvent();
        public event System.Action Pressed, Denied;

        Vector3 _rest;
        bool _down;
        float _anim, _flash;
        XRSimpleInteractable _ray;

        void Awake()
        {
            ApplySignal();
            if (cap) _rest = cap.localPosition;
            _ray = GetComponentInChildren<XRSimpleInteractable>();
            if (_ray) _ray.selectEntered.AddListener(_ => { _anim = 0.18f; Fire(); });
            SetInteractable(interactable);
        }

        void Start()
        {
            if ((pokers == null || pokers.Length == 0) && XRRig.Instance)
            {
                var list = new System.Collections.Generic.List<Transform>();
                foreach (var hand in new[] { XRRig.Instance.leftHand, XRRig.Instance.rightHand })
                {
                    if (!hand) continue;
                    Transform poke = null;
                    foreach (var t in hand.GetComponentsInChildren<Transform>(true)) if (t.name == "Poke Point") { poke = t; break; }
                    list.Add(poke ? poke : hand);
                }
                pokers = list.ToArray();
            }
        }

        void OnValidate() => ApplySignal();

        /// <summary>Applies the chosen Signal color (keeps custom materials if the palette arrays are empty).</summary>
        public void ApplySignal()
        {
            int i = (int)signal;
            if (signalMats == null || signalMats.Length < 4 || !signalMats[i]) return;
            activeMat = signalMats[i];
            if (signalOffMats != null && signalOffMats.Length > i && signalOffMats[i]) disabledMat = signalOffMats[i];
            if (capRenderer) capRenderer.sharedMaterial = interactable ? activeMat : disabledMat;
        }

        public void SetInteractable(bool on)
        {
            interactable = on;
            if (capRenderer && activeMat && disabledMat) capRenderer.sharedMaterial = on ? activeMat : disabledMat;
        }

        public void Flash(float seconds = 0.3f) { _flash = seconds; if (ring && ringLit) ring.sharedMaterial = ringLit; }

        bool _hover;
        /// <summary>다른 손(예: 신체관 HAND 03)이 버튼 위에 있을 때 테두리를 밝힌다. 입력은 하지 않는다.</summary>
        public void SetHover(bool on)
        {
            if (_hover == on) return;
            _hover = on;
            if (_flash <= 0f && ring && ringLit && ringNormal) ring.sharedMaterial = on ? ringLit : ringNormal;
        }
        /// <summary>손가락 접촉 없이 누른다 (신체관 HAND 03 트리거 입력). 비활성 버튼이면 거부음.</summary>
        public void PressRemote() { _anim = 0.18f; Fire(); }

        void Update()
        {
            if (_flash > 0f) { _flash -= Time.deltaTime; if (_flash <= 0f && ring && ringNormal) ring.sharedMaterial = _hover && ringLit ? ringLit : ringNormal; }
            if (_anim > 0f) _anim -= Time.deltaTime;
            float push = 0f;
            if (cap && pokers != null)
            {
                var topLocal = transform.InverseTransformPoint(cap.parent.TransformPoint(_rest + Vector3.up * capHalfHeight));
                foreach (var p in pokers)
                {
                    if (!p || !p.gameObject.activeInHierarchy) continue;
                    var local = transform.InverseTransformPoint(p.position);
                    if (new Vector2(local.x - topLocal.x, local.z - topLocal.z).magnitude > radius) continue;
                    float below = topLocal.y + 0.006f - local.y;
                    if (below > 0f && below < 0.1f) push = Mathf.Max(push, below);
                }
            }
            if (cap) cap.localPosition = _rest - Vector3.up * Mathf.Clamp(Mathf.Max(push, _anim > 0f ? pressDepth : 0f, holdDown ? pressDepth * 0.6f : 0f), 0f, pressDepth);
            bool down = push >= pressDepth * 0.75f;
            if (down && !_down) Fire();
            if (down) _down = true; else if (push < pressDepth * 0.3f) _down = false;
        }

        void Fire()
        {
            if (!interactable)
            {
                if (source && deny) source.PlayOneShot(deny, 0.6f);
                Denied?.Invoke();
                return;
            }
            if (source && click) source.PlayOneShot(click);
            MuseumHaptics.UITick();
            Flash();
            onPressed?.Invoke();
            Pressed?.Invoke();
        }
    }
}
