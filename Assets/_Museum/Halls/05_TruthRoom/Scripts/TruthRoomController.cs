using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    public partial class TruthRoomController : MonoBehaviour
    {
        public XRRig rig;
        public Transform marker, left, right;
        public Light spotlight, ambient;
        public GameObject room, exterior, screen, title, mannequin;
        public TMP_Text monitor;
        public AudioSource sound;

        public static string Value(string key)
        {
            if (!MuseumSession.Records.TryGetValue(key, out var v)) return "측정되지 않음 / 응답 없음";
            if (key.EndsWith("events_reacted") && string.IsNullOrEmpty(v)) return "반응 없음";
            if (key.EndsWith("first_reset") && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float seconds) && seconds < 0) return "초기화 발생 없음";
            return (string.IsNullOrWhiteSpace(v) || v=="—" || v=="미응답") ? "측정되지 않음 / 응답 없음" : v;
        }
    }
}
