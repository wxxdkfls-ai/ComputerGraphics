using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 관람 패스 (실제로 집을 수 있는 카드). 논리 상태는 MuseumSession(PassIssued/PassTagged/PassIsExhibit)에 있고,
    /// 이 오브젝트는 그 상태를 보여 주는 "몸"일 뿐이다 — 씬이 바뀌거나 잃어버려도 PassDock이 같은 카드를 다시 만든다.
    /// 손에서 놓으면 잠시 뒤 허리 앞 보관대(PassDock)로 스스로 돌아간다 → 계속 들고 다닐 필요가 없다.
    /// </summary>
    public class VisitorPass : MonoBehaviour
    {
        public TMP_Text role, number, kind, footer;
        public Renderer face, stripe;
        public Material visitorFace, exhibitFace, visitorStripe, exhibitStripe;
        [Tooltip("놓은 뒤 보관대로 돌아가기까지 기다리는 시간 (s)")]
        public float returnDelay = 1.0f;

        XRGrabInteractable _grab;
        Transform _home;          // dock anchor or dispenser slot
        float _idle;
        bool _returning;
        bool _shownExhibit;

        public bool Held => _grab && _grab.isSelected;
        public Transform HoldingHand => Held && _grab.interactorsSelecting.Count > 0 ? _grab.interactorsSelecting[0].transform : null;
        public bool AtHome => _home && transform.parent == _home && !_returning;

        void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            if (_grab)
            {
                _grab.retainTransformParent = false;
                _grab.selectEntered.AddListener(_ => { _returning = false; transform.SetParent(null, true); });
                _grab.selectExited.AddListener(_ => _idle = 0f);
            }
            Apply();
        }

        void Start()
        {
            // 패스가 플레이어 이동(CharacterController)을 막지 않게 한다
            var cc = XRRig.Instance && XRRig.Instance.origin ? XRRig.Instance.origin.GetComponentInChildren<CharacterController>() : null;
            if (cc) foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, cc);
        }

        public void SetHome(Transform home, bool snap)
        {
            _home = home;
            if (snap && home) { transform.SetParent(home, false); transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity; _returning = false; }
            else { _returning = home != null && !Held; _idle = 0f; }
        }

        /// <summary>VISITOR · ID. 0000 · ACCESS PASS  ↔  EXHIBIT · EXHIBIT NO. 0000 · HUMAN REPLICA (엔딩).</summary>
        public void Apply()
        {
            bool exhibit = MuseumSession.PassIsExhibit;
            _shownExhibit = exhibit;
            string n = MuseumSession.PassNumber;
            if (role) role.text = exhibit ? "EXHIBIT" : "VISITOR";
            if (number) number.text = exhibit ? $"EXHIBIT NO. {n}" : $"ID. {n}";
            if (kind) kind.text = exhibit ? "HUMAN REPLICA" : "ACCESS PASS";
            if (footer) footer.text = exhibit ? "REGISTRATION COMPLETE" : "거짓말하는 박물관";
            if (face && visitorFace && exhibitFace) face.sharedMaterial = exhibit ? exhibitFace : visitorFace;
            if (stripe && visitorStripe && exhibitStripe) stripe.sharedMaterial = exhibit ? exhibitStripe : visitorStripe;
            foreach (var t in new[] { role, number, kind, footer }) if (t) t.color = exhibit ? MuseumPalette.Ivory : MuseumPalette.Charcoal;
        }

        void Update()
        {
            if (_shownExhibit != MuseumSession.PassIsExhibit) Apply();
            if (Held || !_home) { _idle = 0f; return; }
            if (transform.parent == _home && !_returning) return;
            if (!_returning)
            {
                _idle += Time.deltaTime;
                if (_idle >= returnDelay || transform.position.y < -1f) _returning = true;
                return;
            }
            // 부드럽게 보관대로 (순간이동 없이)
            transform.position = Vector3.MoveTowards(transform.position, _home.position, 2.5f * Time.deltaTime);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, _home.rotation, 540f * Time.deltaTime);
            if ((transform.position - _home.position).sqrMagnitude < 0.0004f)
            {
                transform.SetParent(_home, false);
                transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
                _returning = false;
            }
        }
    }
}
