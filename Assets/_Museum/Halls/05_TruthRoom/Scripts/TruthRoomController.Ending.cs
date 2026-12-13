using System.Collections;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    public partial class TruthRoomController
    {
        bool _tagged;
        float _start;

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
            PassDock.Ensure(passPrefab ? passPrefab : null);
            if (!MuseumSession.PassIssued && Debug.isDebugBuild) { MuseumSession.IssuePass(); MuseumSession.TagPass(); PassDock.Ensure(passPrefab); }   // 개발용 직접 실행
            FillResults();
            if (nameplate) nameplate.text = "FINAL EXHIBIT";
            if (monitor) monitor.text = "THE FINAL EXHIBIT\n<size=60%>마지막 전시물 — 활성화 대기</size>";
            if (markGlow && markOff) markGlow.sharedMaterial = markOff;
            if (handScanner) { handScanner.Arm(false); handScanner.Scanned += () => { }; }
            if (passScanner) { passScanner.Arm(false); passScanner.Tagged += () => _tagged = true; }

            // SCENE 01 — 입장: 결과는 이미 켜져 있다 (읽는 것은 선택)
            yield return new WaitForSeconds(0.8f);
            yield return SayAndWait("final_enter", 12f);
            // SCENE 02 — 표시된 위치(유리관 안)
            if (markGlow && markOn) markGlow.sharedMaterial = markOn;
            if (monitor) monitor.text = "THE FINAL EXHIBIT\n<size=60%>표시된 위치로 이동해 주십시오</size>";
            DialogueManager.Play("final_position");
            while (!rig.head || !AtMark(rig.head.position) || Time.timeScale == 0) yield return null;
            _start = Time.time;
            MuseumSession.SetRecord("Final.at_mark", Time.realtimeSinceStartup.ToString("F1"));
            var subtitles = DialogueManager.Instance ? DialogueManager.Instance.subtitle : null;
            if (subtitles) { subtitles.distance = .55f; subtitles.drop = .21f; subtitles.transform.localScale *= .4f; }

            // SCENE 03 — 손 스캔 → 마네킹 동기화 (설명하지 않는다 — 스스로 발견)
            bool scanned = false;
            if (handScanner) { handScanner.Scanned += () => scanned = true; handScanner.Arm(true); }
            else scanned = true;
            if (monitor) monitor.text = "THE FINAL EXHIBIT\n<size=60%>손을 표시된 위치에 올려 주십시오</size>";
            DialogueManager.StopAll();
            DialogueManager.Play("final_hand");
            while (!scanned) yield return null;
            DialogueManager.StopAll();
            if (sync) sync.Begin();
            sound.PlayOneShot(ProceduralSfx.Rumble(1.2f), 0.35f);
            if (monitor) monitor.text = "THE FINAL EXHIBIT\n<size=60%>SYNCHRONIZING</size>";
            MuseumSession.SetRecord("Final.sync_started", (Time.time - _start).ToString("F1"));
            float t0 = Time.time;
            while (Time.time - t0 < discoverSeconds && !(sync && sync.MovedDistance > 2.5f && Time.time - t0 > 3f)) yield return null;
            MuseumSession.SetRecord("Final.sync_moved_m", sync ? sync.MovedDistance.ToString("F2") : "");

            // SCENE 04 — 관람 패스 최종 태그
            if (passScanner) passScanner.Arm(true); else _tagged = true;
            if (monitor) monitor.text = "THE FINAL EXHIBIT\n<size=60%>관람 패스를 태그해 주십시오</size>";
            DialogueManager.Play("final_tag");
            while (!_tagged) yield return null;
            DialogueManager.StopAll();
            float tagAt = Time.time;
            if (sync) sync.Freeze();
            rig.SetLocomotionActive(false);   // 가상 이동만 멈춘다 — 머리 추적 · 안전 메뉴는 그대로

            // SCENE 05 — 유리관 봉쇄 · 등록 정보 변경
            sound.PlayOneShot(ProceduralSfx.DoorWhoosh(2.0f));
            for (float t = 0; t < 2.0f; t += Time.deltaTime) { SetClosure(Mathf.SmoothStep(0, 1, t / 2.0f)); yield return null; }
            SetClosure(1);
            sound.PlayOneShot(ProceduralSfx.Knock());
            MuseumSession.MarkPassExhibit();
            string no = MuseumSession.PassNumber;
            if (monitor) monitor.text = $"<size=60%>VISITOR  →  EXHIBIT</size>\nEXHIBIT NO. {no}\n<size=70%>HUMAN REPLICA   ·   REGISTRATION COMPLETE</size>";
            if (nameplate) nameplate.text = $"EXHIBIT NO. {no}";
            spotlight.intensity = 4;
            yield return SayAndWait("final_lock", 9f);
            yield return new WaitForSeconds(0.4f);

            // SCENE 05-B — 진실 공개: 수집한 세 기록은 플레이어 자신에 관한 기록이었다 (실제 기록 수치와 함께)
            yield return Reveal();
            yield return new WaitForSeconds(0.4f);

            // SCENE 06 — 짧은 암전 → 유리관 외부 시점 (실제 XR 카메라는 움직이지 않는다: 고정 화면)
            SceneTransition.FadeToBlack(.45f);
            yield return new WaitForSeconds(.5f);
            if (sync && caseCenter) sync.PlaceAt(caseCenter);
            yield return RenderExterior();
            room.SetActive(false);
            Present(screen);
            sound.PlayOneShot(ProceduralSfx.Clink(), 0.5f);
            SceneTransition.FadeFromBlack(.45f);
            yield return new WaitForSeconds(1.2f);

            // SCENE 07 — 엔딩
            yield return SayAndWait("final_end", 12f);
            yield return new WaitForSeconds(0.8f);
            SceneTransition.FadeToBlack(.55f);
            yield return new WaitForSeconds(.6f);
            MuseumSession.SetRecord("Registration.exhibit", "complete");
            MuseumSession.SetRecord("Registration.ending_seconds", (Time.time - tagAt).ToString("F1"));
            MuseumSession.SetRecord("Final.total_seconds", (Time.time - _start).ToString("F1"));
            MuseumSession.FinishMuseum();
            ShowTitle();
            SceneTransition.FadeFromBlack(.45f);
        }

        IEnumerator Reveal()
        {
            float t0 = Time.time;
            if (revealPanel) revealPanel.SetActive(true);
            Card(-1);
            yield return SayAndWait("reveal_intro", 14f);
            for (int i = 0; i < 3; i++)
            {
                Card(i);
                sound.PlayOneShot(ProceduralSfx.Clink(), 0.35f);
                string id = i == 0 ? "reveal_weight" : i == 1 ? (AbilityCorrected ? "reveal_ability" : "reveal_ability_none") : "reveal_donothing";
                yield return SayAndWait(id, 20f);
            }
            if (revealPanel) revealPanel.SetActive(false);
            MuseumSession.SetRecord("Final.reveal_seconds", (Time.time - t0).ToString("F1"));
        }

        static bool AbilityCorrected => int.TryParse(MuseumSession.Record("Ability.corrected_trials"), out int n) && n > 0;

        /// <summary>진실 공개 카드: -1 = 도입, 0 WEIGHT · 1 ABILITY · 2 DO NOTHING. 실제 기록만 쓴다.</summary>
        void Card(int i)
        {
            if (!revealText) return;
            string dim = Dim;
            if (i < 0)
            {
                if (revealAccent) revealAccent.color = MuseumPalette.Ivory;
                revealText.text = $"<size=70%><color=#{dim}>RECORD OWNER</color></size>\n<b>EXHIBIT NO. {MuseumSession.PassNumber}</b>\n\n수집한 세 개의 기록은\n<b>귀하의 감각 · 능력 · 행동</b>에 관한 기록이었습니다.";
                return;
            }
            var info = MuseumExhibitions.All[i];
            if (revealAccent) revealAccent.color = info.Color;
            string V(string key, string unit = "") { var v = Value(key); return v.StartsWith("측정되지") ? "측정되지 않음" : v + unit; }
            string head = $"<size=70%><color=#{dim}>{info.Number} / {info.code}   ·   THE TRUTH</color></size>\n<b>{info.titleKr}</b>\n\n";
            string body, data;
            if (i == 0)
            {
                body = "상자의 무게는 손을 따라오는 <b>속도</b>로만 만들어졌습니다.\n컨트롤러의 무게는 한 번도 변하지 않았습니다.";
                string gains = "측정되지 않음";
                if (MuseumSession.Records.TryGetValue("Weight.special_products", out var sp) && !string.IsNullOrEmpty(sp))
                    gains = string.Join("   ", sp.Split('|').Select(p => p.Split(':')).Where(f => f.Length >= 3).Select(f => $"{f[0]} {f[2].Replace("gain", "×")}"));
                data = $"상자별 움직임 비율   {gains}\n귀하의 무게 판단   {V("Weight.final_order_light_to_heavy")}";
            }
            else if (i == 1)
            {
                body = AbilityCorrected
                    ? "공을 잡는 동안 가상의 손이 공 쪽으로 옮겨지고\n잡는 순간이 <b>보정</b>되었습니다."
                    : "가상의 손을 옮기는 보정이 준비되어 있었지만\n이번 관람에서는 적용되지 않았습니다.";
                data = $"보정이 적용된 시도   {V("Ability.corrected_trials", "회")} (그중 성공 {V("Ability.corrected_catches", "회")})\n라운드별 성공   기본 {V("Ability.basic")} · 보정 {V("Ability.boost")} · 마지막 {V("Ability.final")}\n귀하의 자기평가   {V("Ability.self_assessment")}";
            }
            else
            {
                body = "눈의 깜빡임 · 질문 · 등 뒤의 소리 · 가까운 물건은\n정해진 시각에 귀하의 행동을 <b>끌어내도록</b> 준비되어 있었습니다.";
                data = $"기다린 시간   {V("DoNothing.duration", "초")} / {V("DoNothing.goal", "초")}\n종료   {V("DoNothing.status")}\n자극 직후 반응   {(MuseumSession.Record("DoNothing.after_stimulus") == "yes" ? "예" : MuseumSession.Record("DoNothing.after_stimulus") == "no" ? "아니오" : "측정되지 않음")}";
            }
            revealText.text = head + body + $"\n\n<size=75%><color=#{dim}>귀하의 기록</color>\n{data}</size>";
        }

        static IEnumerator SayAndWait(string id, float timeout)
        {
            bool done = false; if (!DialogueManager.Play(id, () => done = true)) done = true;
            float t = 0; while (!done && t < timeout) { t += Time.deltaTime; yield return null; }
        }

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
            spotlight.intensity = Mathf.Lerp(.6f, 2.8f, amount);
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

        // ───────────── 세 가지 체험 결과 (실제 기록만) ─────────────
        void FillResults()
        {
            if (resultPanels == null || resultPanels.Length < 3) return;
            string Row(string label, string key) => $"<color=#{Dim}>{label}</color>\n{Value(key)}\n";
            // WEIGHT
            var w = "<size=120%><b>01 / WEIGHT</b></size>\n<size=80%>무게를 팝니다</size>\n\n";
            if (MuseumSession.Records.TryGetValue("Weight.special_products", out var sp) && !string.IsNullOrEmpty(sp))
            {
                w += $"<color=#{Dim}>상자별 움직임 비율 (가상 상자 ÷ 실제 손)</color>\n";
                foreach (var p in sp.Split('|'))
                {
                    var f = p.Split(':');
                    if (f.Length >= 3) w += $"{f[0]}   {f[2].Replace("gain", "×")}" + (f.Length >= 5 ? $"   <size=80%>손 {f[3].Replace("hand", "")} · 상자 {f[4].Replace("obj", "")}</size>" : "") + "\n";
                }
                w += "\n";
            }
            else w += Row("상자별 움직임 비율", "Weight.special_products");
            w += Row("무게 판단 (가벼움 → 무거움)", "Weight.final_order_light_to_heavy");
            w += $"<color=#{Dim}>사실</color>\n현실에서 컨트롤러의 무게는 한 번도 변하지 않았습니다.\n\n";
            w += "<b>귀하가 느낀 무게는 어디에서 비롯되었습니까?</b>";
            resultPanels[0].text = w;
            // ABILITY
            var a = "<size=120%><b>02 / ABILITY</b></size>\n<size=80%>내 손이 미리 알고 있었다</size>\n\n";
            a += $"<color=#{Dim}>라운드별 성공</color>\n기본 {Value("Ability.basic")}   ·   보정 {Value("Ability.boost")}   ·   마지막 {Value("Ability.final")}\n\n";
            a += $"<color=#{Dim}>보정 적용</color>\n{Value("Ability.corrected_trials")}회 (그중 성공 {Value("Ability.corrected_catches")}회)\n공간 보정 평균 {Value("Ability.correction_mean_cm")} cm · 시간 보정 이른 {Value("Ability.early_assists")} / 늦은 {Value("Ability.late_assists")}\n\n";
            a += Row("자기평가 — 실력이 향상되었다고 느꼈습니까?", "Ability.self_assessment");
            a += "\n<b>어디까지가 귀하의 능력이었습니까?</b>";
            resultPanels[1].text = a;
            // DO NOTHING
            var d = "<size=120%><b>03 / DO NOTHING</b></size>\n<size=80%>잠시만 기다려 주십시오</size>\n\n";
            string status = Value("DoNothing.status");
            d += $"<color=#{Dim}>응시 지속 시간</color>\n{Value("DoNothing.duration")} 초 / {Value("DoNothing.goal")} 초\n\n";
            d += $"<color=#{Dim}>60초 완료</color>\n{(status == "관찰 완료" ? "예" : status.StartsWith("측정") ? status : "아니오")}\n\n";
            d += Row("종료 사유", "DoNothing.status");
            d += Row("기록된 행동", "DoNothing.end_detail");
            d += "\n<b>귀하는 자신의 행동을 스스로 결정했다고 생각하십니까?</b>";
            resultPanels[2].text = d;
        }

        static string Dim => ColorUtility.ToHtmlStringRGB(Color.Lerp(MuseumPalette.Ivory, MuseumPalette.Charcoal, 0.45f));
    }
}
