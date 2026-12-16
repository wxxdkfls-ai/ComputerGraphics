using System.Collections;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// FINAL CHAPTER — 마지막 전시 (시나리오 확정본).
    /// SCENE 01 거짓말의 공개(표지판 앞 발판 세 곳, 실제 기록) → 02 기록의 주인 → 03 인간을 닮은 전시물(표시된 위치 · 거울 속 마네킹 · 손 올리기 · 전시 자세)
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
            if (mirrorGlow) mirrorGlow.SetActive(false);
            if (passScanner) { passScanner.Arm(false); passScanner.Tagged += () => _tagged = true; }

            // ── SCENE 01. 거짓말의 공개 — 표지판 앞 발판에 서면 그 전시실의 해설이 나온다 (무게 → 능력 → 아무것도 하지 않기)
            for (int i = 0; i < 3; i++) SetPad(i, padOff);
            yield return new WaitForSeconds(0.6f);
            yield return SayAndWait("final_intro", 18f);
            string[] truth = { "truth_weight", AbilityCorrected ? "truth_ability" : "truth_ability_none", null };
            for (int i = 0; i < 3; i++)
            {
                yield return StandOnPad(i);
                if (i < 2) yield return Truth(i, truth[i]); else yield return TruthDoNothing();
                SetPad(i, padDone);
            }

            // ── SCENE 02. 기록의 주인 (세 해설을 다 들은 뒤 — 짧게)
            for (int i = 0; i < 3; i++) SetPanel(i, true);
            if (ownerBanner) { if (ownerText) ownerText.text = $"VISITOR  ·  ID. {MuseumSession.PassNumber}\n<size=60%>귀하에 관한 기록</size>"; ownerBanner.SetActive(true); }
            sound.PlayOneShot(ProceduralSfx.Ding(), 0.5f);
            yield return SayAndWait("record_owner", 14f);

            // ── SCENE 03. 인간을 닮은 전시물 — 표시된 위치 → 앞의 거울에 마네킹이 비친다
            for (int i = 0; i < 3; i++) { SetPanel(i, false); SetPad(i, padOff); }
            if (ownerBanner) ownerBanner.SetActive(false);
            StartCoroutine(LowerCenterPanel());
            if (spotlight) spotlight.intensity = .9f;   // 유리관 내부 조명
            if (markGlow && markOn) markGlow.sharedMaterial = markOn;
            DialogueManager.Play("activation");
            float hint = Time.time + 12f;
            while (!rig.head || !AtMark(rig.head.position) || Time.timeScale == 0)
            {
                if (Time.time > hint && !Talking) { DialogueManager.Play("activation"); hint = Time.time + 14f; }
                yield return null;
            }
            DialogueManager.StopAll();
            MuseumSession.SetRecord("Final.at_mark", (Time.time - _start).ToString("F1"));
            var subtitles = DialogueManager.Instance ? DialogueManager.Instance.subtitle : null;
            if (subtitles) { subtitles.distance = .55f; subtitles.drop = .21f; subtitles.transform.localScale *= .4f; }

            // ── SCENE 03-1. 관람 패스 등록 — 입장할 때 받은 패스를 리더에 올려 둔다 (그대로 놓여 있다)
            if (passScanner) passScanner.Arm(true); else _tagged = true;
            if (PassDock.Instance) PassDock.Instance.Attention(true);   // 홀더 표시등
            DialogueManager.Play("pass_place");
            float again = Time.time + 14f;
            while (!_tagged)
            {
                if (Time.time > again && !Talking) { DialogueManager.Play("pass_place"); again = Time.time + 16f; }
                yield return null;
            }
            if (PassDock.Instance) PassDock.Instance.Attention(false);
            DialogueManager.StopAll();
            float tagAt = Time.time;
            MuseumSession.SetRecord("Final.pass_placed", (tagAt - _start).ToString("F1"));
            var card = PassDock.Instance ? PassDock.Instance.Pass : null;
            if (card && passSlot)
            {
                // 손을 놓으면 홀더가 아니라 리더 위로 돌아가 놓이고, 거기서 더는 집을 수 없다
                System.Action<bool> lockOnReader = null;
                lockOnReader = _ => { card.Locked = true; card.Seated -= lockOnReader; };
                card.Seated += lockOnReader;
                card.SetHome(passSlot, false);
            }
            yield return SayAndWait("pass_ok", 6f);

            // ── SCENE 03-2. 거울이 켜진다 — 그 안의 모습은 처음부터 마네킹이다
            if (mirrorGlow) mirrorGlow.SetActive(true);
            if (mannequinLight) mannequinLight.enabled = true;
            sound.PlayOneShot(ProceduralSfx.Rise(0.8f), 0.5f);
            if (sync) sync.Begin();
            float t0 = Time.time;
            yield return SayAndWait("mirror_on", 10f);
            yield return SayAndWait("replica", 25f);   // 그동안 팔 · 다리를 움직여 본다
            MuseumSession.SetRecord("Final.sync_moved_m", sync ? sync.MovedDistance.ToString("F2") : "");

            // 손을 올려 주십시오 — 거울 속 마네킹도 같이 올린다
            DialogueManager.Play("pose_hands");
            float hu = 0f, ask = Time.time; bool raised = false;
            while (Time.time - ask < handsUpTimeout)
            {
                hu = HandsUp() ? hu + Time.deltaTime : 0f;
                if (hu > 0.4f) { raised = true; break; }
                yield return null;
            }
            MuseumSession.SetRecord("Final.hands_up", raised ? (Time.time - ask).ToString("F1") : "응답 없음");
            if (raised) { sound.PlayOneShot(ProceduralSfx.Ding(), 0.45f); if (rig.leftHand) rig.Haptic(rig.leftHand, .3f, .08f); if (rig.rightHand) rig.Haptic(rig.rightHand, .3f, .08f); }
            DialogueManager.StopAll();
            yield return SayAndWait("sync_done", 6f);

            // 원하는 자세 → 셋을 세면 그 자세 그대로 굳는다
            yield return SayAndWait("pose_free", 12f);
            for (int n = Mathf.RoundToInt(poseCountdown); n > 0; n--)
            {
                if (monitor) monitor.text = $"<size=60%>EXHIBIT POSE</size>\n<size=160%>{n}</size>";
                sound.PlayOneShot(ProceduralSfx.Clink(), 0.4f);
                yield return new WaitForSeconds(1f);
            }
            if (sync) sync.Freeze();
            sound.PlayOneShot(ProceduralSfx.Knock(), 0.8f);   // 찰칵 — 거울 속 마네킹이 더 이상 따라 하지 않는다
            if (rig.leftHand) rig.Haptic(rig.leftHand, .5f, .1f); if (rig.rightHand) rig.Haptic(rig.rightHand, .5f, .1f);
            MuseumSession.SetRecord("Final.pose_captured", (Time.time - t0).ToString("F1"));

            // ── SCENE 04. 예고 없이 — 유리관이 닫히고, 리더 위의 패스가 VISITOR → EXHIBIT
            rig.SetLocomotionActive(false);   // 가상 이동만 멈춘다 — 머리 추적 · 안전 메뉴는 그대로
            sound.PlayOneShot(ProceduralSfx.DoorWhoosh(1.6f));   // 등 뒤의 기계 작동음
            for (float t = 0; t < 1.6f; t += Time.deltaTime) { SetClosure(Mathf.SmoothStep(0, 1, t / 1.6f)); yield return null; }
            SetClosure(1);
            sound.PlayOneShot(ProceduralSfx.Knock());   // 철컥
            if (mannequinLight) mannequinLight.enabled = false;
            spotlight.intensity = 4;
            MuseumSession.MarkPassExhibit();
            if (nameplate) nameplate.text = "HUMAN REPLICA\n<size=55%>인간 모사 개체</size>";
            if (monitor) monitor.text = $"<size=60%>VISITOR  →  EXHIBIT</size>\nNO. {MuseumSession.PassNumber}\n<size=70%>HUMAN REPLICA</size>";
            // 같은 카드의 VISITOR → EXHIBIT 변환을 눈앞에서 보여 주고 끝날 때까지 기다린다 (VisitorPass.ExhibitTransition)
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
        void SetPad(int i, Material m) { if (pads != null && pads.Length > i && pads[i] && m) pads[i].sharedMaterial = m; }

        public bool OnPad(int i, Vector3 head)
        {
            if (pads == null || pads.Length <= i || !pads[i]) return true;
            var c = pads[i].transform.position; c.y = head.y;
            return Vector3.Distance(c, head) < .42f;
        }

        /// <summary>i번 발판에 불을 켜고, 플레이어가 그 위에 설 때까지 기다린다. 오래 서 있지 않으면 짧게 다시 안내.</summary>
        IEnumerator StandOnPad(int i)
        {
            SetPad(i, padOn);
            for (int k = 0; k < 3; k++) SetPanel(k, false);
            if (resultLights.Length > i && resultLights[i]) resultLights[i].enabled = true;   // 다음 표지판만 은은하게
            if (i > 0) { sound.PlayOneShot(ProceduralSfx.Ding(), 0.3f); DialogueManager.Play("pad_next"); }
            float hint = Time.time + 9f;
            while (!rig.head || !OnPad(i, rig.head.position) || Time.timeScale == 0)
            {
                if (Time.time > hint && !Talking) { DialogueManager.Play("pad_hint"); hint = Time.time + 12f; }
                yield return null;
            }
            DialogueManager.StopAll();
            MuseumSession.SetRecord($"Final.pad{i + 1}_at", (Time.time - _start).ToString("F1"));
        }

        static bool Talking => DialogueManager.Instance && DialogueManager.Instance.IsPlaying;

        bool HandsUp()
        {
            if (!rig.head || !rig.leftHand || !rig.rightHand) return false;
            float y = rig.head.position.y - .05f;
            return rig.leftHand.position.y > y && rig.rightHand.position.y > y;
        }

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
