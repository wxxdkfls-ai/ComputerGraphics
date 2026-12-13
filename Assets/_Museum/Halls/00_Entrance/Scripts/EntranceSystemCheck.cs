using System;
using System.Collections;
using System.Collections.Generic;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace MuseumOfLies.Entrance
{
    /// <summary>
    /// 시작 대기(STANDBY) → SYSTEM CHECK 조작 환경 확인(트리거 · 그립 · 왼쪽 스틱 이동 · 오른쪽 스틱 회전) → 준비 완료(READY) → 본 콘텐츠.
    /// 앱을 켜도 오프닝 음성·자막·타이머가 돌지 않는다 — 착용한 사용자가 직접 시작 버튼을 눌러야 진행된다.
    /// 각 단계에서는 그 단계에 필요한 입력만 켠다 (대기 화면: UI 선택만). HMD·컨트롤러 추적은 건드리지 않는다.
    /// 정면 재설정: 사용자가 누를 때만 안내 화면(과 확인용 장치)을 지금 바라보는 방향 앞에 다시 놓는다 — 머리를 따라다니지 않는다.
    /// </summary>
    public class EntranceSystemCheck : MonoBehaviour
    {
        public enum State { Standby, Tutorial, Ready, Main }
        public enum Step { None, Trigger, Grip, Move, Turn }

        public XRRig rig;
        [Tooltip("안내 화면·확인 장치 전체의 기준점 (사용자 발밑, 정면 = +Z)")]
        public Transform root;

        [Header("Panel")]
        public TMP_Text eyebrow;
        public TMP_Text title;
        public TMP_Text subtitle;
        public TMP_Text body;
        public TMP_Text hint;
        public TMP_Text steps;
        public TMP_Text status;
        public MuseumButton primary;
        public MuseumButton recenter;
        public MuseumButton skip;

        [Header("Check devices")]
        public GameObject device;               // STEP 01 — 트리거로 누르는 장치 버튼
        public MuseumButton deviceButton;
        [Tooltip("시작 대기 화면: 조작 방법 / 설정(안전 메뉴의 체험 설정)")]
        public MuseumButton howTo, settings;
        bool _howToPressed;
        public GameObject table;                // STEP 02 — 큐브 · 놓을 자리
        public XRGrabInteractable cube;
        public Transform cubeHome, cubeTarget;
        public Renderer targetMark;
        public GameObject moveTarget;           // STEP 03 — 바닥 목표 지점
        public GameObject turnMarker;           // STEP 04 — 돌아볼 방향 표지
        public Transform controllerDiagram;     // 컨트롤러 모형 (사용할 버튼만 강조)
        public TMP_Text controllerLabel;
        public Material diagramBase, diagramHighlight, markOn;

        [Header("Tuning")]
        public float moveReach = 0.4f;
        public float placeReach = 0.1f;
        public float turnFacing = 35f;

        public State Current { get; private set; } = State.Standby;
        public Step CurrentStep { get; private set; }
        public bool Skipped { get; private set; }

        Action _onMain;
        bool _primaryPressed, _skipPressed, _devicePressed, _placed;
        float _startedAt;
        DynamicMoveProvider _move; SnapTurnProvider _snap; ContinuousTurnProvider _cont;
        bool _moveWas, _snapWas, _contWas, _inputSaved;
        Vector3 _diagramScale;
        readonly Dictionary<string, Renderer> _parts = new Dictionary<string, Renderer>();
        AudioSource _beep;
        bool _presence, _presenceKnown;
        Material _markOff;
        Rigidbody _cubeBody;

        void Awake()
        {
            if (primary) primary.Button.onClick.AddListener(() => _primaryPressed = true);
            if (recenter) recenter.Button.onClick.AddListener(Recenter);
            if (skip) skip.Button.onClick.AddListener(() => _skipPressed = true);
            if (deviceButton) deviceButton.Button.onClick.AddListener(() => _devicePressed = true);
            if (howTo) howTo.Button.onClick.AddListener(() => _howToPressed = true);
            if (settings) settings.Button.onClick.AddListener(() => { var m = FindFirstObjectByType<MuseumSafetyMenu>(); if (m) m.Toggle(); });
            if (cube)
            {
                _cubeBody = cube.GetComponent<Rigidbody>();
                cube.selectExited.AddListener(_ => CheckPlaced());
            }
            if (targetMark) _markOff = targetMark.sharedMaterial;
            if (controllerDiagram)
            {
                _diagramScale = controllerDiagram.localScale;
                foreach (var r in controllerDiagram.GetComponentsInChildren<Renderer>(true)) _parts[r.name] = r;
            }
            _beep = gameObject.AddComponent<AudioSource>(); _beep.playOnAwake = false; _beep.spatialBlend = 0f;
        }

        /// <summary>대기 화면부터 시작한다. 본 콘텐츠 시작 버튼을 누르면 onMain이 한 번만 불린다.</summary>
        public void Run(Action onMain)
        {
            _onMain = onMain;
            if (rig == null) rig = FindFirstObjectByType<XRRig>();

            rig.TutorialActive = true;
            rig.ApplyMovementSettings();
            CacheProviders();
            SetInput(false, false);
            ShowOnly(null);
            Anchor();
            StartCoroutine(Flow());
        }

        void OnDestroy() { if (Current != State.Main) RestoreInput(); }

        // ───────────── 흐름 ─────────────
        IEnumerator Flow()
        {
            // STANDBY — 음성·자막·기록 타이머 없음
            Current = State.Standby;
            Page("M.O.L.   /   SYSTEM STANDBY", "THE MUSEUM OF LIES", "거짓말하는 박물관",
                "헤드셋을 편안하게 착용해 주십시오.\n준비가 완료되면 시작 버튼을 눌러 주십시오.",
                "컨트롤러를 버튼 쪽으로 향하고, 검지 손가락의 트리거를 당기면 선택됩니다.", "");
            Buttons("시작하기", showSkip: false);
            ShowStandbyExtras(true);
            Diagram(null, null);
            _primaryPressed = false; _howToPressed = false;
            bool showingHowTo = false;
            while (!_primaryPressed)
            {
                WatchPresence();
                if (_howToPressed)
                {
                    _howToPressed = false; showingHowTo = !showingHowTo;
                    if (showingHowTo)
                    {
                        Page("M.O.L.   /   CONTROLS", "조작 방법", "",
                            "트리거(검지) — 버튼 선택\n그립(중지) — 물체 집기 · 놓기\n왼쪽 스틱 — 이동      오른쪽 스틱 — 방향 회전",
                            "왼쪽 메뉴 버튼 — 도움말 · 체험 설정 · 안전 종료 (언제든 사용 가능)", "");
                        howTo.SetText("돌아가기", "");
                        Diagram("Trigger", "트리거 · 선택");
                    }
                    else
                    {
                        Page("M.O.L.   /   SYSTEM STANDBY", "THE MUSEUM OF LIES", "거짓말하는 박물관",
                            "헤드셋을 편안하게 착용해 주십시오.\n준비가 완료되면 시작 버튼을 눌러 주십시오.",
                            "컨트롤러를 버튼 쪽으로 향하고, 검지 손가락의 트리거를 당기면 선택됩니다.", "");
                        howTo.SetText("조작 방법", "");
                        Diagram(null, null);
                    }
                }
                yield return null;
            }
            _primaryPressed = false;
            primary.gameObject.SetActive(false);      // 중복 입력 방지
            ShowStandbyExtras(false);
            Diagram(null, null);

            // SYSTEM CHECK
            Current = State.Tutorial; _startedAt = Time.time;
            MuseumSession.SetRecord("Registration.system_check", "started");
            Page("SYSTEM CHECK", "조작 환경 확인", "", "기본적인 조작 환경을 확인하겠습니다.", "", StepsText(0));
            Buttons(null, showSkip: true);
            yield return Say("syscheck_intro");

            Step[] order = { Step.Trigger, Step.Grip, Step.Move, Step.Turn };
            for (int i = 0; i < order.Length && !_skipPressed; i++)
            {
                yield return RunStep(order[i], i);
                if (_skipPressed) break;
                status.text = "정상적인 입력이 확인되었습니다.";
                Beep(); DialogueManager.StopAll();
                MuseumSession.SetRecord("Registration.system_check_" + order[i].ToString().ToLowerInvariant(), Seconds(Time.time - _startedAt));
                yield return Say(i < order.Length - 1 ? "syscheck_ok" : "syscheck_ok_last");
            }
            CurrentStep = Step.None;
            SetInput(false, false);
            ShowOnly(null);
            Diagram(null, null);

            if (_skipPressed)
            {
                Skipped = true; DialogueManager.StopAll();
                MuseumSession.SetRecord("Registration.system_check", "skipped");
            }
            else
            {
                MuseumSession.SetRecord("Registration.system_check", "complete");
                // 정면 재설정 안내 (마지막 회전 확인과 이어진다)
                Anchor();
                Page("SYSTEM CHECK", "정면 재설정", "", "안내 화면이 보이지 않을 때에는 정면 재설정 버튼을 눌러 주십시오.\n화면이 지금 바라보는 방향 앞에 다시 놓입니다.", "", StepsText(4));
                Buttons(null, showSkip: false);
                recenter.SetStyle(MuseumButton.Style.Primary);
                yield return Say("syscheck_recenter");
                recenter.SetStyle(MuseumButton.Style.Secondary);
            }
            MuseumSession.SetRecord("Registration.system_check_seconds", Seconds(Time.time - _startedAt));

            // READY
            Current = State.Ready;
            Anchor();
            Page("SYSTEM CHECK  ·  COMPLETE", "준비 완료", "",
                "조작 환경 확인이 끝났습니다.\n준비가 되면 관람 시작 버튼을 눌러 주십시오.",
                "버튼을 누르면 화면이 잠시 어두워진 뒤 중앙 홀에서 M.O.L.의 안내가 시작됩니다.", "");
            Buttons("관람 시작", showSkip: false);
            if (!Skipped) DialogueManager.Play("syscheck_ready");
            _primaryPressed = false;
            while (!_primaryPressed) yield return null;
            _primaryPressed = false;
            primary.gameObject.SetActive(false);
            DialogueManager.StopAll();

            // 본 콘텐츠 — 사용자가 선택한 시선 방향을 유지
            Current = State.Main;
            SceneTransition.FadeToBlack(0.8f);
            yield return new WaitForSeconds(0.9f);
            if (root) root.gameObject.SetActive(false);

            RestoreInput();
            rig.TutorialActive = false;
            rig.ApplyMovementSettings();
            var cb = _onMain; _onMain = null;
            cb?.Invoke();
        }

        IEnumerator RunStep(Step s, int index)
        {
            CurrentStep = s;
            Anchor();
            status.text = "";
            switch (s)
            {
                case Step.Trigger:
                    Page("SYSTEM CHECK  ·  01", "버튼 선택", "", "표시된 버튼을 이용해 장치를 작동시켜 주십시오.",
                        "컨트롤러를 장치의 버튼에 향하고, 검지 손가락의 트리거를 당겨 주십시오.", StepsText(index));
                    Diagram("Trigger", "TRIGGER  ·  트리거 (검지)");
                    SetInput(false, false); ShowOnly(device);
                    _devicePressed = false;
                    DialogueManager.Play("syscheck_trigger");
                    while (!_devicePressed && !_skipPressed) yield return null;
                    break;

                case Step.Grip:
                    Page("SYSTEM CHECK  ·  02", "물체 잡기 · 놓기", "", "그립 버튼을 누른 채로 큐브를 잡아, 표시된 자리에 놓아 주십시오.",
                        "그립은 컨트롤러를 쥐었을 때 가운데 손가락이 닿는 버튼입니다. 손을 펴면 놓입니다.", StepsText(index));
                    Diagram("Bumper", "GRIP  ·  그립 (가운데 손가락)");
                    SetInput(false, false); ShowOnly(table);
                    ResetCube(); _placed = false;
                    DialogueManager.Play("syscheck_grip");
                    while (!_placed && !_skipPressed)
                    {
                        if (cube && !cube.isSelected && cube.transform.position.y < root.position.y + 0.3f) ResetCube();   // 바닥에 떨어지면 제자리로
                        yield return null;
                    }
                    break;

                case Step.Move:
                    Page("SYSTEM CHECK  ·  03", "이동", "", "왼쪽 조이스틱을 기울여 바닥에 표시된 지점까지 이동해 주십시오.",
                        "조이스틱을 앞으로 밀면 바라보는 방향으로 이동합니다. 손을 떼면 멈춥니다.", StepsText(index));
                    Diagram("ThumbStick", "LEFT STICK  ·  왼쪽 조이스틱", left: true);
                    SetInput(true, false); ShowOnly(moveTarget);
                    DialogueManager.Play("syscheck_move");
                    {
                        var originStart = rig.origin.position;
                        while (!_skipPressed)
                        {
                            var d = Flat(rig.head.position - moveTarget.transform.position);
                            bool usedStick = Flat(rig.origin.position - originStart) > 0.4f;   // 실제 조이스틱 이동 (걸어서만 간 경우 제외)
                            if (d < moveReach && usedStick) break;
                            yield return null;
                        }
                    }
                    break;

                case Step.Turn:
                    Page("SYSTEM CHECK  ·  04", "방향 전환", "", "오른쪽 조이스틱을 오른쪽으로 밀어, 표시된 방향으로 몸을 돌려 주십시오.",
                        "조이스틱을 한 번 밀 때마다 일정한 각도만큼 돌아갑니다.", StepsText(index));
                    Diagram("ThumbStick", "RIGHT STICK  ·  오른쪽 조이스틱");
                    SetInput(false, true); ShowOnly(turnMarker);
                    DialogueManager.Play("syscheck_turn");
                    {
                        float yaw0 = rig.origin.eulerAngles.y;
                        while (!_skipPressed)
                        {
                            bool turned = Mathf.Abs(Mathf.DeltaAngle(yaw0, rig.origin.eulerAngles.y)) > 20f;   // 스틱 회전이 실제로 일어났는가
                            var to = turnMarker.transform.position - rig.head.position;
                            bool facing = Vector3.Angle(Vector3.ProjectOnPlane(rig.head.forward, Vector3.up), Vector3.ProjectOnPlane(to, Vector3.up)) < turnFacing;
                            if (turned && facing) break;
                            yield return null;
                        }
                    }
                    break;
            }
            SetInput(false, false);
        }

        // ───────────── 정면 재설정 ─────────────
        /// <summary>사용자가 누를 때(와 단계가 바뀔 때)만 기준점을 현재 머리 위치·방향으로 옮긴다. 카메라는 움직이지 않는다.</summary>
        public void Recenter()
        {
            Anchor();
            MuseumSession.SetRecord("Registration.recenter_count", (int.TryParse(MuseumSession.Record("Registration.recenter_count"), out var n) ? n + 1 : 1).ToString());
        }

        void Anchor()
        {
            if (!root || rig == null || !rig.head) return;
            var f = Vector3.ProjectOnPlane(rig.head.forward, Vector3.up);
            if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(rig.head.up, Vector3.up);
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            var p = rig.head.position; p.y = rig.origin ? rig.origin.position.y : 0f;
            root.SetPositionAndRotation(p, Quaternion.LookRotation(f.normalized, Vector3.up));
            FitToRoom(f.normalized);
            if (CurrentStep == Step.Grip) ResetCube();
        }

        /// <summary>작은 방에서 정면 벽이 가까우면 안내 화면(과 컨트롤러 모형)을 벽 앞으로 당긴다 — 벽 뒤에 묻히지 않게.</summary>
        void FitToRoom(Vector3 forward)
        {
            var panel = eyebrow ? eyebrow.canvas.transform : null;
            var diagram = controllerDiagram ? controllerDiagram.parent : null;
            if (_panelZ < 0f) { _panelZ = panel ? panel.localPosition.z : 1.6f; _diagramZ = diagram ? diagram.localPosition.z : 1.5f; }
            float limit = _panelZ;
            foreach (var h in Physics.RaycastAll(rig.head.position, forward, _panelZ + 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(root) || (rig.origin && h.collider.transform.IsChildOf(rig.origin))) continue;
                if (h.collider.GetComponentInParent<Rigidbody>()) continue;
                limit = Mathf.Min(limit, h.distance - 0.15f);
            }
            float z = Mathf.Clamp(limit, 0.9f, _panelZ);
            if (panel) { var lp = panel.localPosition; lp.z = z; panel.localPosition = lp; }
            if (diagram) { var lp = diagram.localPosition; lp.z = z - (_panelZ - _diagramZ); diagram.localPosition = lp; }
        }
        float _panelZ = -1f, _diagramZ;

        /// <summary>헤드셋을 쓰는 순간(근접 센서) 한 번 정면에 다시 놓는다 — 운영자가 앱을 켠 뒤 건네는 경우.</summary>
        void WatchPresence()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.isValid || !head.TryGetFeatureValue(CommonUsages.userPresence, out bool on)) return;
            if (_presenceKnown && on && !_presence) StartCoroutine(AnchorSoon());
            _presence = on; _presenceKnown = true;
        }
        IEnumerator AnchorSoon() { yield return new WaitForSeconds(0.5f); if (Current == State.Standby) Anchor(); }
        void OnApplicationFocus(bool focus) { if (focus && Current == State.Standby && root) StartCoroutine(AnchorSoon()); }




        // ───────────── 입력 제한 ─────────────
        void CacheProviders()
        {
            if (rig == null || !rig.origin || _inputSaved) return;
            _move = rig.origin.GetComponentInChildren<DynamicMoveProvider>(true);
            _snap = rig.origin.GetComponentInChildren<SnapTurnProvider>(true);
            _cont = rig.origin.GetComponentInChildren<ContinuousTurnProvider>(true);
            _moveWas = _move && _move.enabled; _snapWas = _snap && _snap.enabled; _contWas = _cont && _cont.enabled;
            _inputSaved = true;
        }

        /// <summary>이 단계에서 허용하는 이동·회전만 켠다. 조작 연습 중에는 순간이동을 끈다.</summary>
        void SetInput(bool move, bool turn)
        {
            if (_move) _move.enabled = move;
            if (_snap) _snap.enabled = turn;
            if (_cont) _cont.enabled = false;
        }

        void RestoreInput()
        {
            if (!_inputSaved) return;
            if (_move) _move.enabled = _moveWas;
            if (_snap) _snap.enabled = _snapWas;
            if (_cont) _cont.enabled = _contWas;
        }

        // ───────────── 표시 ─────────────
        void Page(string eb, string t, string sub, string b, string h, string st)
        {
            if (eyebrow) eyebrow.text = eb;
            if (title) title.text = t;
            if (subtitle) { subtitle.text = sub; subtitle.gameObject.SetActive(!string.IsNullOrEmpty(sub)); }
            if (body) body.text = b;
            if (hint) hint.text = h;
            if (steps) steps.text = st;
            if (status) status.text = "";
        }

        void Buttons(string primaryLabel, bool showSkip)
        {
            if (primary)
            {
                primary.gameObject.SetActive(primaryLabel != null);
                if (primaryLabel != null) { primary.SetText(primaryLabel, "→"); primary.SetStyle(MuseumButton.Style.Primary); }
            }
            if (skip) skip.gameObject.SetActive(showSkip);
            if (recenter) recenter.gameObject.SetActive(true);
        }

        void ShowStandbyExtras(bool on)
        {
            if (howTo) howTo.gameObject.SetActive(on);
            if (settings) settings.gameObject.SetActive(on);
        }

        static string StepsText(int current)
        {
            string[] names = { "01  버튼 선택", "02  잡기 · 놓기", "03  이동", "04  방향 전환" };
            var s = "";
            for (int i = 0; i < names.Length; i++)
            {
                string mark = i < current ? "■" : i == current ? "▶" : "□";
                s += (i == current ? "<b>" : "") + mark + "  " + names[i] + (i == current ? "</b>" : "") + (i < names.Length - 1 ? "\n" : "");
            }
            return s;
        }

        void ShowOnly(GameObject g)
        {
            foreach (var o in new[] { device, table, moveTarget, turnMarker })
                if (o) o.SetActive(o == g);
        }

        void Diagram(string part, string label, bool left = false)
        {
            if (!controllerDiagram) return;
            (controllerDiagram.parent ? controllerDiagram.parent : controllerDiagram).gameObject.SetActive(part != null);
            if (part == null) { if (controllerLabel) controllerLabel.text = ""; return; }
            var sc = _diagramScale; sc.x = Mathf.Abs(sc.x) * (left ? -1f : 1f);   // 왼손 = 거울상
            controllerDiagram.localScale = sc;
            foreach (var kv in _parts)
                kv.Value.sharedMaterial = kv.Key == part ? diagramHighlight : diagramBase;
            if (controllerLabel) controllerLabel.text = label;
        }

        void ResetCube()
        {
            if (!cube || !cubeHome) return;
            if (_cubeBody) { _cubeBody.linearVelocity = Vector3.zero; _cubeBody.angularVelocity = Vector3.zero; }
            cube.transform.SetPositionAndRotation(cubeHome.position, cubeHome.rotation);
            if (targetMark && _markOff) targetMark.sharedMaterial = _markOff;
        }

        void CheckPlaced()
        {
            if (CurrentStep != Step.Grip || !cube || !cubeTarget) return;
            if (Vector3.Distance(cube.transform.position, cubeTarget.position) > placeReach) return;
            if (_cubeBody) { _cubeBody.linearVelocity = Vector3.zero; _cubeBody.angularVelocity = Vector3.zero; }
            cube.transform.SetPositionAndRotation(cubeTarget.position, cubeTarget.rotation);
            if (targetMark && markOn) targetMark.sharedMaterial = markOn;
            _placed = true;
        }

        /// <summary>에디터 검증용: 큐브를 놓을 자리에 내려놓은 것으로 처리.</summary>
        public void TestPlaceCube() { if (cube && cubeTarget) { cube.transform.position = cubeTarget.position; CheckPlaced(); } }
        public void TestPressDevice() => _devicePressed = true;
        public void TestPrimary() => _primaryPressed = true;
        public void TestSkip() => _skipPressed = true;

        static IEnumerator Say(string id, float timeout = 30f)
        {
            bool done = false; if (!DialogueManager.Play(id, () => done = true)) done = true;
            float t = 0f; while (!done && t < timeout) { t += Time.deltaTime; yield return null; }
        }

        void Beep() { if (_beep) _beep.PlayOneShot(ProceduralSfx.Ding(), 0.35f); }
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
        static string Seconds(float s) => s.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
    }
}
