using TMPro;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 관람 패스 보관대 — 플레이어의 오른쪽 허리 앞에 떠 있는 작은 카드 홀더. 머리 방향을 천천히 따라온다(시야를 가리지 않는 높이).
    /// 패스를 발급받은 뒤에는 중앙 홀·마지막 전시실 어디서든 여기서 같은 카드를 꺼낼 수 있다.
    /// </summary>
    public class PassDock : MonoBehaviour
    {
        public static PassDock Instance { get; private set; }
        public VisitorPass Pass { get; private set; }
        public Transform anchor;
        [Tooltip("머리 아래 높이 (m)")] public float drop = 0.62f;
        [Tooltip("앞쪽 거리 (m)")] public float forward = 0.34f;
        [Tooltip("오른쪽 거리 (m)")] public float side = 0.24f;
        XRRig _rig;
        float _yaw;

        /// <summary>장면에 보관대와 카드를 만든다. 패스를 아직 발급받지 않았다면 카드는 만들지 않는다.</summary>
        public static PassDock Ensure(VisitorPass prefab)
        {
            if (Instance) { if (MuseumSession.PassIssued && !Instance.Pass) Instance.Spawn(prefab); return Instance; }
            var go = new GameObject("PassDock");
            var dock = go.AddComponent<PassDock>();
            dock.BuildHolder();
            if (MuseumSession.PassIssued && prefab) dock.Spawn(prefab);
            return dock;
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public VisitorPass Spawn(VisitorPass prefab)
        {
            if (Pass || !prefab) return Pass;
            Pass = Instantiate(prefab);
            Pass.name = "VisitorPass";
            Pass.SetHome(anchor, true);
            return Pass;
        }

        /// <summary>발급기에서 나온 카드를 보관대 소속으로 넘긴다 (처음 손에서 놓으면 여기로 돌아온다).</summary>
        public void Adopt(VisitorPass pass) { Pass = pass; pass.SetHome(anchor, false); }

        void BuildHolder()
        {
            anchor = new GameObject("Anchor").transform;
            anchor.SetParent(transform, false);
            anchor.localPosition = new Vector3(0, 0.035f, 0);
            anchor.localRotation = Quaternion.Euler(55f, 0, 0);
            // 얇은 차콜 받침 + "관람 패스" 표기 (콜라이더 없음)
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(plate.GetComponent<Collider>());
            plate.name = "Holder";
            plate.transform.SetParent(transform, false);
            plate.transform.localPosition = new Vector3(0, 0.03f, 0.004f);
            plate.transform.localRotation = Quaternion.Euler(55f, 0, 0);
            plate.transform.localScale = new Vector3(0.11f, 0.075f, 0.006f);
            var r = plate.GetComponent<Renderer>();
            r.material.color = MuseumPalette.Charcoal;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var c = new GameObject("Label", typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
            c.SetParent(transform, false);
            c.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            c.sizeDelta = new Vector2(220, 40);
            c.localScale = Vector3.one * 0.0005f;
            c.localPosition = new Vector3(0, -0.05f, -0.02f);
            c.localRotation = Quaternion.Euler(55f, 0, 0) * Quaternion.Euler(0, 0, 0);
            var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(c, false);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one; t.rectTransform.sizeDelta = Vector2.zero;
            t.text = "관람 패스  ·  PASS"; t.fontSize = 24; t.alignment = TextAlignmentOptions.Center; t.color = MuseumPalette.Ivory; t.raycastTarget = false;
            var bg = new GameObject("Bg", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>();
            bg.rectTransform.SetParent(c, false); bg.rectTransform.SetAsFirstSibling();
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one; bg.rectTransform.sizeDelta = Vector2.zero;
            bg.color = MuseumPalette.Charcoal; bg.raycastTarget = false;
        }

        void LateUpdate()
        {
            if (!_rig) _rig = XRRig.Instance;
            if (!_rig || !_rig.head) return;
            var head = _rig.head;
            var f = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (f.sqrMagnitude > 1e-4f)
            {
                float target = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                // 고개를 크게 돌릴 때만 천천히 따라온다 (시선을 따라다니는 UI가 아니다)
                float delta = Mathf.DeltaAngle(_yaw, target);
                if (Mathf.Abs(delta) > 35f) _yaw += delta * Mathf.Clamp01(Time.deltaTime * 2.5f);
            }
            var rot = Quaternion.Euler(0, _yaw, 0);
            float floor = _rig.origin ? _rig.origin.position.y : 0f;
            var pos = head.position + rot * new Vector3(side, 0, forward);
            pos.y = Mathf.Max(floor + 0.7f, head.position.y - drop);
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
