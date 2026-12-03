using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.Weight
{
    /// <summary>
    /// WEIGHT 장치 디스플레이 묶음 (기획서 01 §20, 24, 25): 영업 상태(벽) / 주문 단말기(영수증) / 입고·배송 장치 표시 /
    /// 작업대 A·B·C 감별 표시(✓) / 등급 슬롯 라벨. 긴 설명 대신 현재 필요한 행동을 한 문장으로.
    /// </summary>
    public sealed class WeightUI : MonoBehaviour
    {
        [Header("Shift status (wall)")]
        public TMP_Text shiftStatus, currentOrder, processed, task;
        [Header("Order terminal (UNIT 03)")]
        public TMP_Text orderNo, orderTitle, request, quantity, inspection, delivery;
        [Header("Machines")]
        public TMP_Text inboundDisplay, shipDisplay, inspectSlotLabel;
        public Renderer inboundLamp, shipLamp;
        public Material lampOff, lampOn;
        [Header("Workbench")]
        public TMP_Text[] homeLabels = new TMP_Text[3];    // "A", "B", "C" + ✓
        public GameObject[] rankLabels = new GameObject[3]; // LIGHT / MEDIUM / HEAVY
        public GameObject inspectSlotMarker, shipSingleMarker;

        public void Lamp(Renderer r, bool on) { if (r && lampOn && lampOff) r.sharedMaterial = on ? lampOn : lampOff; }
    }
}
