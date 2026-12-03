using TMPro;
using UnityEngine;

namespace MuseumOfLies.CentralHall
{
    /// <summary>
    /// One of the four exhibition gates (마스터 §16): number + name + exhibition color + state
    /// (AVAILABLE / COMPLETED ✓ / REVISIT / 준비 중). Same structure for every door — no door is bigger or brighter.
    /// The player "enters" when the head passes `enterDepth` metres into the vestibule behind the door.
    /// </summary>
    public class Gate : MonoBehaviour
    {
        [Tooltip("0..3 — stable id of this physical door position")]
        public int index;
        public string positionLabel = "L1";        // for logs: L1 L2 R1 R2 (left/right side, near/far)
        public AutoDoor door;
        public TMP_Text placardStatus;             // "관람 가능" / "✓ 관람 완료"
        public TMP_Text comingSoon;                // shown at the vestibule end if the hall isn't built yet
        public GameObject comingSoonRoot;          // canvas + board together (hidden by default so the vestibule reveals nothing)
        public Transform returnSpawn;              // where the player stands when coming back out of this gate
        public float enterDepth = 1.6f;

        [Header("Gate sign (colour + number follow the hall assigned at runtime)")]
        public Renderer band;                      // big colour band with "GATE 0N"
        public Renderer accentStrip;               // thin colour strip under the white line
        public TMP_Text gateLabel;
        public TMP_Text placardTitle;              // "01  WEIGHT" + Korean title
        [Tooltip("Accent materials in MuseumSession.HallIds order: Weight, Body, Ability, DoNothing")]
        public Material[] hallMaterials = new Material[4];
        [Tooltip("Lighter inset-line materials, same order as hallMaterials")]
        public Material[] lineMaterials = new Material[4];
        public Renderer[] leaves;                  // door leaves painted in the hall colour (공통 기획 A-03)
        public Renderer[] leafLines;               // inset line on the leaves
        public TMP_Text[] doorDigits;              // big number split across the two leaves ("0" | "1")

        public int GateNumber { get; private set; }

        /// <summary>Paint the gate for the hall behind it: GATE 01 Weight (orange) … GATE 04 DoNothing (red).</summary>
        public void ApplyHall(string hallId)
        {
            int i = System.Array.IndexOf(Common.MuseumSession.HallIds, hallId);
            if (i < 0) return;
            GateNumber = i + 1;
            if (band && hallMaterials[i]) band.sharedMaterial = hallMaterials[i];
            if (accentStrip && hallMaterials[i]) accentStrip.sharedMaterial = hallMaterials[i];
            if (leaves != null && hallMaterials[i]) foreach (var r in leaves) if (r) r.sharedMaterial = hallMaterials[i];
            if (leafLines != null && lineMaterials != null && i < lineMaterials.Length && lineMaterials[i]) foreach (var r in leafLines) if (r) r.sharedMaterial = lineMaterials[i];
            var info = Common.MuseumExhibitions.Get(hallId);
            string n = GateNumber.ToString("00");
            if (doorDigits != null)
                for (int d = 0; d < doorDigits.Length && d < n.Length; d++)
                    if (doorDigits[d])
                    {
                        doorDigits[d].text = n[d].ToString();
                        if (info != null) doorDigits[d].color = Color.Lerp(info.Color, Common.MuseumPalette.Ivory, 0.85f);
                    }
            if (gateLabel) gateLabel.text = info != null ? $"DEPT. {n}\n{info.titleEn}" : $"DEPT. {n}";
            if (placardTitle && info != null) placardTitle.text = $"<size=50><b>{info.titleKr}</b></size>\n<size=26>{info.tagline}</size>";
        }

        public bool Completed { get; private set; }

        public void SetCompleted(bool done) => SetState(done, true);

        /// <summary>COMPLETED ✓ · REVISIT / AVAILABLE / 준비 중 — always text + icon, never color alone.</summary>
        public void SetState(bool done, bool available)
        {
            Completed = done;
            if (!placardStatus) return;
            placardStatus.text = !available ? "■  준비 중  ·  COMING SOON" : done ? "✓  COMPLETED  ·  재입장 가능 REVISIT" : "●  AVAILABLE  ·  입장 가능";
            placardStatus.color = !available ? Common.MuseumPalette.Charcoal : done ? Common.MuseumPalette.Success : Common.MuseumPalette.Charcoal;
        }

        /// <summary>How far the head is past the door plane into the vestibule (m). Gate forward points INTO the hall.</summary>
        public float DepthInside(Vector3 headPos)
        {
            Vector3 local = transform.InverseTransformPoint(headPos);
            return Mathf.Abs(local.x) < 1.3f ? local.z : -99f;
        }

        public void ShowComingSoon(bool on)
        {
            if (comingSoonRoot) comingSoonRoot.SetActive(on);
            else if (comingSoon) comingSoon.gameObject.SetActive(on);
        }
    }
}
