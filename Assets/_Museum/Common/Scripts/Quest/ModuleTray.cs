using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 획득한 모듈 보관대 (중앙 홀). 실제 3D 모듈과 논리 상태를 분리한다 —
    /// 체험을 마쳤지만 아직 등록하지 않은 모듈은 씬을 불러올 때 여기에 다시 놓인다.
    /// 슬롯 밖에 놓거나 떨어뜨린 모듈은 잠시 뒤 자기 자리로 돌아온다 (분실·진행 불가 방지). 같은 모듈은 하나만 존재한다.
    /// </summary>
    public class ModuleTray : MonoBehaviour
    {
        public RecordModule prefab;
        public Transform[] cradles = new Transform[3];   // Weight, Ability, DoNothing (MuseumSession.HallIds 순서)
        public Renderer[] cradleLamps = new Renderer[3];
        public Material lampOff, lampOn;
        public ModuleSocket[] sockets = new ModuleSocket[3];
        public float returnDelay = 1.2f;

        class Live { public RecordModule m; public XRGrabInteractable g; public Transform home; public float idle; public bool held, returning; }
        readonly Dictionary<string, Live> _live = new Dictionary<string, Live>();

        void Start() { Refresh(); }

        /// <summary>논리 상태에 맞춰 모듈을 만든다/치운다 (중복 생성 없음).</summary>
        public void Refresh()
        {
            for (int i = 0; i < MuseumSession.HallIds.Length && i < cradles.Length; i++)
            {
                string id = MuseumSession.HallIds[i];
                bool want = MuseumSession.HasUnregisteredModule(id);
                if (cradleLamps.Length > i && cradleLamps[i] && lampOn && lampOff) cradleLamps[i].sharedMaterial = want ? lampOn : lampOff;
                if (want && !_live.ContainsKey(id) && prefab && cradles[i])
                {
                    var info = MuseumExhibitions.Get(id);
                    var m = Instantiate(prefab, cradles[i].position, cradles[i].rotation, cradles[i]);
                    m.Setup(info, $"{info.code.Replace(" ", "")}-{MuseumSession.PassNumber}", false);
                    var g = m.GetComponent<XRGrabInteractable>();
                    var live = new Live { m = m, g = g, home = cradles[i] };
                    if (g)
                    {
                        g.retainTransformParent = false;
                        g.selectEntered.AddListener(_ => { live.held = true; live.returning = false; m.transform.SetParent(null, true); });
                        g.selectExited.AddListener(_ => { live.held = false; live.idle = 0f; OnReleased(id); });
                    }
                    var cc = XRRig.Instance && XRRig.Instance.origin ? XRRig.Instance.origin.GetComponentInChildren<CharacterController>() : null;
                    if (cc) foreach (var c in m.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, cc);
                    _live[id] = live;
                }
                else if (!want && _live.TryGetValue(id, out var gone) && gone.m && gone.m.transform.parent != null && gone.m.transform.parent == gone.home)
                {
                    Destroy(gone.m.gameObject); _live.Remove(id);
                }
            }
        }

        public bool AnyWaiting => _live.Count > 0;
        public RecordModule Waiting(string id) => _live.TryGetValue(id, out var l) ? l.m : null;

        void OnReleased(string id)
        {
            if (!_live.TryGetValue(id, out var l) || !l.m) return;
            foreach (var s in sockets)
                if (s && s.TryInsert(l.m))
                {
                    if (s.Inserted == l.m) { _live.Remove(id); Refresh(); }
                    else l.returning = true;   // 잘못된 슬롯 → 바로 보관대로
                    return;
                }
        }

        /// <summary>"모듈 다시 꺼내기" — 모든 대기 모듈을 보관대로 즉시 돌려보낸다.</summary>
        public void RecallAll() { foreach (var l in _live.Values) if (l.m && !l.held) l.returning = true; }

        void Update()
        {
            RecordModule held = null;
            foreach (var l in _live.Values)
            {
                if (!l.m) continue;
                if (l.held) { held = l.m; continue; }
                if (l.m.transform.parent == l.home && !l.returning) continue;
                if (!l.returning)
                {
                    l.idle += Time.deltaTime;
                    if (l.idle >= returnDelay || l.m.transform.position.y < -1f) l.returning = true;
                    continue;
                }
                var t = l.m.transform;
                t.position = Vector3.MoveTowards(t.position, l.home.position, 2.5f * Time.deltaTime);
                t.rotation = Quaternion.RotateTowards(t.rotation, l.home.rotation, 540f * Time.deltaTime);
                if ((t.position - l.home.position).sqrMagnitude < 0.0004f)
                {
                    t.SetParent(l.home, false); t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; l.returning = false;
                }
            }
            foreach (var s in sockets) if (s) s.Hover(held);
        }
    }
}
