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
        [Tooltip("홀더에서 떨어진 곳에 놓았을 때 홀더로 돌아가기까지 기다리는 시간 (s) — 분실 복구")]
        public float returnDelay = 1.5f;
        [Tooltip("홀더에서 이 거리 안에서 손을 놓으면 바로 꽂힌다 (m)")]
        public float seatRadius = 0.14f;
        /// <summary>홀더에 꽂혔을 때 (true = 손으로 꽂음, false = 분실 복구).</summary>
        public event System.Action<bool> Seated;
        bool _locked;
        /// <summary>잡기 잠금 (DO NOTHING — 카드 조작이 측정 규칙과 충돌하지 않게).</summary>
        public bool Locked { get => _locked; set { _locked = value; if (_grab) _grab.enabled = !value; } }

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
                _grab.selectExited.AddListener(_ => { _idle = 0f; TrySeat(); });
            }
            Apply();
        }

        void Start()
        {
            // 패스가 플레이어 이동(CharacterController)을 막지 않게 한다
            var cc = XRRig.Instance && XRRig.Instance.origin ? XRRig.Instance.origin.GetComponentInChildren<CharacterController>() : null;
            if (cc) foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, cc);
        }

        /// <summary>홀더 가까이에서 놓으면 위치·회전을 맞춰 바로 꽂는다 (손에 들고 있는 동안에는 절대 돌아가지 않는다).</summary>
        void TrySeat()
        {
            if (!_home || Held) return;
            if ((transform.position - _home.position).sqrMagnitude > seatRadius * seatRadius) return;
            Seat(true);
        }

        void Seat(bool byHand)
        {
            transform.SetParent(_home, false);
            transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity;
            _returning = false;
            Seated?.Invoke(byHand);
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
            if (number) number.text = exhibit ? $"NO. {n}" : $"ID. {n}";
            if (kind) kind.text = exhibit ? "HUMAN REPLICA" : "ACCESS PASS";
            if (footer) footer.text = exhibit ? "" : "거짓말하는 박물관";
            if (face && visitorFace && exhibitFace) face.sharedMaterial = exhibit ? exhibitFace : visitorFace;
            if (stripe && visitorStripe && exhibitStripe) stripe.sharedMaterial = exhibit ? exhibitStripe : visitorStripe;
            foreach (var t in new[] { role, number, kind, footer }) if (t) t.color = exhibit ? MuseumPalette.Ivory : MuseumPalette.Charcoal;
        }

        // ───────────── VISITOR 강조 (발급) · VISITOR → EXHIBIT 변환 (엔딩) ─────────────
        Coroutine _fx;
        AudioSource _audio;
        AudioSource Audio { get { if (!_audio) { _audio = gameObject.AddComponent<AudioSource>(); _audio.playOnAwake = false; _audio.spatialBlend = 0.6f; _audio.minDistance = 0.3f; } return _audio; } }
        public bool Transforming { get; private set; }

        /// <summary>발급 직후: VISITOR 글자가 천천히 두 번 커졌다 돌아오며 파란색으로 강조된다 (점멸 없음). 처음에 "관람객"이라는 표시를 기억하게.</summary>
        public void HighlightVisitor(float seconds = 3f)
        {
            if (MuseumSession.PassIsExhibit || !role) return;
            if (_fx != null) StopCoroutine(_fx);
            _fx = StartCoroutine(Highlight(seconds));
        }

        System.Collections.IEnumerator Highlight(float seconds)
        {
            var baseScale = role.transform.localScale; var baseColor = role.color;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float u = t / seconds;
                float pulse = Mathf.Sin(Mathf.Repeat(u * 2f, 1f) * Mathf.PI);   // 두 번 부드럽게 (0→1→0)
                role.transform.localScale = baseScale * (1f + 0.14f * pulse);
                role.color = Color.Lerp(baseColor, MuseumPalette.SignalBlue, pulse);
                yield return null;
            }
            role.transform.localScale = baseScale; role.color = baseColor; _fx = null;
        }

        /// <summary>
        /// 엔딩: 같은 카드의 정보가 바뀌는 순간을 눈앞에서 보여 준다.
        /// 손에 없으면 카드가 눈앞(0.42 m 앞, 약간 아래)으로 천천히 떠오른다 → VISITOR에 취소선 · 붉은색 → 한 글자씩 EXHIBIT로 다시 찍힘 →
        /// ID. → NO., ACCESS PASS → HUMAN REPLICA, 카드 바탕이 검게 → 짧은 확인음 · 햅틱 → 잠시 뒤 홀더로. 화면 섬광 · 카메라 이동 없음.
        /// </summary>
        System.Collections.IEnumerator ExhibitTransition()
        {
            Transforming = true;
            var rig = XRRig.Instance;
            bool present = !Held && rig && rig.head;
            if (present)
            {
                if (_grab) _grab.enabled = false;
                transform.SetParent(null, true); _returning = false;
                var head = rig.head;
                var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                var goal = head.position + fwd * 0.42f + Vector3.down * 0.12f;
                var goalRot = Quaternion.LookRotation(fwd, Vector3.up);   // 앞면(-Z)이 플레이어를 본다
                var p0 = transform.position; var r0 = transform.rotation;
                for (float t = 0; t < 1.2f; t += Time.deltaTime) { float k = Mathf.SmoothStep(0, 1, t / 1.2f); transform.SetPositionAndRotation(Vector3.Lerp(p0, goal, k), Quaternion.Slerp(r0, goalRot, k)); yield return null; }
            }
            yield return new WaitForSeconds(0.4f);
            string n = MuseumSession.PassNumber;
            // 1) VISITOR에 취소선
            if (role) { role.text = "<s>VISITOR</s>"; role.color = MuseumPalette.Error; }
            Audio.PlayOneShot(ProceduralSfx.Knock(), 0.35f);
            yield return new WaitForSeconds(0.9f);
            // 2) 한 글자씩 다시 찍힘
            yield return Retype(role, "EXHIBIT", MuseumPalette.Error);
            if (number) number.text = $"NO. {n}";
            Audio.PlayOneShot(ProceduralSfx.Clink(), 0.3f);
            yield return Retype(kind, "HUMAN REPLICA", MuseumPalette.Error);
            if (footer) footer.text = "";
            yield return new WaitForSeconds(0.3f);
            // 3) 바탕이 바뀐다 (EXHIBIT 카드)
            _shownExhibit = true;
            Apply();
            Audio.PlayOneShot(ProceduralSfx.Ding(), 0.5f);
            var hand = HoldingHand; if (hand && rig) rig.Haptic(hand, 0.45f, 0.12f); else if (rig) rig.HapticBoth(0.3f, 0.08f);
            yield return new WaitForSeconds(3.2f);
            if (present) { if (_grab) _grab.enabled = !_locked; if (_home) { _returning = true; _idle = 0f; } }
            Transforming = false; _fx = null;
        }

        System.Collections.IEnumerator Retype(TMP_Text t, string target, Color color)
        {
            if (!t) yield break;
            const string glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            t.color = color;
            for (int i = 1; i <= target.Length; i++)
            {
                for (int k = 0; k < 2; k++)
                {
                    string scramble = target.Substring(0, i - 1) + (target[i - 1] == ' ' ? ' ' : glyphs[Random.Range(0, glyphs.Length)]);
                    t.text = scramble; yield return new WaitForSeconds(0.035f);
                }
                t.text = target.Substring(0, i);
                Audio.PlayOneShot(ProceduralSfx.Clink(), 0.12f);
                yield return new WaitForSeconds(0.05f);
            }
        }

        void Update()
        {
            if (_shownExhibit != MuseumSession.PassIsExhibit && !Transforming)
            {
                // 엔딩 중 처음 바뀌는 순간에는 눈앞에서 변환 연출, 이미 바뀐 상태로 시작하면 즉시 적용
                if (MuseumSession.PassIsExhibit && Time.timeSinceLevelLoad > 1f) { if (_fx != null) StopCoroutine(_fx); _fx = StartCoroutine(ExhibitTransition()); }
                else Apply();
            }
            if (Transforming) return;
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
            if ((transform.position - _home.position).sqrMagnitude < 0.0004f) Seat(false);
        }
    }
}
