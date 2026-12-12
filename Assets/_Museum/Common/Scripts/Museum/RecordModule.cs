using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 전시 기록 모듈 (마스터 §18). 모든 전시실이 같은 프리팹을 쓰고 색·번호·이름만 바뀐다.
    /// 잡으면 "획득" — 다만 완료 데이터는 MuseumSession에 따로 저장되므로 모듈을 떨어뜨리거나 두고 가도 진행은 막히지 않는다.
    /// </summary>
    public class RecordModule : MonoBehaviour
    {
        public string exhibitionId;
        public Renderer band, lamp;
        public Material[] exhibitionMats = new Material[3];   // Weight, Ability, DoNothing
        public Material lampOn;
        public TMP_Text number, moduleName, recordId;
        public bool displayOnly;
        public System.Action<RecordModule> Collected;

        XRGrabInteractable _grab;

        public void Setup(ExhibitionInfo info, string id, bool display)
        {
            exhibitionId = info.id;
            displayOnly = display;
            // Older serialized modules still have the four original palette slots.
            int i = exhibitionMats?.Length == 4 ? (int)info.exhibition : info.number - 1;
            if (band && exhibitionMats != null && exhibitionMats.Length > i && exhibitionMats[i]) band.sharedMaterial = exhibitionMats[i];
            if (lamp && lampOn) lamp.sharedMaterial = lampOn;
            if (number) number.text = info.Number;
            if (moduleName) moduleName.text = info.module;
            if (recordId) recordId.text = id;
            _grab = GetComponent<XRGrabInteractable>();
            var rb = GetComponent<Rigidbody>();
            if (_grab) _grab.enabled = !display;
            if (rb) { rb.isKinematic = true; rb.useGravity = false; }
        }

        void OnEnable()
        {
            _grab = GetComponent<XRGrabInteractable>();
            if (_grab) _grab.selectEntered.AddListener(OnGrab);
        }
        void OnDisable() { if (_grab) _grab.selectEntered.RemoveListener(OnGrab); }

        void OnGrab(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs _)
        {
            if (displayOnly || string.IsNullOrEmpty(exhibitionId)) return;
            MuseumSession.CollectModule(exhibitionId);
            Collected?.Invoke(this);
        }
    }
}
