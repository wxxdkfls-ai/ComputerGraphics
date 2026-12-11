using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// ACT 04 FINAL REGISTRATION · ACT 05 THE FINAL EXHIBIT (통합 기획 19–22).
    /// 네 기록 확인 → READY FOR REGISTRATION → "귀하에게 적합한 자리가 마련되었습니다" → 보관소 공간 활성화 → 이전 등록자 소개(유리관이 하나씩 켜짐) →
    /// "이전 개체들도…" → 3초 정적 · 빈 유리관 조명 → "이제 귀하의 기록을 보존할 차례입니다." → 암전 · 기계음 →
    /// 시네마틱 화면: 명판 A-0123 → 마네킹 → 일곱 개의 유리관 → 3초 정적 → "전시되어 주셔서 감사합니다." → 암전 → 타이틀 · 크레딧.
    /// VR 안전: 플레이어의 카메라는 움직이지 않는다. 별도 시네마틱 카메라가 고정된 가상 스크린에 영상을 보낸다.
    /// </summary>
    public partial class TruthRoomController
    {
        [Header("Archive (A-0117 … A-0122)")]
        public Transform archiveRoot;
        public Renderer[] archiveLamps;
        public Light[] archiveLights;
        public TMP_Text[] archiveIds, archiveStatus, archiveRecords;
        public Light archiveAmbient;

        [Header("Final exhibit (A-0123)")]
        public Transform pendingCase;
        public Collider pendingBlock;
        public Light[] pendingLights;
        public Renderer[] pendingLamps;
        public Material lampOn, lampOff;
        public TMP_Text pendingId, pendingStatus, pendingRecords;
        public GameObject mannequinPrefab;
        public Material mannequinMaterial;
        public float caseLightIntensity = 1.6f;

        [Header("Cinematic")]
        public GameObject[] cinemaHide;      // 뒷벽·입구 문 — 시네마틱 카메라에서만 숨긴다
        public GameObject cinemaFloor;
        public float archiveApproachZ = -0.6f;

        const int CinemaLayer = 4;           // 내장 레이어 (시네마틱 카메라 culling 제외용)
        AudioSource _sfx;
        static string F1(float v) => v.ToString("F1", CultureInfo.InvariantCulture);

        /// <summary>개발자 이동 메뉴 "엔딩부터" — 네 기록 확인을 건너뛰고 최종 등록부터 (개발 빌드 전용).</summary>
        IEnumerator DevSkipToFinal()
        {
            if (!Debug.isDebugBuild) yield break;
            yield return new WaitForSeconds(1f);
            DialogueManager.StopAll();
            for (int i = 0; i < 4; i++) MarkChecked(i);
        }

        void InitArchive()
        {
            SetLamps(archiveLamps, false); SetLamps(pendingLamps, false);
            if (archiveLights != null) foreach (var l in archiveLights) if (l) { l.intensity = 0f; l.enabled = false; }
            if (pendingLights != null) foreach (var l in pendingLights) if (l) { l.intensity = 0f; l.enabled = false; }
            if (archiveAmbient) { archiveAmbient.intensity = 0f; archiveAmbient.enabled = false; }
            if (cinemaFloor) cinemaFloor.SetActive(false);
        }

        // ───────────── 19 · 20 — 최종 등록과 이전 등록자 ─────────────
        IEnumerator FinalRegistration()
        {
            MuseumSession.SetRecord("Truth.final_registration_started", F1(Time.timeSinceLevelLoad));
            yield return new WaitForSeconds(1.5f);
            foreach (var e in exhibits) if (e) StartCoroutine(e.ShowClassification(2.5f));   // PERCEPTION … RECORDED · READY FOR REGISTRATION
            yield return new WaitForSeconds(2.8f);
            yield return Speak("truth_all_recorded");
            // 보관소 공간 활성화 — 낮은 조명만. 플레이어가 직접 걸어간다 (최대 25초 기다림, 강제 이동 없음)
            StartCoroutine(FadeLights(new[] { archiveAmbient }, 0f, 0.8f, 3f));
            var rig = XRRig.Instance; float wait = 0f;
            while (rig && rig.head && wait < 25f && rig.head.position.z > archiveApproachZ) { wait += Time.deltaTime; yield return null; }
            yield return Speak("truth_archive_intro");
            // 마네킹 전시 공간 조명 활성화 — 천천히, 하나씩
            for (int i = 0; archiveLights != null && i < archiveLights.Length; i++)
            {
                if (archiveLamps != null && i < archiveLamps.Length && archiveLamps[i]) archiveLamps[i].sharedMaterial = lampOn;
                if (archiveIds != null && i < archiveIds.Length && archiveIds[i]) archiveIds[i].text += "  ·  HUMAN REPLICA";
                StartCoroutine(FadeLights(new[] { archiveLights[i] }, 0f, caseLightIntensity, 2f));
                yield return new WaitForSeconds(1.1f);
            }
            yield return new WaitForSeconds(1.5f);
            yield return Speak("truth_archive_collect");
            yield return new WaitForSeconds(1.2f);
            // 21 — 확정 엔딩 시퀀스
            yield return Speak("truth_end_prior");
            yield return new WaitForSeconds(0.6f);
            SetLamps(pendingLamps, true);                                         // 3초 정적 · 비어 있는 유리관의 조명
            yield return FadeLights(pendingLights, 0f, caseLightIntensity, 2.4f);
            yield return new WaitForSeconds(0.6f);
            yield return Speak("truth_end_preserve");
            yield return new WaitForSeconds(0.8f);
            yield return EndingCinematic();
        }

        // ───────────── 21 · 22 — THE FINAL EXHIBIT ─────────────
        IEnumerator EndingCinematic()
        {
            var es = endingSequence;
            MuseumSession.SetRecord("Truth.ending_started", F1(Time.timeSinceLevelLoad));
            if (es) yield return es.ToBlack(2.5f);                                // 암전
            yield return new WaitForSeconds(0.6f);
            PlaySfx(ProceduralSfx.Rumble(1.6f), 0.22f);                           // 작은 기계 작동음
            yield return new WaitForSeconds(1.0f);
            PlaySfx(ProceduralSfx.Knock(), 0.4f);
            // 암전 동안: 플레이어의 마지막 머리·손 자세로 마네킹을 세우고 명판을 갱신
            if (pendingCase) ExhibitMannequin.Create(pendingCase, mannequinPrefab, mannequinMaterial, XRRig.Instance);
            if (pendingId) pendingId.text = MuseumSession.RegistrationNo;
            if (pendingStatus) pendingStatus.text = "HUMAN REPLICA";
            if (pendingRecords) pendingRecords.text = "REGISTRATION COMPLETE";
            MuseumSession.SetRecord("Epilogue.exhibit", MuseumSession.RegistrationNo);
            yield return new WaitForSeconds(1.2f);

            var cine = new Cinematic(this);
            yield return cine.FadeScreen(1f, 1.6f);
            yield return cine.Play();                                             // SHOT 01–04 (약 15초)
            yield return new WaitForSeconds(3f);                                  // SHOT 05 — 카메라 정지 · 3초 정적
            yield return Speak("truth_end_thanks");
            yield return new WaitForSeconds(1.5f);
            yield return cine.FadeScreen(0f, 2.5f);                               // 암전
            cine.Dispose();

            if (es)
            {
                yield return new WaitForSeconds(1.2f);
                yield return es.TitleAndCredits();                                // THE MUSEUM OF LIES · 거짓말하는 박물관 · 엔딩 크레딧
                yield return new WaitForSeconds(1.2f);
                bool done = false;                                                // (기존 쿠키 — 처음과 같은 목소리)
                if (!DialogueManager.Play("cookie_awake", () => done = true)) done = true;
                float t = 0; while (!done && t < 20f) { t += Time.deltaTime; yield return null; }
                yield return new WaitForSeconds(1.5f);
            }
            MuseumSession.FinishMuseum();
            if (comparison) comparison.text = "등록 번호 — " + MuseumSession.RegistrationNo + "\n사전 자기 평가 — " + (MuseumSession.Record("Registration.self_trust") ?? "응답 없음");
            PlaceEndingPanel();
            ending.SetActive(true);
            if (es) { yield return es.FromBlack(2.5f); es.Cleanup(); }
        }

        /// <summary>
        /// 시네마틱 카메라 + 고정된 가상 스크린. 스크린은 암전 속 플레이어 정면 1.8 m에 세계 고정(머리를 따라오지 않음).
        /// 카메라는 명판 클로즈업에서 천천히 뒤로 물러나 일곱 유리관을 한 화면에 담는다 (뒷벽·입구 문은 이 카메라에서만 숨김).
        /// </summary>
        class Cinematic
        {
            readonly TruthRoomController _c;
            readonly Camera _cam; readonly RenderTexture _rt; readonly GameObject _screen; readonly Material _mat;
            readonly List<(GameObject go, int layer)> _restore = new List<(GameObject, int)>();

            public Cinematic(TruthRoomController c)
            {
                _c = c;
                _rt = new RenderTexture(1600, 900, 24) { antiAliasing = 2 };
                var go = new GameObject("[CinematicCamera]");
                _cam = go.AddComponent<Camera>(); _cam.targetTexture = _rt; _cam.nearClipPlane = 0.02f; _cam.farClipPlane = 60f;
                _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = Color.black; _cam.stereoTargetEye = StereoTargetEyeMask.None;
                _cam.cullingMask = ~(1 << CinemaLayer);
                if (c.cinemaHide != null) foreach (var h in c.cinemaHide) if (h) SetLayer(h);
                if (c.cinemaFloor) c.cinemaFloor.SetActive(true);
                // 모든 유리관 조명을 켠 상태로 촬영
                SetLamps(c.archiveLamps, c.lampOn); SetLamps(c.pendingLamps, c.lampOn);
                foreach (var l in Join(c.archiveLights, c.pendingLights)) if (l) { l.enabled = true; l.intensity = c.caseLightIntensity; }
                // 스크린
                _screen = GameObject.CreatePrimitive(PrimitiveType.Quad); _screen.name = "[CinematicScreen]";
                Object.Destroy(_screen.GetComponent<Collider>());
                _screen.layer = CinemaLayer;
                _mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                _mat.SetFloat("_Surface", 1f); _mat.SetFloat("_Blend", 0f); _mat.SetFloat("_ZWrite", 0f);
                _mat.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
                _mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); _mat.renderQueue = 3001;   // 엔딩 암전 구(2999) 위에 그린다
                _mat.SetTexture("_BaseMap", _rt); _mat.SetColor("_BaseColor", new Color(1, 1, 1, 0));
                _screen.GetComponent<Renderer>().sharedMaterial = _mat;
                _screen.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var head = XRRig.Instance ? XRRig.Instance.head : Camera.main ? Camera.main.transform : null;
                var f = head ? Vector3.ProjectOnPlane(head.forward, Vector3.up) : Vector3.forward; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward; f.Normalize();
                var p = head ? head.position + f * 1.8f : new Vector3(0, 1.5f, 0);
                _screen.transform.SetPositionAndRotation(p, Quaternion.LookRotation(f));
                _screen.transform.localScale = new Vector3(1.6f, 0.9f, 1f);
                Shot(0f);
            }

            static IEnumerable<Light> Join(Light[] a, Light[] b) { if (a != null) foreach (var x in a) yield return x; if (b != null) foreach (var x in b) yield return x; }
            static void SetLamps(Renderer[] r, Material m) { if (r != null) foreach (var x in r) if (x) x.sharedMaterial = m; }
            void SetLayer(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) { _restore.Add((t.gameObject, t.gameObject.layer)); t.gameObject.layer = CinemaLayer; } }

            public IEnumerator FadeScreen(float to, float seconds)
            {
                float from = _mat.GetColor("_BaseColor").a;
                for (float t = 0; t < seconds; t += Time.deltaTime) { _mat.SetColor("_BaseColor", new Color(1, 1, 1, Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / seconds)))); yield return null; }
                _mat.SetColor("_BaseColor", new Color(1, 1, 1, to));
            }

            // 키프레임: (시간, 위치, 바라보는 점, 화각)
            struct K { public float t; public Vector3 p, look; public float fov; public K(float t, Vector3 p, Vector3 l, float f) { this.t = t; this.p = p; look = l; fov = f; } }
            K[] Keys()
            {
                var c = _c.pendingCase ? _c.pendingCase.position : new Vector3(4.1f, 0, -1.95f);
                var label = c + new Vector3(0, 0.62f, -0.5f);
                float midX = -0.6f;
                return new[]
                {
                    new K(0f,  label + new Vector3(0, 0.12f, -0.42f), label, 34f),                                   // SHOT 01 — 등록 번호
                    new K(3.5f, label + new Vector3(0, 0.22f, -0.75f), label + new Vector3(0, 0.2f, 0), 38f),
                    new K(7.5f, c + new Vector3(0, 1.15f, -2.2f), c + new Vector3(0, 1.0f, 0), 48f),               // SHOT 02 — 손과 몸
                    new K(10.5f, c + new Vector3(0, 1.3f, -3.4f), c + new Vector3(0, 1.2f, 0), 50f),               // SHOT 03 — 전체 마네킹
                    new K(16f, new Vector3(midX, 1.7f, -9.2f), new Vector3(midX, 1.2f, c.z), 52f),                  // SHOT 04 — 일곱 번째 전시물
                };
            }

            void Shot(float time)
            {
                var k = Keys();
                int i = 0; while (i < k.Length - 2 && time > k[i + 1].t) i++;
                float u = Mathf.Clamp01((time - k[i].t) / Mathf.Max(0.01f, k[i + 1].t - k[i].t));
                u = Mathf.SmoothStep(0, 1, u);
                var p = Vector3.Lerp(k[i].p, k[i + 1].p, u);
                var l = Vector3.Lerp(k[i].look, k[i + 1].look, u);
                _cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(l - p));
                _cam.fieldOfView = Mathf.Lerp(k[i].fov, k[i + 1].fov, u);
            }

            public IEnumerator Play()
            {
                float end = Keys()[Keys().Length - 1].t;
                yield return new WaitForSeconds(1.5f);                     // 명판을 읽을 시간
                for (float t = 0; t < end; t += Time.deltaTime) { Shot(t); yield return null; }
                Shot(end);
            }

            public void Dispose()
            {
                foreach (var (go, layer) in _restore) if (go) go.layer = layer;
                if (_c.cinemaFloor) _c.cinemaFloor.SetActive(false);
                if (_cam) Object.Destroy(_cam.gameObject);
                if (_screen) Object.Destroy(_screen);
                if (_rt) _rt.Release();
            }
        }

        // ───────────── 16 · 17 — 능력 · 행동 기록 (실제 기록만 말한다) ─────────────
        IEnumerator PlayAbilityObservation(System.Action done)
        {
            yield return Speak("truth_ability_q");
            string self = MuseumSession.Record("Ability.self_assessment");
            int ans = System.Array.IndexOf(AbilityAnswers, self);
            if (ans >= 0)
            {
                yield return Speak("truth_ability_answered");
                yield return Speak("truth_ability_ans_" + ans);
            }
            yield return new WaitForSeconds(1.5f);
            int.TryParse(Value("Ability.corrected_catches"), out int corrected);
            int.TryParse(Value("Ability.corrected_trials"), out int correctedTrials);
            int.TryParse(Value("Ability.early_assists"), out int early);
            int.TryParse(Value("Ability.late_assists"), out int late);
            bool intervened = correctedTrials > 0 || early > 0 || late > 0;
            if (intervened)
            {
                yield return Speak("truth_ability_intervened");
                if (correctedTrials > 0) yield return Speak("truth_ability_position");
                if (early + late > 0) yield return Speak("truth_ability_timing");
                // 보조가 적용된 성공 — 위치 보정 성공과 타이밍 보조 중 큰 값 (겹칠 수 있으므로 합산하지 않는다)
                int assisted = Mathf.Max(corrected, early + late);
                if (assisted > 0)
                    yield return SpeakComposed("truth_ability_assisted", $"귀하의 성공 중 {assisted}회에 시스템의 보조가 적용되었습니다.",
                        Join("p_assist_a", MolVoiceComposer.Number(assisted), "p_assist_b"));
                yield return new WaitForSeconds(3f);
                yield return Speak("truth_ability_where");
            }
            else yield return Speak("truth_ability_no_intervention");
            yield return Speak("truth_ability_preserved");
            active = -1; done?.Invoke();
        }

        IEnumerator PlayWillObservation(System.Action done)
        {
            yield return Speak("truth_will_intro");
            if (float.TryParse(Value("DoNothing.duration"), NumberStyles.Float, CultureInfo.InvariantCulture, out float waited))
            {
                var parts = new List<string> { "p_wait_a" }; parts.AddRange(MolVoiceComposer.Seconds(waited)); parts.Add("p_wait_b");
                yield return SpeakComposed("truth_will_waited", $"귀하의 대기 시간은 {waited:0.#}초였습니다.", parts);
            }
            yield return new WaitForSeconds(1f);
            string status = MuseumSession.Record("DoNothing.status");
            if (status == "관찰 완료") yield return Speak("truth_will_full_wait");
            else if (MuseumSession.Record("DoNothing.after_stimulus") == "yes") yield return Speak("truth_will_stimulus");
            yield return new WaitForSeconds(1.2f);
            yield return Speak("truth_will_outro");
            active = -1; done?.Invoke();
        }

        /// <summary>능력관 자기 평가 선택지 (AbilityGame.EvalOptions와 같은 순서·문구) — 응답별 음성이 따로 있다.</summary>
        public static readonly string[] AbilityAnswers = MuseumOfLies.Ability.AbilityGame.EvalOptionsPublic;

        static List<string> Join(string a, List<string> mid, string b) { var l = new List<string> { a }; l.AddRange(mid); l.Add(b); return l; }

        void PlaceEndingPanel()
        {
            var rig = XRRig.Instance;
            if (!ending || !rig || !rig.head) return;
            var f = rig.head.forward; f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward; f.Normalize();
            var p = rig.head.position + f * 1.5f; p.y = 1.45f;
            ending.transform.SetPositionAndRotation(p, Quaternion.LookRotation(f));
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
