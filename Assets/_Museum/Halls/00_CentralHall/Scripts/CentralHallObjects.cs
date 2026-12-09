using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.CentralHall
{
    /// <summary>
    /// ACT 1 · ACT 3 — 중앙 홀의 인간 형태 조형물 (서사 기획 06).
    /// OBJECT 001 전시 중 / OBJECT 002 전시 중 / OBJECT 003 등록 대기(빈 받침대 — 플레이어의 자리. 대사로 설명하지 않는다).
    /// 완료한 체험 수에 따라 복선이 조금씩 드러난다 [새 제안]:
    ///   1+ 조형물의 머리가 보지 않을 때 아주 천천히 플레이어 쪽으로 돌아간다 (보고 있을 때는 움직이지 않음, 점프 스케어 없음)
    ///   2+ OBJECT 003 받침대 조명이 켜진다
    ///   3+ OBJECT 003 표지에 관람객 번호가 등록 예정으로 표시된다
    ///   4  등록 준비 완료
    /// </summary>
    public class CentralHallObjects : MonoBehaviour
    {
        public Transform[] heads;
        public TMP_Text label003;
        public Renderer lamp003;
        public Material lampOff, lampOn;
        [Tooltip("Max head yaw away from the resting direction (deg)")]
        public float maxYaw = 55f;
        [Tooltip("Head turns only when the player's view is at least this far away from it (deg)")]
        public float unseenAngle = 60f;

        int _stage;
        Quaternion[] _rest;
        XRRig _rig;

        void Start()
        {
            MuseumSession.EnsureStarted();
            _rig = FindFirstObjectByType<XRRig>();
            _stage = MuseumSession.FinalUnlocked ? 4 : Mathf.Min(MuseumSession.CompletedCount, 3);
            _rest = new Quaternion[heads?.Length ?? 0];
            for (int i = 0; i < _rest.Length; i++) if (heads[i]) _rest[i] = heads[i].localRotation;
            if (lamp003 && lampOn && lampOff) lamp003.sharedMaterial = _stage >= 2 ? lampOn : lampOff;
            if (label003) label003.text = "<b>OBJECT 003</b>\n<size=80%>" + Status(_stage) + "</size>";
            MuseumSession.SetRecord("CentralHall.object003_stage", _stage);
        }

        static string Status(int stage)
        {
            switch (stage)
            {
                case 0: return "등록 대기";
                case 1: return "등록 대기  ·  기록 1 / 4";
                case 2: return "등록 진행 중  ·  기록 2 / 4";
                case 3: return $"등록 예정  ·  {MuseumSession.VisitorId}";
                default: return $"등록 준비 완료  ·  {MuseumSession.VisitorId}";
            }
        }

        void Update()
        {
            if (_stage < 1 || _rig == null || _rig.head == null || heads == null) return;
            float speed = _stage >= 3 ? 14f : 7f;   // deg/s — slow enough to notice only on a second look
            for (int i = 0; i < heads.Length; i++)
            {
                var h = heads[i]; if (!h) continue;
                Vector3 toHead = h.position - _rig.head.position;
                bool watched = Vector3.Angle(_rig.head.forward, toHead) < unseenAngle;
                if (watched) continue;
                Vector3 toPlayer = _rig.head.position - h.position; toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude < 0.01f) continue;
                var parentRot = h.parent ? h.parent.rotation : Quaternion.identity;
                var target = Quaternion.Inverse(parentRot) * Quaternion.LookRotation(-toPlayer.normalized, Vector3.up);   // figures face -Z
                float yaw = Mathf.Clamp(Mathf.DeltaAngle(_rest[i].eulerAngles.y, target.eulerAngles.y), -maxYaw, maxYaw);
                var goal = Quaternion.Euler(_rest[i].eulerAngles.x, _rest[i].eulerAngles.y + yaw, _rest[i].eulerAngles.z);
                h.localRotation = Quaternion.RotateTowards(h.localRotation, goal, speed * Time.deltaTime);
            }
        }
    }
}
