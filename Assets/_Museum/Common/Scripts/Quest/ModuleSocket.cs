using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 중앙 전시 조립 장치의 모듈 슬롯 하나. 맞는 모듈을 가까이 가져가면 테두리가 밝아지고, 놓으면 정렬·결합된다.
    /// 다른 슬롯의 모듈을 넣으면 등록하지 않고 오류 표시 후 모듈은 보관대로 돌아간다. 등록된 모듈은 일반 플레이 중 빠지지 않는다.
    /// </summary>
    public class ModuleSocket : MonoBehaviour
    {
        public string exhibitionId;
        public Transform snapPoint;
        public Renderer lamp, rim;
        public Material lampOff, lampOn, rimNormal, rimHover, rimError;
        public TMP_Text state;
        [Tooltip("하이라이트 반경 (m)")] public float hoverRadius = 0.22f;
        [Tooltip("놓았을 때 결합 반경 (m)")] public float snapRadius = 0.12f;
        public AudioSource source;
        public bool accepting = true;
        public RecordModule Inserted { get; private set; }
        public event Action<string> Registered;
        public event Action<string, string> Rejected;   // (socket id, module id)

        AudioClip _lock, _deny;
        float _error;
        bool _hover;

        void Awake() { _lock = ProceduralSfx.Knock(); _deny = ProceduralSfx.ResetTone(); }

        public void ShowState()
        {
            bool done = MuseumSession.RegisteredModules.Contains(exhibitionId);
            if (lamp && lampOn && lampOff) lamp.sharedMaterial = done ? lampOn : lampOff;
            if (state) { state.text = done ? "✓ 등록 완료" : MuseumSession.HasUnregisteredModule(exhibitionId) ? "● 모듈 삽입 대기" : "○ 비어 있음"; state.color = done ? MuseumPalette.Success : MuseumPalette.Charcoal; }
        }

        /// <summary>이미 등록된 모듈은 씬을 불러올 때 슬롯에 꽂힌 채로 보여 준다.</summary>
        public void ShowInserted(RecordModule prefab)
        {
            if (Inserted || !prefab || !MuseumSession.RegisteredModules.Contains(exhibitionId)) return;
            var info = MuseumExhibitions.Get(exhibitionId);
            var m = Instantiate(prefab, snapPoint.position, snapPoint.rotation, snapPoint);
            m.Setup(info, $"{info.code.Replace(" ", "")}-{MuseumSession.PassNumber}", true);
            Seat(m);
        }

        void Seat(RecordModule m)
        {
            Inserted = m;
            var g = m.GetComponent<XRGrabInteractable>(); if (g) g.enabled = false;
            foreach (var c in m.GetComponentsInChildren<Collider>()) c.enabled = false;
            m.transform.SetParent(snapPoint, true);
            m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
            if (m.lamp && m.lampOn) m.lamp.sharedMaterial = m.lampOn;
            ShowState();
        }

        /// <summary>ModuleTray가 놓인 모듈마다 호출. true = 이 슬롯이 처리함(결합 또는 거부).</summary>
        public bool TryInsert(RecordModule m)
        {
            if (!accepting || Inserted || !m || (m.transform.position - snapPoint.position).sqrMagnitude > snapRadius * snapRadius) return false;
            if (m.exhibitionId != exhibitionId)
            {
                _error = 1.2f;
                if (source && _deny) source.PlayOneShot(_deny, 0.7f);
                MuseumHaptics.Fail();
                Rejected?.Invoke(exhibitionId, m.exhibitionId);
                return true;
            }
            if (!MuseumSession.RegisterModule(exhibitionId)) return false;
            Seat(m);
            if (source && _lock) source.PlayOneShot(_lock, 0.9f);
            MuseumHaptics.Success();
            Registered?.Invoke(exhibitionId);
            return true;
        }

        public void Hover(RecordModule held)
        {
            bool on = held && !Inserted && (held.transform.position - snapPoint.position).sqrMagnitude < hoverRadius * hoverRadius;
            _hover = on;
        }

        void Update()
        {
            if (_error > 0f) _error -= Time.deltaTime;
            if (!rim) return;
            var m = _error > 0f ? rimError : _hover ? rimHover : rimNormal;
            if (m && rim.sharedMaterial != m) rim.sharedMaterial = m;
        }
    }
}
