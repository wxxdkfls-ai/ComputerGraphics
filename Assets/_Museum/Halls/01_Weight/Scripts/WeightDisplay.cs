using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.Weight
{
    public sealed class WeightDisplay : MonoBehaviour
    {
        public TMP_Text orderNumber, orderTitle, request, goal, status, scale, scaleStatus, packing, delivery, receipt;
        public GameObject emptyGraphic, receiptPanel;
        public TMP_Text[] trayNumbers;
        public MuseumButton start, verifyScale, verifySort, pack, ship, exit;

        internal bool Valid => orderNumber && orderTitle && request && goal && status && scale &&
            scaleStatus && packing && delivery && receipt && emptyGraphic && receiptPanel &&
            start && verifyScale && verifySort && pack && ship && exit &&
            trayNumbers?.Length == 3 && System.Array.TrueForAll(trayNumbers, item => item);

        internal void Bind(WeightGame game)
        {
            start.Button.onClick.AddListener(game.StartShift);
            verifyScale.Button.onClick.AddListener(game.VerifyScale);
            verifySort.Button.onClick.AddListener(game.VerifySort);
            pack.Button.onClick.AddListener(game.Pack);
            ship.Button.onClick.AddListener(game.Ship);
            exit.Button.onClick.AddListener(game.Exit);
        }

        internal static void Button(MuseumButton button, bool visible, bool enabled)
        {
            button.gameObject.SetActive(visible);
            button.Button.interactable = enabled;
        }
    }
}
