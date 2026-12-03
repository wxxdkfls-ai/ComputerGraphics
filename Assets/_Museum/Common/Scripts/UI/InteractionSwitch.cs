using UnityEngine;
using UnityEngine.Events;

namespace MuseumOfLies.Common
{
    /// <summary>유지형 스위치 (PF_InteractionSwitch): 누를 때마다 ON/OFF가 바뀌고, ON 동안 캡이 눌린 채로 있으며 표시등이 켜진다.</summary>
    [RequireComponent(typeof(PhysicalButton))]
    public class InteractionSwitch : MonoBehaviour
    {
        public bool isOn;
        public Renderer lamp;
        public Material lampOn, lampOff;
        public UnityEvent<bool> onChanged = new UnityEvent<bool>();
        PhysicalButton _button;

        void Awake()
        {
            _button = GetComponent<PhysicalButton>();
            _button.Pressed += Toggle;
            Set(isOn, false);
        }

        public void Toggle() => Set(!isOn, true);

        public void Set(bool on, bool notify)
        {
            isOn = on;
            if (_button) _button.holdDown = on;
            if (lamp && lampOn && lampOff) lamp.sharedMaterial = on ? lampOn : lampOff;
            if (notify) onChanged?.Invoke(on);
        }
    }
}
