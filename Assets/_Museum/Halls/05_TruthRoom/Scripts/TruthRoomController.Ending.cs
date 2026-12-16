using System.Collections;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// FINAL CHAPTER — 마지막 전시 (시나리오 확정본).
    /// SCENE 01 거짓말의 공개(세 패널, 실제 기록) → 02 기록의 주인 → 03 인간을 닮은 전시물(유리관 · 손 스캔 · 동기화)
    /// → 04 마지막 관람 패스(봉쇄 · EXHIBIT 등록 · "인간이라고 소개한 적이 없습니다") → 05 외부 시점 · 감사 인사 · 처음과 같은 안내 방송 → END.
    /// 실제 HMD 추적과 안전 메뉴는 끝까지 유지된다. 기록이 없으면 "측정되지 않음".
    /// </summary>
    public partial class TruthRoomController
    {
        bool _tagged;
        float _start;
        static readonly string[] TitleBefore = { "상품 감별 기록", "공 잡기 수행 기록", "전시 기록 안정화 절차" };
        static readonly string[] TitleAfter = { "감각 반응 기록", "능력 인식 기록", "행동 반응 기록" };

        public bool AtMark(Vector3 position)
        {
            Vector3 local = marker.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= .42f && Mathf.Abs(local.z) <= .4f && local.y > .35f && local.y < 2.6f;
        }

        IEnumerator Start()
        {
            if (!MuseumSession.FinalUnlocked && !Debug.isDebugBuild)
            {
                SceneTransition.Load("CentralHall");
                yield break;
            }
            if (MuseumSession.Record("Registration.exhibit") == "complete")
            {
                ShowTitle();
                yield break;
            }
            if (!MuseumSession.PassIssued && Debug.isDebugBuild) { MuseumSession.IssuePass(); MuseumSession.TagPass(); }   // 개발용 직접 실행
            PassDock.Ensure(passPrefab);
            _start = Time.time;
            // 초기 상태: 패널 꺼짐 · 유리관 조명 꺼짐 · 마네킹 어둠 속 · 명판 비어 있음
            for (int i = 0; i < 3; i++) { SetPanel(i, false); if (resultTitles.Length > i && resultTitles[i]) resultTitles[i].text = TitleBefore[i]; }
            FillResults();
            if (ownerBanner) ownerBanner.SetActive(false);
            if (mannequinLight) mannequinLight.enabled = false;
            if (mannequinPlate) mannequinPlate.text = "미완성 전시물";
            if (nameplate) nameplate.text = "";
            if (monitor) monitor.text = "";
            if (spotlight) spotlight.intensity = 0f;
            if (markGlow && markOff) markGlow.sharedMaterial = markOff;
            if (handScanner) handScanner.Arm(false);
            if (passScanner) { passScanner.Arm(false); passScanner.Tagged += () => _tagged = true; }

            // ── SCENE 01. 거짓말의 공개
            yield return new WaitForSeconds(0.8f);
            SetPanel(0, true);
            yield return SayAndWait("final_intro", 15f);
            yield return Truth(0, "truth_weight");
            yield return Truth(1, AbilityCorrected ? "truth_ability" : "truth_ability_none");
            yield return TruthDoNothing();

            // ── SCENE 02. 기록의 주인
            for (int i = 0; i < 3; i++) SetPanel(i, true);
            if (ownerBanner) { if (ownerText) ownerText.text = $"VISITOR  ·  ID. {MuseumSession.PassNumber}\n<size=60%>귀하에 관한 기록</size>"; ownerBanner.SetActive(true); }
            sound.PlayOneShot(ProceduralSfx.Ding(), 0.5f);
            yield return SayAndWait("record_owner", 25f);

            // ── SCENE 03. 인간을 닮은 전시물
            for (int i = 0; i < 3; i++) SetPanel(i, false);
            if (ownerBanner) ownerBanner.SetActive(false);
            StartCoroutine(LowerCenterPanel());
            if (mannequinLight) mannequinLight.enabled = true;
            sound.PlayOneShot(ProceduralSfx.Rise(0.8f), 0.5f);
            yield return SayAndWait("replica", 25f);
            if (spotlight) spotlight.intensity = .9f;   // 마네킹 맞은편 유리관 내부 조명
            yield return SayAndWait("activation", 12f);
            if (markGlow && markOn) markGlow.sharedMaterial = markOn;
            while (!rig.head || !AtMark(rig.head.position) || Time.timeScale == 0) yield return null;
            MuseumSession.SetRecord("Final.at_mark", (Time.time - _start).ToString("F1"));
            var subtitles = DialogueManager.Instance ? DialogueManager.Instance.subtitle : null;
            if (subtitles) { subtitles.distance = .55f; subtitles.drop = .21f; subtitles.transform.localScale *= .4f; }
            bool scanned = false;
            if (handScanner) { handScanner.Scanned += () => scanned = true; handScanner.Arm(true); } else scanned = true;
            DialogueManager.StopAll();
            DialogueManager.Play("final_hand");
            while (!scanned) yield return null;
            DialogueManager.StopAll();
            if (sync) sync.Begin();
            float t0 = Time.time;
            // 플레이어가 몇 차례 움직임을 바꿔 보도록 — 충분히 움직였거나 시간이 지나면
            while (Time.time - t0 < discoverSeconds && !(sync && sync.MovedDistance > 2.5f && Time.time - t0 > 3f)) yield return null;
            MuseumSession.SetRecord("Final.sync_moved_m", sync ? sync.MovedDistance.ToString("F2") : "");
            yield return SayAndWait("sync_done", 10f);

            // ── SCENE 04. 마지막 관람 패스
            if (passScanner) passScanner.Arm(true); else _tagged = true;
            DialogueManager.Play("final_ready");
            if (PassDock.Instance) PassDock.Instance.Attention(true);   // 마지막 태그: 홀더 표시등
            while (!_tagged) yield return null;   // 처음과 같은 인식음 (PassScanner)
            if (PassDock.Instance) PassDock.Instance.Attention(false);
            DialogueManager.StopAll();
            float tagAt = Time.time;
            if (sync) sync.Freeze();
            rig.SetLocomotionActive(false);   // 가상 이동만 멈춘다 — 머리 추적 · 안전 메뉴는 그대로
            yield return new WaitForSeconds(0.9f);   // 이번에는 문이 열리지 않는다
            sound.PlayOneShot(ProceduralSfx.DoorWhoosh(2.0f));   // 등 뒤의 기계 작동음
            for (float t = 0; t < 2.0f; t += Time.deltaTime) { SetClosure(Mathf.SmoothStep(0, 1, t / 2.0f)); yield return null; }
            SetClosure(1);
            sound.PlayOneShot(ProceduralSfx.Knock());   // 철컥
            if (mannequinLight) mannequinLight.enabled = false;
            spotlight.intensity = 4;
            yield return new WaitForSeconds(0.8f);
            yield return SayAndWait("lock_a", 10f);
            MuseumSession.MarkPassExhibit();
            sound.PlayOneShot(ProceduralSfx.Ding(), 0.4f);
            if (nameplate) nameplate.text = "HUMAN REPLICA\n<size=55%>인간 모사 개체</size>";
            if (monitor) monitor.text = $"<size=60%>VISITOR  →  EXHIBIT</size>\nNO. {MuseumSession.PassNumber}\n<size=70%>HUMAN REPLICA</size>";
            // 같은 카드의 VISITOR → EXHIBIT 변환을 눈앞에서 보여 주고 끝날 때까지 기다린다 (VisitorPass.ExhibitTransition)
            var card = PassDock.Instance ? PassDock.Instance.Pass : null;
            DialogueManager.Play("pass_changed");
            for (float w = 0f; w < 10f && (w < 1.5f || (card && card.Transforming)); w += Time.deltaTime) yield return null;
            yield return SayAndWait("lock_b", 20f);
            yield return SayAndWait("misunderstanding", 14f);

            // ── SCENE 05. 전시되어 주셔서 감사합니다
            SceneTransition.FadeToBlack(.6f);
            yield return new WaitForSeconds(.7f);
            if (sync && caseCenter) sync.PlaceAt(caseCenter);
            yield return RenderExterior();
            room.SetActive(false);
            if (exteriorPlacard) exteriorPlacard.SetActive(true);
            Present(screen);
            SceneTransition.FadeFromBlack(.6f);
            yield return new WaitForSeconds(1.5f);
            yield return SayAndWait("final_end", 14f);
            yield return new WaitForSeconds(0.8f);
            SceneTransition.FadeToBlack(.8f);
            yield return new WaitForSeconds(1.2f);
            screen.SetActive(false);
            // 암전 — 멀리서 자동문이 열리고, 처음과 똑같은 안내 방송 (다음 관람객)
            if (broadcast)
            {
                broadcast.PlayOneShot(ProceduralSfx.DoorWhoosh(1.2f), 0.35f);
                yield return new WaitForSeconds(1.4f);
                if (broadcastClips != null)
                    foreach (var c in broadcastClips) if (c) { broadcast.PlayOneShot(c); yield return new WaitForSeconds(c.length + .5f); }
            }
            yield return new WaitForSeconds(1f);
            MuseumSession.SetRecord("Registration.exhibit", "complete");
            MuseumSession.SetRecord("Registration.ending_seconds", (Time.time - tagAt).ToString("F1"));
            MuseumSession.SetRecord("Final.total_seconds", (Time.time - _start).ToString("F1"));
            MuseumSession.FinishMuseum();
            ShowTitle();
            SceneTransition.FadeFromBlack(.8f);
        }

        // ───────────── SCENE 01 helpers ─────────────
        void SetPanel(int i, bool on)
        {
            if (resultLights.Length > i && resultLights[i]) resultLights[i].enabled = on;
            if (resultPanels.Length > i && resultPanels[i]) resultPanels[i].alpha = on ? 1f : .25f;
            if (resultTitles.Length > i && resultTitles[i]) resultTitles[i].alpha = on ? 1f : .25f;
        }

        IEnumerator Truth(int i, string dialogue)
        {
            for (int k = 0; k < 3; k++) SetPanel(k, k == i);
            sound.PlayOneShot(ProceduralSfx.Clink(), 0.35f);
            yield return SayAndWait(dialogue, 40f);
            yield return Relabel(i);
        }

        IEnumerator TruthDoNothing()
        {
            for (int k = 0; k < 3; k++) SetPanel(k, k == 2);
            sound.PlayOneShot(ProceduralSfx.Clink(), 0.35f);
            yield return SayAndWait("truth_dn_a", 30f);
            string status = MuseumSession.Record("DoNothing.status");
            if (status == "관찰 완료") yield return SayAndWait("truth_dn_full", 8f);
            else if (float.TryParse(MuseumSession.Record("DoNothing.duration"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sec))
            {
                int s = Mathf.Clamp(Mathf.RoundToInt(sec), 1, 59);
                var clip = Resources.Load<AudioClip>("MOLParts/ue_dn_left_" + s);
                bool done = false;
                DialogueManager.PlayComposed("truth_dn_left", $"귀하께서는 {s}초 후 지정된 상태에서 벗어나셨습니다.", clip, () => done = true, .6f);
                float t = 0; while (!done && t < 10f) { t += Time.deltaTime; yield return null; }
            }
            yield return SayAndWait("truth_dn_b", 20f);
            yield return Relabel(2);
        }

        /// <summary>‘상품 감별 기록’ → ‘감각 반응 기록’ 처럼 문구가 바뀌고 기록이 저장된다.</summary>
        IEnumerator Relabel(int i)
        {
            if (resultTitles.Length <= i || !resultTitles[i]) yield break;
            var t = resultTitles[i];
            for (float a = 1; a > 0; a -= Time.deltaTime * 3f) { t.alpha = a; yield return null; }
            t.text = $"<s>{TitleBefore[i]}</s>   →   {TitleAfter[i]}";
            sound.PlayOneShot(ProceduralSfx.Ding(), 0.35f);
            for (float a = 0; a < 1; a += Time.deltaTime * 3f) { t.alpha = a; yield return null; }
            t.alpha = 1;
            yield return new WaitForSeconds(0.6f);
        }

        IEnumerator LowerCenterPanel()
        {
            if (resultStands.Length < 2 || !resultStands[1]) yield break;
            var tr = resultStands[1]; var a = tr.position; var b = a - Vector3.up * 2.2f;
            for (float t = 0; t < 2.2f; t += Time.deltaTime) { tr.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t / 2.2f)); yield return null; }
            tr.gameObject.SetActive(false);
        }

        static IEnumerator SayAndWait(string id, float timeout)
        {
            bool done = false; if (!DialogueManager.Play(id, () => done = true)) done = true;
            float t = 0; while (!done && t < timeout) { t += Time.deltaTime; yield return null; }
        }

        static bool AbilityCorrected => int.TryParse(MuseumSession.Record("Ability.corrected_trials"), out int n) && n > 0;

        /// <summary>유리관 밖 고정 시점을 한 프레임만 그려 화면에 띄운다 (두 번째 실시간 카메라 없음).</summary>
        IEnumerator RenderExterior()
        {
            if (!exteriorCamera || !exteriorImage) yield break;
            var rt = new RenderTexture(1280, 720, 24) { name = "FinalExhibitShot" };
            exteriorCamera.targetTexture = rt;
            exteriorCamera.stereoTargetEye = StereoTargetEyeMask.None;
            exteriorCamera.clearFlags = CameraClearFlags.SolidColor; exteriorCamera.backgroundColor = Color.black;
            if (exhibitRow) exhibitRow.SetActive(true);
            exterior.SetActive(true);
            SetClosure(1);
            if (monitor) monitor.transform.parent.gameObject.SetActive(false);
            exteriorCamera.enabled = true;
            yield return null; yield return new WaitForEndOfFrame();
            exteriorCamera.enabled = false;
            if (exhibitRow) exhibitRow.SetActive(false);
            if (monitor) monitor.transform.parent.gameObject.SetActive(true);
            exteriorImage.texture = rt;
        }

        public void SetClosure(float amount)
        {
            left.localPosition = new Vector3(-1.53f + amount, 1.32f, -1.1f);
            right.localPosition = new Vector3(1.53f - amount, 1.32f, -1.1f);
            if (amount > 0f) spotlight.intensity = Mathf.Lerp(.9f, 2.8f, amount);
            if (ambient) ambient.intensity = Mathf.Lerp(.38f, .08f, amount);
            if (amount >= 1 && exterior) exterior.SetActive(false);
        }

        void Present(GameObject panel)
        {
            var head = rig.head;
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            panel.transform.SetPositionAndRotation(head.position + forward * 1.85f, Quaternion.LookRotation(forward));
            panel.SetActive(true);
            var camera = head.GetComponentInChildren<Camera>();
            if (camera) { camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black; }
        }

        void ShowTitle()
        {
            rig.SetLocomotionActive(false);
            room.SetActive(false);
            screen.SetActive(false);
            Present(title);
            // 엔딩 이후 선택 질문 — 응답하지 않고 끝낼 수 있다 (정답/오답 없음)
            if (reflection)
            {
                var head = rig.head; var f = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized; if (f.sqrMagnitude < .01f) f = Vector3.forward;
                var r = Quaternion.LookRotation(f) * Quaternion.Euler(0, 38f, 0);
                reflection.transform.SetPositionAndRotation(head.position + r * Vector3.forward * 1.6f - Vector3.up * 0.15f, r);
                reflection.Ask("AFTER THE EXHIBIT  ·  선택 질문", "당신은 인간입니까?", new[] { "YES", "NO" }, i =>
                {
                    MuseumSession.SetRecord("Final.human_answer", i < 0 ? "응답 없음" : i == 0 ? "YES" : "NO");
                    MuseumSession.Export();
                    if (i < 0) { reflection.Hide(); return; }
                    reflection.Ask("AFTER THE EXHIBIT", i == 0 ? "무엇이 당신을 인간이라고 확신하게 합니까?" : "무엇이 당신을 인간이 아니라고 생각하게 합니까?", new[] { "닫기" }, _ => reflection.Hide());
                });
            }
        }

        public void NewVisit()
        {
            MuseumSession.Begin();
            SceneTransition.Load("Entrance");
        }

        // ───────────── 세 패널 본문 (실제 기록만) ─────────────
        void FillResults()
        {
            if (resultPanels == null || resultPanels.Length < 3) return;
            string V(string key, string unit = "") { var v = Value(key); return v.StartsWith("측정되지") ? "측정되지 않음" : v + unit; }
            string dim = Dim;
            // 01 WEIGHT — 처음 예상 → 직접 들어 본 뒤 최종 선택 (실제 기록만) · 판단 기준 응답
            string Item(string key) { var v = Value(key); if (v.StartsWith("측정되지")) return null; int k = v.IndexOf(" · "); return k >= 0 ? v.Substring(k + 3) : v; }
            var w = $"<color=#{dim}>들어 보기 전 예상  →  직접 들어 본 뒤 포장</color>\n";
            string[] names = { "크기", "재질", "복합" };
            int shown = 0;
            for (int r = 1; r <= 3; r++)
            {
                string fin = Item($"Weight.r{r}_final");
                if (fin == null) { w += $"{r:00} {names[r - 1]}   측정되지 않음\n"; continue; }
                shown++;
                string ini = Item($"Weight.r{r}_initial") ?? "응답 없음";
                string ch = Value($"Weight.r{r}_changed");
                string mark = ch == "변경" ? "   <b>판단 변경</b>" : ch == "유지" ? "   <size=80%>유지</size>" : "";
                w += $"{r:00} {names[r - 1]}   {ini}  →  <b>{fin}</b>{mark}\n";
            }
            if (shown > 0 && !Value("Weight.changed_count").StartsWith("측정되지")) w += $"<size=85%>직접 느낀 뒤 판단을 바꾼 주문  {Value("Weight.changed_count")} / {shown}</size>\n";
            w += $"\n<color=#{dim}>무엇을 가장 신뢰하셨습니까?</color>\n{V("Weight.trust")}\n\n";
            w += "현실의 컨트롤러 무게   <b>변화 없음</b>";
            resultPanels[0].text = w;
            // 02 ABILITY — 성공 · 실제 보정 · 자기평가
            var a = $"<color=#{dim}>라운드별 성공</color>\n기본 {V("Ability.basic")}   ·   {V("Ability.boost")}   ·   마지막 {V("Ability.final")}\n\n";
            a += $"<color=#{dim}>시스템 보정 (실제 컨트롤러 ↔ 가상 손)</color>\n적용 {V("Ability.corrected_trials", "회")} · 그중 성공 {V("Ability.corrected_catches", "회")}\n";
            a += $"위치 보정 평균 {V("Ability.correction_mean_cm", " cm")} · 타이밍 보정 {V("Ability.early_assists")}/{V("Ability.late_assists")}\n\n";
            a += $"<color=#{dim}>귀하의 자기평가 — 실력이 향상되었다고 느꼈습니까?</color>\n{V("Ability.self_assessment")}";
            resultPanels[1].text = a;
            // 03 DO NOTHING — 눈 · 실제 기다린 시간 · 종료
            string status = Value("DoNothing.status");
            var d = "<size=200%>●      ●</size>\n\n";
            d += $"<color=#{dim}>귀하가 기다린 시간</color>\n<size=150%><b>{V("DoNothing.duration", "초")}</b></size>  /  60초\n\n";
            d += $"<color=#{dim}>종료</color>\n{(status == "관찰 완료" ? "60초 완료" : status.StartsWith("측정") ? "측정되지 않음" : "지정된 상태에서 벗어남")}";
            resultPanels[2].text = d;
        }

        static string Dim => ColorUtility.ToHtmlStringRGB(Color.Lerp(MuseumPalette.Ivory, MuseumPalette.Charcoal, 0.45f));
    }
}
