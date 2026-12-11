using System.Collections;
using System.Collections.Generic;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// 엔딩 — 전시 등록. 마지막 응답 뒤 M.O.L.이 이전 개체들의 기록을 말하고, 보관소의 빈 유리관(A-0123)에 조명이 켜진다.
    /// 암전 동안 플레이어를 그 유리관 안으로 옮긴다(완전히 검은 화면에서만, 순간이동과 같음 — 카메라 이동 연출 없음).
    /// 이름표 → 화면이 밝아지면 플레이어는 유리관 안 → 이전 여섯 개체의 유리관이 하나씩 켜짐 → "전시되어 주셔서 감사합니다." → 타이틀·크레딧 → 쿠키.
    /// </summary>
    public partial class TruthRoomController
    {
        [Header("Ending — A-0123")]
        public Transform pendingCase;            // 보관소 중앙의 빈 유리관 (앞면 -Z)
        public Collider pendingBlock;            // 유리관 차단 콜라이더 (플레이어를 넣을 때 끔)
        public Light[] pendingLights;            // 실제 + 거울상 공간 조명
        public Renderer[] pendingLamps;          // 실제 + 거울상 천장 램프
        public Renderer[] archiveLamps;          // 이전 개체 여섯 유리관의 램프
        public Material lampOn, lampOff;
        public TMP_Text pendingId, pendingStatus, pendingRecords;
        public float pendingLightIntensity = 1.5f;

        AudioSource _sfx;
        readonly List<Light> _archiveSpots = new List<Light>();

        IEnumerator EndFlow(bool yes)
        {
            var es = endingSequence;
            yield return Speak("truth_answered");
            yield return new WaitForSeconds(1.2f);
            yield return Speak("truth_end_prior");
            // (3초간 정적. 비어 있는 유리관의 조명이 켜진다.)
            yield return new WaitForSeconds(0.6f);
            SetLamps(pendingLamps, true);
            yield return FadeLights(pendingLights, 0f, pendingLightIntensity, 2.4f);
            yield return new WaitForSeconds(1.2f);
            yield return Speak("truth_end_preserve");
            yield return new WaitForSeconds(0.8f);

            // (암전)
            if (es) yield return es.ToBlack(2.5f);
            yield return new WaitForSeconds(0.8f);
            // (작은 기계 작동음)
            PlaySfx(ProceduralSfx.Rumble(1.6f), 0.22f);
            yield return new WaitForSeconds(1.1f);
            PlaySfx(ProceduralSfx.Knock(), 0.45f);
            RegisterPlayerCase(yes);
            PlacePlayerInCase();
            SetLamps(archiveLamps, false);
            if (finalLights != null) foreach (var l in finalLights) if (l) l.enabled = false;
            yield return new WaitForSeconds(1.2f);

            // (유리관의 이름표)
            if (es) yield return es.Card("<b>A-0123</b>\n<size=55%>HUMAN REPLICA</size>\n<size=45%>REGISTRATION COMPLETE</size>", 0.75f, 3.2f, true);
            yield return new WaitForSeconds(1f);

            // (유리관 안 — 이전 여섯 개체가 하나씩 드러난다. 카메라는 움직이지 않는다.)
            if (es) yield return es.FromBlack(3f);
            yield return new WaitForSeconds(2f);
            BuildArchiveSpots();
            for (int i = 0; i < _archiveSpots.Count; i++)
            {
                if (archiveLamps != null && i < archiveLamps.Length && archiveLamps[i]) archiveLamps[i].sharedMaterial = lampOn;
                StartCoroutine(FadeLights(new[] { _archiveSpots[i] }, 0f, 1.5f, 1.6f));
                yield return new WaitForSeconds(1.3f);
            }
            yield return new WaitForSeconds(3f);

            yield return Speak("truth_end_thanks");
            yield return new WaitForSeconds(1.5f);

            // (암전) → 타이틀 → 엔딩 크레딧 → (쿠키) 처음과 같은 목소리
            if (es)
            {
                yield return es.ToBlack(3f);
                yield return new WaitForSeconds(1.2f);
                yield return es.TitleAndCredits();
                yield return new WaitForSeconds(1.2f);
                bool done = false;
                if (!DialogueManager.Play("cookie_awake", () => done = true)) done = true;
                float t = 0; while (!done && t < 20f) { t += Time.deltaTime; yield return null; }
                yield return new WaitForSeconds(1.5f);
            }
            PlaceEndingPanel();
            ending.SetActive(true);
            if (es) { yield return es.FromBlack(2.5f); es.Cleanup(); }
        }

        void RegisterPlayerCase(bool yes)
        {
            if (pendingId) pendingId.text = "A-0123  ·  HUMAN REPLICA";
            if (pendingStatus) pendingStatus.text = "REGISTRATION COMPLETE  ·  등록 완료";
            if (pendingRecords) pendingRecords.text = "OBJECT 003\n최종 자기인식 응답\n" + (yes ? "“나는 인간이다.”" : "“나는 인간이 아니다.”") + "\n전시 등록 — 완료";
            MuseumSession.SetRecord("Epilogue.exhibit", "A-0123");
        }

        /// <summary>Full-black cut only: head lands at the case centre facing the case front (−Z).</summary>
        void PlacePlayerInCase()
        {
            var rig = XRRig.Instance;
            if (!rig || !rig.origin || !rig.head || !pendingCase) return;
            if (pendingBlock) pendingBlock.enabled = false;
            var cc = rig.origin.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            float targetYaw = pendingCase.eulerAngles.y + 180f;
            rig.origin.RotateAround(rig.head.position, Vector3.up, Mathf.DeltaAngle(rig.head.eulerAngles.y, targetYaw));
            var off = pendingCase.position - rig.head.position; off.y = 0f;
            rig.origin.position += off;
            if (cc) cc.enabled = true;
        }

        void PlaceEndingPanel()
        {
            var rig = XRRig.Instance;
            if (!ending || !rig || !rig.head) return;
            var f = rig.head.forward; f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = Vector3.back; f.Normalize();
            var p = rig.head.position + f * 1.5f; p.y = 1.45f;
            ending.transform.SetPositionAndRotation(p, Quaternion.LookRotation(f));
        }

        void BuildArchiveSpots()
        {
            if (_archiveSpots.Count > 0 || archiveLamps == null) return;
            foreach (var lamp in archiveLamps)
            {
                if (!lamp) continue;
                var l = new GameObject("EndingSpot").AddComponent<Light>();
                l.transform.SetParent(lamp.transform.parent, false);
                l.transform.localPosition = new Vector3(0, 2.3f, 0);
                l.transform.localRotation = Quaternion.Euler(90, 0, 0);
                l.type = LightType.Spot; l.spotAngle = 70; l.range = 3.2f; l.intensity = 0f;
                l.color = MuseumPalette.LightCoolWhite; l.shadows = LightShadows.None;
                _archiveSpots.Add(l);
            }
        }

        void SetLamps(Renderer[] lamps, bool on)
        {
            if (lamps == null) return;
            foreach (var r in lamps) if (r) r.sharedMaterial = on ? lampOn : lampOff;
        }

        static IEnumerator FadeLights(Light[] lights, float from, float to, float seconds)
        {
            if (lights == null) yield break;
            foreach (var l in lights) if (l) { l.enabled = true; l.intensity = from; }
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(from, to, t / seconds);
                foreach (var l in lights) if (l) l.intensity = k;
                yield return null;
            }
            foreach (var l in lights) if (l) l.intensity = to;
        }

        void PlaySfx(AudioClip clip, float volume)
        {
            if (!clip) return;
            if (!_sfx) { _sfx = gameObject.AddComponent<AudioSource>(); _sfx.playOnAwake = false; _sfx.spatialBlend = 0f; }
            _sfx.PlayOneShot(clip, volume);
        }
    }
}
