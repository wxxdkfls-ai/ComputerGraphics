using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 관람 패스 홀더 — 오른쪽 허리 앞의 물리적인 카드 홀더 (Common/Resources/XR/PF_PassHolder, 빌더: MuseumQuestKit.BuildPassHolder).
    /// 위치: XR Origin 기준 신체 좌표. 머리의 Pitch·Roll은 따르지 않고(고개를 숙여도 도망가지 않음) Yaw만 크게 돌릴 때 천천히 따라온다.
    /// 높이는 서 있을 때의 눈높이(천천히 갱신)에서 계산해 고개를 숙여도 내려가지 않는다. 손이 가까이 있으면(카드를 잡으려 할 때) 움직이지 않는다.
    /// 스틱 이동은 XR Origin 기준이라 그대로 따라온다. 카드 논리 상태(발급·태그·EXHIBIT·번호)는 MuseumSession에 있다 → 씬마다 같은 카드.
    /// 어느 공간에서든 XRRig 시작 시 한 개만 만들어진다(Ensure). 홀더·카드에는 런타임 기본 재질을 쓰지 않는다(Quest 빌드의 분홍 표시 방지).
    /// </summary>
    public class PassDock : MonoBehaviour
    {
        public const string HolderPath = "XR/PF_PassHolder", PassPath = "XR/PF_VisitorPass";
        public static PassDock Instance { get; private set; }
        public VisitorPass Pass { get; private set; }

        [Header("Holder parts (prefab)")]
        public Transform anchor;                 // 카드가 꽂히는 자리
        public Renderer led;
        public Material ledOff, ledStored, ledAttention;
        public GameObject attentionGuide;        // 찾지 못할 때만 켜지는 얇은 안내 테두리 (점멸 없음)
        public AudioSource source;
        public AudioClip seatClip;

        [Header("Body placement (XR Origin 기준)")]
        [Tooltip("서 있을 때 눈높이에서 아래로 (m)")] public float drop = 0.68f;
        [Tooltip("몸 중심에서 앞으로 (m)")] public float forward = 0.2f;
        [Tooltip("몸 중심에서 오른쪽으로 (m)")] public float side = 0.2f;
        [Tooltip("홀더 기울기 — 위를 보는 각도 (°). 내려다보면 카드 앞면이 보인다")] public float tilt = 40f;
        [Tooltip("이 각도 이상 몸을 돌리면 따라온다 (°)")] public float yawThreshold = 40f;
        [Tooltip("따라오는 속도")] public float follow = 2.5f;
        [Tooltip("손이 이 거리 안에 있으면 홀더를 움직이지 않는다 (m) — 차렷 자세의 손은 이보다 멀다")] public float freezeRadius = 0.15f;
        [Tooltip("최소 높이 (바닥에서, m)")] public float minHeight = 0.7f;
        [Tooltip("카드가 필요할 때 홀더에 그대로 있으면 음성 안내까지 (s)")] public float hintAfter = 4f;
        [Tooltip("그래도 꺼내지 않으면 안내 테두리를 켜기까지 (s)")] public float guideAfter = 9f;

        XRRig _rig;
        float _yaw, _eye = -1f, _attentionT;
        bool _attention, _placed, _hinted;
        Vector3 _localPos;

        /// <summary>현재 씬에 홀더를 하나 만들고, 발급된 패스가 있으면 같은 카드를 꽂는다.</summary>
        public static PassDock Ensure(VisitorPass prefab = null)
        {
            if (!prefab) prefab = Resources.Load<VisitorPass>(PassPath);
            if (Instance) { if (MuseumSession.PassIssued && !Instance.Pass) Instance.Spawn(prefab); return Instance; }
            var holderPrefab = Resources.Load<PassDock>(HolderPath);
            if (!holderPrefab) { Debug.LogWarning("[PassDock] missing Resources/" + HolderPath); return null; }
            var dock = Instantiate(holderPrefab);
            dock.name = "PassHolder";
            if (MuseumSession.PassIssued && prefab) dock.Spawn(prefab);
            return dock;
        }

        void Awake() { Instance = this; SetLed(); if (attentionGuide) attentionGuide.SetActive(false); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public VisitorPass Spawn(VisitorPass prefab)
        {
            if (Pass || !prefab) return Pass;
            // 씬에 이미 카드가 있으면(예: 발급구에서 아직 집지 않은 카드) 새로 만들지 않는다 → 중복 없음
            if (FindFirstObjectByType<VisitorPass>()) return null;
            Pass = Instantiate(prefab);
            Pass.name = "VisitorPass";
            Bind(Pass);
            Pass.SetHome(anchor, true);
            SetLed();
            return Pass;
        }

        /// <summary>발급기에서 나온 카드를 홀더 소속으로 넘긴다 (손에서 놓으면 여기로 돌아온다).</summary>
        public void Adopt(VisitorPass pass) { Pass = pass; Bind(pass); pass.SetHome(anchor, false); SetLed(); }

        void Bind(VisitorPass p)
        {
            p.Seated -= OnSeated; p.Seated += OnSeated;
            p.Locked = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "DoNothing";   // DO NOTHING: 카드 조작이 행동을 유발하지 않게
        }

        void OnSeated(bool byHand)
        {
            if (byHand && source && seatClip) source.PlayOneShot(seatClip, 0.6f);
            if (byHand) MuseumHaptics.UITick();
            SetLed();
        }

        /// <summary>카드가 필요한 순간(최초 태그 · 최종 태그)에만 표시등을 켠다. 오래 찾지 못하면 안내 테두리.</summary>
        public void Attention(bool on) { _attention = on; _attentionT = 0f; _hinted = false; SetLed(); if (!on && attentionGuide) attentionGuide.SetActive(false); }
        public bool CardInHolder => Pass && Pass.AtHome;

        void SetLed()
        {
            if (!led) return;
            var m = _attention && CardInHolder ? ledAttention : CardInHolder ? ledStored : ledOff;
            if (m) led.sharedMaterial = m;
        }

        void LateUpdate()
        {
            if (!_rig) _rig = XRRig.Instance;
            if (!_rig || !_rig.head || !_rig.origin) return;
            var origin = _rig.origin;
            var head = _rig.head;
            // 몸 중심 추정: 눈 위치에서 목 쪽으로 (고개를 숙이거나 돌려도 크게 움직이지 않는 점)
            var neck = head.position + head.rotation * new Vector3(0f, -0.1f, -0.09f);
            var neckLocal = origin.InverseTransformPoint(neck);
            float eyeLocal = origin.InverseTransformPoint(head.position).y;
            _eye = _eye < 0f ? eyeLocal : (eyeLocal > _eye ? Mathf.Lerp(_eye, eyeLocal, Time.deltaTime * 2f) : Mathf.Lerp(_eye, eyeLocal, Time.deltaTime * 0.15f));   // 숙일 때는 아주 천천히
            var f = Vector3.ProjectOnPlane(origin.InverseTransformDirection(head.forward), Vector3.up);
            float target = f.sqrMagnitude > 1e-4f ? Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg : _yaw;
            if (!_placed) _yaw = target;

            bool handNear = HandNear(_rig.leftHand) || HandNear(_rig.rightHand) || (Pass && Pass.Held);
            if (!handNear)
            {
                float delta = Mathf.DeltaAngle(_yaw, target);
                if (Mathf.Abs(delta) > yawThreshold) _yaw += delta * Mathf.Clamp01(Time.deltaTime * follow);
                var rot = Quaternion.Euler(0, _yaw, 0);
                var want = new Vector3(neckLocal.x, Mathf.Max(minHeight, _eye - drop), neckLocal.z) + rot * new Vector3(side, 0, forward);
                _localPos = _placed ? Vector3.Lerp(_localPos, want, Mathf.Clamp01(Time.deltaTime * follow * 2f)) : want;
                _placed = true;
            }
            transform.SetPositionAndRotation(origin.TransformPoint(_localPos), origin.rotation * Quaternion.Euler(0, _yaw, 0) * Quaternion.Euler(tilt, 0, 0));   // 윗부분이 앞으로 기울어 카드 앞면(-Z)이 위·뒤(플레이어)를 본다

            if (_attention && CardInHolder)
            {
                _attentionT += Time.deltaTime;
                if (!_hinted && _attentionT > hintAfter) { _hinted = true; DialogueManager.Play("pass_take"); }   // "오른쪽 허리의 관람 패스를 꺼내 주십시오."
                if (attentionGuide && _attentionT > guideAfter && !attentionGuide.activeSelf) attentionGuide.SetActive(true);
            }
            else if (attentionGuide && attentionGuide.activeSelf) attentionGuide.SetActive(false);
            SetLed();
        }

        bool HandNear(Transform h) => h && (h.position - transform.position).sqrMagnitude < freezeRadius * freezeRadius;
    }
}
