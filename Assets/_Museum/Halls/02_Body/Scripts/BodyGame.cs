#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Body
{
    public class BodyGame : MonoBehaviour
    {
        public enum Mode { Visitor, Research }
        public enum Stage { Intro, Tutorial, Basic, PracticeThird, ThreeHands, PracticeFourth, FourHands, Retest, Survey, Record, Done }
        [Serializable] public class StageRecord {
            public string stage;public float seconds;public int correct,errors,drops,leftUses,rightUses;public bool complete;
        }
        public BodyConfig config;
        public Mode mode;
        public XRRig rig;
        public BodyExtraHand third,fourth;
        public BodyHoldSwitch switchA,switchB;
        public BodyCube[] cubePrefabs=new BodyCube[4];
        public Transform spawnPoint;
        public Transform[] slots=new Transform[4];
        public Renderer[] slotLamps=new Renderer[4];
        public Material lampOff,lampOn;
        public PhysicalButton[] colorButtons=new PhysicalButton[4];
        public PhysicalButton spawnButton,continueButton,resetHandsButton,hintButton,recycleButton;
        public XRGrabInteractable frameHandle;   // (이전 방식 — 미사용)
        [Tooltip("HAND 01 / HAND 02 — 기존 가상 손 (고정 시 컨트롤러 추적에서 분리)")]
        public MuseumOfLies.Ability.VirtualHand baseLeftHand, baseRightHand;
        public BodyBaseHand LeftBase {get;private set;}
        public BodyBaseHand RightBase {get;private set;}
        public IEnumerable<BodyCube> LiveCubes=>cubes;
        public IEnumerable<PhysicalButton> PressableButtons{get{foreach(var b in colorButtons)yield return b;yield return spawnButton;yield return continueButton;yield return recycleButton;yield return resetHandsButton;yield return hintButton;}}
        [Tooltip("작업대 — HAND 04 이동·고정 좌표의 기준 (로컬 X = 좌우, 로컬 Z = 앞뒤)")]
        public Transform workbench;
        public TMP_Text stageText,missionText,sequenceText,registrationText,switchText,spawnerText;
        public ExhibitionIntroPanel intro;
        public ChoicePanel survey;
        public ResultPanel result;
        public RecordCard recordCard;
        public GameObject paper;
        public RecordModuleIssuer issuer;
        public AudioSource audioSource;
        public float poseSampleInterval=0.2f;
        public float Elapsed=>elapsed;
        public Stage CurrentStage {get;private set;}
        public bool IsRetest=>CurrentStage==Stage.Retest;
        public bool TrackingReady {get;private set;}=true;
        public IReadOnlyList<StageRecord> Records=>records;
        public int PlacementCount=>placed;
        public int[] TargetSequence=>target;
        public bool NeedsAssembly=>CurrentStage==Stage.Tutorial || CurrentStage==Stage.Basic || CurrentStage==Stage.ThreeHands || CurrentStage==Stage.FourHands || CurrentStage==Stage.Retest;
        // 세 손: HAND 01이 전원 유지 장치(A)에 고정 · 네 손: 여기에 HAND 02가 조립 장치(B)에 고정
        bool LeftLocked=>LeftBase!=null && LeftBase.State==BodyBaseHand.HandState.Locked && switchA.HeldBy==1;
        bool RightLocked=>RightBase!=null && RightBase.State==BodyBaseHand.HandState.Locked && switchB.HeldBy==2;
        // 세 손: 기존 두 손은 자유 (HAND 03은 버튼, 오른손은 조립) · 네 손: 기존 두 손이 각각 장치에 고정되어 있어야 조립 장치가 켜진다
        public bool Powered=>CurrentStage==Stage.FourHands?LeftLocked && RightLocked:true;
        /// <summary>작업대 로컬 (x,z) → 월드 (작업대 윗면 + height)</summary>
        public Vector3 WorkPoint(Vector2 xz,float height)
        {
            float surface=config.workspaceMin.y;
            if(!workbench)return new Vector3(xz.x,surface+height,xz.y);
            float ly=workbench.InverseTransformPoint(new Vector3(0,surface,0)).y;
            return workbench.TransformPoint(new Vector3(xz.x,ly+height,xz.y));
        }
        readonly List<BodyCube> cubes=new List<BodyCube>();
        readonly List<StageRecord> records=new List<StageRecord>();
        readonly string[] colors={"RED ●","YELLOW ▲","GREEN ■","BLUE ◆"};
        int[] target={0,1,2,3};
        int selected,placed,practiceTrial,removedInputs,removedInputs3,removedInputs4,hints,maxHands=2;
        float elapsed,stageSeconds,holdSeconds,sampleAt,exitHold,hintUntil;
        StageRecord current;
        bool finished,trackingWasValid=true,practiceReady;
        string adaptation="미응답",agency="미응답",ownership="미응답",ownership3="미응답",ownership4="미응답",ownershipBase="미지급";
        bool hand4Confirmed, hand3Confirmed, extraRepeatSaid, extraStruggleSaid, awaitContinue;
        int practiceColor;bool practice4Placed;   // 세 손 연습: HAND 03으로 눌러야 하는 색 버튼
        float lockLeftAt=-1,lockRightAt=-1,unlockAt=-1;   // 상황 반응 대사 — 실제 행동이 감지된 경우에만, 한 번씩
        // 오른쪽 스틱 스냅 회전 — HAND 04 조작 모드 동안만 정지, 그 외(해제·회수·종료·씬 전환)에는 원래 상태로 복원
        UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider[] turns;bool[] turnsWereEnabled;bool turnSuppressed;
        ExperimentLogger log;
        InputAction exit;
        AudioClip confirmClip,errorClip;
        void Start()
        {
            MuseumSession.EnsureStarted();
            if(MuseumSession.CurrentHall!="Body")MuseumSession.EnterExhibition("Body");
            log=new ExperimentLogger("Body",MuseumSession.ValidationMode?"editor_validation":mode==Mode.Research && config.researchAutomaticHands?"research_auto":"direct_control");
            log.Log(0,0,"arrival","visitor="+MuseumSession.VisitorId+";snap="+config.snapRadius+";mapping=HAND01_lockA_HAND02_lockB_HAND03_head_LTrigger_HAND04_RController_offset_grip");
            if(!workbench){var d=GameObject.Find("BODY UNIT 01 Workstation");if(d)workbench=d.transform;}
            third.game=fourth.game=this;third.Initialize();fourth.Initialize();
            LeftBase=new BodyBaseHand(1,baseLeftHand,rig.leftHand);RightBase=new BodyBaseHand(2,baseRightHand,rig.rightHand);
            for(int i=0;i<4;i++){int c=i;colorButtons[i].Pressed+=()=>Select(c);}
            spawnButton.Pressed+=()=>SpawnSelected();continueButton.Pressed+=Continue;
            resetHandsButton.Pressed+=ResetHands;hintButton.Pressed+=Hint;recycleButton.Pressed+=RecycleCubes;
            intro.primaryButton.Button.onClick.AddListener(Begin);
            result.primaryButton.Button.onClick.AddListener(FinishVisit);
            result.secondaryButton.Button.onClick.AddListener(Retry);
            exit=new InputAction("BodyExit",InputActionType.Button);exit.AddBinding("<XRController>{LeftHand}/secondaryButton");exit.AddBinding("<XRController>{RightHand}/secondaryButton");exit.Enable();
            confirmClip=ProceduralSfx.Ding();errorClip=ProceduralSfx.ResetTone();
            foreach(var h in new[]{rig.leftHand,rig.rightHand}) foreach(var tr in h.GetComponentsInChildren<Transform>(true))
                if(tr.name.Contains("Controller Visual"))foreach(var renderer in tr.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
            if(paper)paper.SetActive(false);result.Show(false);survey.Hide();
            intro.Apply(MuseumExhibitions.Body,"1. 그립으로 큐브를 잡고 표시된 순서대로 쌓으세요.\n2. 세 번째 손 — 버튼 줄 가운데에 지급됩니다. 작업대를 편하게 바라본 뒤 고개를 조금 돌려 움직이고, 왼쪽 트리거로 버튼을 누릅니다. (기준 다시 잡기: 왼쪽 스틱 누르기)\n3. 네 번째 손 — 기존 왼손·오른손을 각각 노란·초록 스위치에 고정하면 큐브 트레이 위에 지급되고, 오른쪽 컨트롤러의 움직임을 따라 그립으로 큐브를 집습니다.\nB/Y 2초 종료.");
            CurrentStage=Stage.Intro;SetButtons(false);continueButton.SetInteractable(false);
            DialogueManager.Play("body_intro");Refresh();
        }
        public void Begin()
        {
            if(CurrentStage!=Stage.Intro)return;
            intro.Show(false);DialogueManager.StopAll();if(DialogueManager.Instance)DialogueManager.Instance.skipInputEnabled=false;
            StartCoroutine(SpecCheckThenTutorial());   // [서사 수정안 03] STEP 1 신체 확인 → 기존 튜토리얼
        }
        IEnumerator SpecCheckThenTutorial()
        {
            CurrentStage=Stage.Survey;
            var check=gameObject.GetComponent<BodySpecCheck>()??gameObject.AddComponent<BodySpecCheck>();
            yield return check.Run(rig);
            EnterStage(Stage.Tutorial);
        }
        /// <summary>[서사 수정안 03] STEP 3 — 퍼즐이 어느 정도 진행되면(3번째 손 조립 완료) 숙련과 소유감을 따로 묻는다.</summary>
        void MidCheck()
        {
            CurrentStage=Stage.Survey;ClearCubes();SetButtons(false);continueButton.SetInteractable(false);
            DialogueManager.Play("body_familiar");
            string[] scale={"1 · 전혀 그렇지 않음","2","3 · 보통","4","5 · 매우 그러함"};
            survey.Ask("M.O.L. / BODY CHECK · 1 / 2","추가로 지급된 손의 사용에 익숙해지셨습니까?",scale,i=>{
                MuseumSession.SetRecord("Body.mid_proficiency",i<0?"미응답":(i+1).ToString());Log("mid_proficiency",i.ToString());
                survey.Ask("M.O.L. / BODY CHECK · 2 / 2","추가로 지급된 손을 자신의 신체처럼 느끼셨습니까?",scale,j=>{
                    MuseumSession.SetRecord("Body.mid_ownership",j<0?"미응답":(j+1).ToString());Log("mid_ownership",j.ToString());
                    survey.Hide();EnterStage(Stage.PracticeFourth);
                });
            });
        }
        IEnumerator Later(float s,Action a){yield return new WaitForSeconds(s);a();
        }
        IEnumerator SayReturnLine(string id)
        {
            bool done = false;
            DialogueManager.Play(id, () => done = true);
            while (!done && CurrentStage == Stage.Retest) yield return null;
        }
        IEnumerator RemoveExtras()
        {
            bool hadExtras = third.Registered || fourth.Registered;
            if (hadExtras) yield return SayReturnLine("body_return");
            if (CurrentStage != Stage.Retest) yield break;

            if (third.Registered)
            {
                third.SetRegistered(false, true);
                Log("hand_removed", "3");
                PlayConfirm();
                yield return SayReturnLine("body_return_3_removed");
            }
            if (CurrentStage != Stage.Retest) yield break;
            bool removedFourth = fourth.Registered;
            if (removedFourth)
            {
                fourth.SetRegistered(false, true);
                Log("hand_removed", "4");
                PlayConfirm();
            }
            ReturnBaseHands();
            if (removedFourth) yield return SayReturnLine("body_return_4_removed");
            if (CurrentStage != Stage.Retest) yield break;
            if (hadExtras)
            {
                yield return SayReturnLine("body_return_base");
                if (CurrentStage == Stage.Retest) yield return SayReturnLine("body_return_keep");
            }
            if (CurrentStage == Stage.Retest) DialogueManager.Play("body_enough");
        }
        void ReturnBaseHands()
        {
            bool any=LeftBase!=null && LeftBase.State==BodyBaseHand.HandState.Locked || RightBase!=null && RightBase.State==BodyBaseHand.HandState.Locked;
            LeftBase?.Unlock(elapsed);RightBase?.Unlock(elapsed);
            SuppressTurn(false);
            if(any){unlockAt=elapsed;Log("base_hands_returned","");PlayConfirm();}
            switchA.awaitingLock=switchB.awaitingLock=false;
        }
        public void Select(int index)
        {
            selected=index;
            bool byHand3=third.Registered && third.LastPressed==colorButtons[index] && Time.time-third.LastPressTime<0.2f;
            if(CurrentStage==Stage.PracticeThird && third.Calibrated && !practiceReady) {
                if(byHand3 && index==practiceColor)ReadyForContinue();
                else if(byHand3){current.errors++;Log("practice3_wrong_button",index.ToString());}
            }
            Refresh();
        }
        void ReadyForContinue()
        {
            practiceReady=true;continueButton.SetInteractable(true);PlayConfirm();
            if(CurrentStage==Stage.PracticeThird && !hand3Confirmed){hand3Confirmed=true;DialogueManager.Play("body_hand3_ok");}
            if(CurrentStage==Stage.PracticeFourth && !hand4Confirmed){hand4Confirmed=true;DialogueManager.Play("body_hand4_ok");}
        }
        public BodyCube SpawnSelected()
        {
            bool practice4=CurrentStage==Stage.PracticeFourth && RightLocked;
            if(!(NeedsAssembly && Powered || practice4) || !TrackingReady) {Log("spawn_blocked","power_or_stage");return null;}
            if(cubes.Count>=config.maxCubes || cubes.Any(c=>c && !c.Docked && Vector3.Distance(c.transform.position,spawnPoint.position)<0.14f)) {
                missionText.text="생성 위치의 큐브를 먼저 옮기십시오. 중복 생성은 차단됩니다.";return null;
            }
            var cube=Instantiate(cubePrefabs[selected],spawnPoint.position,Quaternion.identity);cube.game=this;cubes.Add(cube);Log("cube_spawn",colors[selected]);return cube;
        }
        void EnterStage(Stage next)
        {
            ClearCubes();CurrentStage=next;hintUntil=0;placed=0;stageSeconds=holdSeconds=0;practiceReady=false;
            target=next==Stage.Tutorial?new[]{3}:new[]{0,1,2,3};
            foreach(var lamp in slotLamps)lamp.sharedMaterial=lampOff;
            current=new StageRecord{stage=next.ToString()+(next==Stage.PracticeThird || next==Stage.PracticeFourth?"_"+(practiceTrial+1):"")};
            if(next!=Stage.Tutorial)records.Add(current);
            awaitContinue=false;practice4Placed=false;
            if(next==Stage.PracticeThird) {
                practiceColor=practiceTrial==0?0:3;   // 연습 1: RED · 연습 2: BLUE
                if(practiceTrial==0)DialogueManager.Play("body_basic_done");
                IssueThird();   // 버튼 줄 중앙에 지급 → 작업대를 편하게 바라보면 기준 방향이 잡힌다
            }
            if(next==Stage.PracticeFourth) {
                // STAGE 05 — 기존 왼손 → 전원 유지 장치, 기존 오른손 → 조립 장치 (순서대로)
                if(!LeftLocked){switchA.awaitingLock=true;DialogueManager.Play("body_lock_left");}
                else if(!RightLocked){switchB.awaitingLock=true;DialogueManager.Play("body_lock_right");}
                else IssueFourth();
            }
            if(next==Stage.Retest){
                // 추가 신체 회수: 안내 후 HAND 03 → HAND 04 순서로 비활성화 → 기존 두 손 고정 해제
                StartCoroutine(RemoveExtras());
            }
            if(next==Stage.Basic)DialogueManager.Play("body_basic");
            if(next==Stage.ThreeHands)DialogueManager.Play("body_hand3_hold");
            if(next==Stage.FourHands)DialogueManager.Play("body_all");
            SetButtons(NeedsAssembly || next==Stage.PracticeThird || next==Stage.PracticeFourth);continueButton.SetInteractable(false);
            if(next==Stage.Tutorial){selected=3;SpawnSelected();}
            if(next==Stage.PracticeFourth && RightLocked)SpawnPracticeCube();
            Log("stage_start",current.stage);Refresh();
        }
        void IssueThird()
        {
            switchA.awaitingLock=false;
            if(!third.Registered){third.SetRegistered(true);maxHands=Mathf.Max(maxHands,3);DialogueManager.Play("body_hand3");}
        }
        void IssueFourth()
        {
            switchB.awaitingLock=false;
            if (!fourth.Registered)
            {
                SuppressTurn(true);
                fourth.SetRegistered(true);
                maxHands = 4;
                DialogueManager.Play("body_hand4");
            }
        }
        void SpawnPracticeCube(){selected=practiceTrial==0?0:2;var c=SpawnSelected();if(c)Log("practice4_cube",selected.ToString());}
        void Update()
        {
            if(log==null || Time.timeScale==0)return;
            WatchOriginTurn();UpdateDebugOverlay();
            bool valid=TrackingValid();TrackingReady=valid;
            if(valid!=trackingWasValid){Log(valid?"tracking_resume":"tracking_pause","");trackingWasValid=valid;}
            if(exit.IsPressed() && CurrentStage!=Stage.Record && CurrentStage!=Stage.Done) {exitHold+=Time.unscaledDeltaTime;if(exitHold>=2){Exit();return;}} else exitHold=0;
            if(CurrentStage==Stage.Intro || CurrentStage==Stage.Survey || CurrentStage==Stage.Record || CurrentStage==Stage.Done)return;
            if(!valid){missionText.text="추적 일시정지 · 실패로 기록하지 않습니다.";return;}
            elapsed+=Time.deltaTime;stageSeconds+=Time.deltaTime;
            third.Tick(valid);fourth.Tick(valid);switchA.Tick();switchB.Tick();
            // 기존 손 고정 — 스위치 위에 손을 올리고 그립 유지
            if(CurrentStage==Stage.PracticeFourth && !LeftLocked && LeftBase.TickLock(switchA,Time.deltaTime)) LockLeftNow();
            else if(CurrentStage==Stage.PracticeFourth && LeftLocked && !RightLocked && RightBase.TickLock(switchB,Time.deltaTime)) LockRightNow();
            LeftBase.TickLock(null,Time.deltaTime);RightBase.TickLock(null,Time.deltaTime);   // 고정 시간 누적
            if(CurrentStage==Stage.PracticeFourth && fourth.Registered && !practiceReady) {
                // STAGE 07 — 실제 입력으로 확인: 컨트롤러 이동 반영 · 회전 반영 · 그립으로 큐브를 집어 받침 위에 놓기
                foreach(var c in cubes) if(c && !c.Held && !c.Docked && c.LastHand==4 && Vector3.Distance(c.transform.position,slots[0].position)<config.snapRadius){c.Dock(slots[0].position);practice4Placed=true;Log("practice4_placed","");break;}
                if(practice4Placed && fourth.FirstTrack>=0 && fourth.FirstRotate>=0)ReadyForContinue();
            }
            if(CurrentStage==Stage.PracticeThird || CurrentStage==Stage.PracticeFourth) {
                var hand=CurrentStage==Stage.PracticeThird?third:fourth;
                int uses=hand==third?hand.Presses:hand.Grabs;int fails=hand==third?hand.PressErrors:0;
                if(!extraRepeatSaid && hand.Registered && uses>=6){extraRepeatSaid=true;DialogueManager.Play("body_extra_repeat");}
                if(!extraStruggleSaid && hand.Registered && !practiceReady && fails>=3){extraStruggleSaid=true;DialogueManager.Play("body_extra_struggle");}
            }
            if(NeedsAssembly) {
                foreach(var c in cubes.ToArray()) {
                    if(!c || c.Docked || c.Held)continue;
                    int nearest=-1;float dist=config.snapRadius;
                    for(int i=0;i<target.Length;i++) {float d=Vector3.Distance(c.transform.position,slots[i].position);if(d<dist){dist=d;nearest=i;}}
                    if(nearest<0){c.nearSlot=false;continue;}
                    if(nearest==placed && c.colorIndex==target[placed] && Powered && (CurrentStage!=Stage.FourHands || c.LastHand==4)) {
                        c.Dock(slots[placed].position);slotLamps[placed].sharedMaterial=lampOn;placed++;current.correct++;Log("correct_placement",c.colorIndex+";slot="+(placed-1));PlayConfirm();
                        if(placed==target.Length)holdSeconds=0;
                    }
                    else if(!c.nearSlot && Powered){current.errors++;Log("placement_error","color="+c.colorIndex+";slot="+nearest);if(audioSource)audioSource.PlayOneShot(errorClip,0.25f);}
                    c.nearSlot=true;
                }
                if(placed==target.Length && Powered){holdSeconds+=Time.deltaTime;if(holdSeconds>=config.snapHoldSeconds){
                    // 세 손·네 손: 조립이 끝나면 HAND 03으로 '다음 업무'를 눌러야 완료 (다음 업무 버튼은 이때만 활성)
                    if(CurrentStage==Stage.ThreeHands || CurrentStage==Stage.FourHands){if(!awaitContinue){awaitContinue=true;continueButton.SetInteractable(true);PlayConfirm();DialogueManager.Play("body_task_done");}}
                    else{CompleteStage();return;}
                }}
            }
            if(elapsed>=sampleAt){sampleAt=elapsed+config.poseSampleInterval;Log("pose","rawH="+Pose(rig.head.position)+";rawL="+Pose(rig.leftHand.position)+";rawR="+Pose(rig.rightHand.position)+";extra3="+Pose(third.transform.position)+";extra4="+Pose(fourth.transform.position));}
            Refresh();
        }
        /// <summary>에디터 검증용 — 실제 손을 스위치에 올리고 그립을 유지한 것과 같은 고정 경로.</summary>
        public void TestLock(int hand)
        {
            if(CurrentStage!=Stage.PracticeFourth)return;
            if(hand==1 && !LeftLocked)LockLeftNow();
            if(hand==2 && LeftLocked && !RightLocked)LockRightNow();
        }
        void LockLeftNow()
        {
            LeftBase.Lock(switchA,elapsed);lockLeftAt=elapsed;OnBaseLocked(rig.leftHand);
            if(!RightLocked){switchB.awaitingLock=true;DialogueManager.Play("body_lock_right");}
        }
        void LockRightNow()
        {
            RightBase.Lock(switchB,elapsed);lockRightAt=elapsed;OnBaseLocked(rig.rightHand);IssueFourth();SpawnPracticeCube();
        }
        void OnBaseLocked(Transform controller)
        {
            PlayConfirm();
            if(audioSource)audioSource.PlayOneShot(ProceduralSfx.Knock(),0.35f);   // 짧은 기계 작동음
            if(rig)rig.Haptic(controller,0.5f,0.12f);
        }
        public void Continue()
        {
            if(awaitContinue){awaitContinue=false;continueButton.SetInteractable(false);CompleteStage();return;}
            if(!practiceReady)return;
            current.seconds=stageSeconds;current.complete=true;Log("practice_complete",current.stage);
            practiceTrial++;
            if(practiceTrial<Mathf.Max(1,config.practiceTrials)){EnterStage(CurrentStage);return;}
            practiceTrial=0;EnterStage(CurrentStage==Stage.PracticeThird?Stage.ThreeHands:Stage.FourHands);
        }
        void CompleteStage()
        {
            current.complete=true;current.seconds=stageSeconds;Log("stage_complete",current.stage);
            switch(CurrentStage){
                case Stage.Tutorial:EnterStage(Stage.Basic);break;
                case Stage.Basic:EnterStage(Stage.PracticeThird);break;
                case Stage.ThreeHands:MidCheck();break;
                case Stage.FourHands:EnterStage(Stage.Retest);break;
                case Stage.Retest:Ask(0);break;
            }
        }
        void Ask(int question)
        {
            CurrentStage=Stage.Survey;ClearCubes();SetButtons(false);continueButton.SetInteractable(false);
            if(DialogueManager.Instance)DialogueManager.Instance.skipInputEnabled=true;
            // 조작 적응 · 행위 주체감 · 신체 소유감(HAND 03 / HAND 04 구분)을 따로 묻는다. 부정 응답도 정상 기록.
            // 0 조작 적응 · 1 행위 주체감 · 2 HAND03 소유감 · 3 HAND04 소유감 · 4 고정되어 있던 기존 손 소유감
            var order=new List<int>{0,1};if(maxHands>=3)order.Add(2);if(maxHands>=4)order.Add(3);if(lockLeftAt>=0)order.Add(4);
            int total=order.Count;
            if(question>=total){ownership=maxHands>=4?$"HAND03 {ownership3} / HAND04 {ownership4}":ownership3;IssueRecord(true);return;}
            string[] prompts={"체험을 진행할수록 추가된 손을 조종하는 것이 자연스러워졌습니까?","추가된 손의 움직임이 자신의 의도에 따라 이루어진다고 느끼셨습니까?",
                "HAND 03 — 추가로 지급된 세 번째 손을\n자신의 신체처럼 느끼셨습니까?","HAND 04 — 추가로 지급된 네 번째 손을\n자신의 신체처럼 느끼셨습니까?",
                "HAND 01 · 02 — 장치에 고정되어 있던 기존 손을\n그동안에도 자신의 손처럼 느끼셨습니까?"};
            int qi=order[question];
            survey.Ask("BODY EXPERIENCE · "+(question+1)+" / "+total,prompts[qi],new[]{"1 · 전혀 그렇지 않음","2","3 · 보통","4","5 · 매우 그러함"},i=>{
                string value=i<0?"미응답":(i+1).ToString();
                if(qi==0)adaptation=value;else if(qi==1)agency=value;else if(qi==2)ownership3=value;else if(qi==3)ownership4=value;else ownershipBase=value;
                Log("experience_response",qi+"="+value);Ask(question+1);
            });
        }
        public void Exit(){if(CurrentStage==Stage.Record || CurrentStage==Stage.Done)return;IssueRecord(false);}
        void IssueRecord(bool completed)
        {
            if(current!=null && !current.complete)current.seconds=stageSeconds;
            finished=true;CurrentStage=Stage.Record;ClearCubes();SetButtons(false);survey.Hide();intro.Show(false);
            third.SetRegistered(false,true);fourth.SetRegistered(false,true);ReturnBaseHands();continueButton.SetInteractable(false);
            if(DialogueManager.Instance)DialogueManager.Instance.skipInputEnabled=true;
            Publish(completed?"complete":"exit");
            issuer.Issue("Body",completed);DialogueManager.StopAll();DialogueManager.Play(completed?"body_complete":"body_exit");
            if(paper)paper.SetActive(true);
            recordCard.SetHeader(MuseumPalette.Body,"EXHIBITION 02 / OFFICIAL RECORD","BODY EXPANSION RECORD","신체 사용 기록표","02");
            recordCard.SetRows(new[]{"MAX HANDS","COMPLETED TESTS","EXTRA CONTROL TIME","ASSEMBLY","VISIT"},new[]{maxHands.ToString(),records.Count(x=>x.complete).ToString(),(third.ControlSeconds+fourth.ControlSeconds).ToString("F1")+" s",completed?"COMPLETE":"ENDED","RECORDED"});
            recordCard.SetVisitor(MuseumSession.VisitorId);recordCard.SetStamp("BODY\nRECORDED",true);
            result.Show(true);result.SetHeader("BODY · VISITOR RECORD / 02","신체 사용 기록",MuseumPalette.Body);result.SetOutcome(completed?ResultPanel.Outcome.Success:ResultPanel.Outcome.Ended,completed?"검정 완료":"체험 종료");
            result.ClearRows();result.AddRow("최대 등록 손",maxHands.ToString());result.AddRow("완료 검정",records.Count(x=>x.complete).ToString());
            result.AddRow("추가 손 조작 시간",(third.ControlSeconds+fourth.ControlSeconds).ToString("F1")+"초",false,false);
            var basic=records.FirstOrDefault(x=>x.stage=="Basic");var retest=records.FirstOrDefault(x=>x.stage=="Retest");
            result.AddRow("기본 / 재검정",(basic!=null && basic.complete?basic.seconds.ToString("F1"):"미측정")+" / "+(retest!=null && retest.complete?retest.seconds.ToString("F1"):"미측정"),false,false);
            result.AddRow("신체 소유감 응답",ownership,false,false);result.SetFootnote("조작 능력과 신체 소유감은 별도 기록입니다. 전후 변화에는 연습 효과가 포함될 수 있습니다.");
            if(completed)MuseumHaptics.Success();
        }
        void Publish(string status)
        {
            void R(string k,object v)=>MuseumSession.SetRecord("Body."+k,v);
            R("status",status);R("max_hands",maxHands);R("completed_stages",records.Count(x=>x.complete));
            R("stage_times",string.Join(" | ",records.Select(x=>x.stage+":"+x.seconds.ToString("F1",CultureInfo.InvariantCulture)+(x.complete?"s":"s(중단)"))));
            R("errors",records.Sum(x=>x.errors));R("drops",records.Sum(x=>x.drops));
            R("hand3_control",maxHands>=3?third.ControlSeconds.ToString("F1",CultureInfo.InvariantCulture):"미지급");
            R("hand4_control",maxHands>=4?fourth.ControlSeconds.ToString("F1",CultureInfo.InvariantCulture):"미지급");
            R("mapping","HAND01: left controller → locked on SWITCH A (power hold); HAND02: right controller → locked on SWITCH B (assembly enable); HAND03 (left-hand model): HMD direction on the desk, left trigger presses the button below; HAND04 (right-hand model): right controller pose + fixed offset after HAND02 is locked, grip grabs cubes");
            string S(float v)=>v<0?"":v.ToString("F1",CultureInfo.InvariantCulture);
            string Trials(string stage)=>string.Join("|",records.Where(x=>x.stage.StartsWith(stage+"_") && x.complete).Select(x=>x.seconds.ToString("F1",CultureInfo.InvariantCulture)));
            // 손 고정 · 해제 시점 (체험 경과 초)
            R("lock_left_at",S(lockLeftAt));R("lock_right_at",S(lockRightAt));R("unlock_at",S(unlockAt));
            R("left_locked_seconds",LeftBase!=null && LeftBase.LockedSeconds>0?S(LeftBase.LockedSeconds):"");
            R("right_locked_seconds",RightBase!=null && RightBase.LockedSeconds>0?S(RightBase.LockedSeconds):"");
            // HAND 03 버튼 조작 · HAND 04 큐브 조립
            R("hand3_presses",third.Presses);R("hand3_press_errors",third.PressErrors);R("hand3_first_press",S(third.FirstPress));
            R("hand4_grabs",fourth.Grabs);R("hand4_first_grab",S(fourth.FirstGrab));
            R("hand3_calibrated_after",S(third.CalibratedAt));R("hand3_recalibrations",third.Recalibrations);
            R("hand4_first_track",S(fourth.FirstTrack));R("hand4_first_rotate",S(fourth.FirstRotate));
            R("origin_turns_during_hand4",OriginTurnsDuringHand4);   // 시스템 진단값 — 사용자의 적응 실패가 아니다
            var fourRec=records.FirstOrDefault(x=>x.stage=="FourHands");
            R("hand4_correct",fourRec!=null?fourRec.correct:0);R("hand4_errors",fourRec!=null?fourRec.errors:0);
            R("hand3_practice",Trials("PracticeThird"));R("hand4_practice",Trials("PracticeFourth"));
            var three=records.FirstOrDefault(x=>x.stage=="ThreeHands");var four=records.FirstOrDefault(x=>x.stage=="FourHands");
            R("three_hands_seconds",three!=null && three.complete?S(three.seconds):"");R("four_hands_seconds",four!=null && four.complete?S(four.seconds):"");
            R("after_removal_inputs_hand3",removedInputs3);R("after_removal_inputs_hand4","");   // HAND 04 전용 입력은 기존 오른손 그립과 같아 측정하지 않음
            R("ownership_hand3",ownership3);R("ownership_hand4",maxHands>=4?ownership4:"미지급");R("ownership_base",ownershipBase);
            R("condition",mode==Mode.Research && config.researchAutomaticHands?"research_auto":"direct");R("adaptation",adaptation);R("agency",agency);R("ownership",ownership);R("after_removal_inputs",removedInputs);R("hints",hints);
            var a=records.FirstOrDefault(x=>x.stage=="Basic");var b=records.FirstOrDefault(x=>x.stage=="Retest");
            R("basic_seconds",a!=null && a.complete?a.seconds.ToString("F1",CultureInfo.InvariantCulture):"");
            R("retest_seconds",b!=null && b.complete?b.seconds.ToString("F1",CultureInfo.InvariantCulture):"");
            R("before_after",(a!=null && a.complete?a.seconds.ToString("F1"):"미측정")+" / "+(b!=null && b.complete?b.seconds.ToString("F1"):"미측정"));
            MuseumSession.Export();Log("body_record",status);
        }
        public void FinishVisit(){if(CurrentStage!=Stage.Record)return;CurrentStage=Stage.Done;SceneTransition.Load("CentralHall");}
        public void Retry(){if(CurrentStage!=Stage.Record)return;SceneTransition.Load("Body");}
        public void RecycleCubes(){
            int count=0;
            foreach(var cube in cubes.ToArray())if(cube && !cube.Docked && !cube.grab.isSelected){cubes.Remove(cube);Destroy(cube.gameObject);count++;}
            Log("cube_recycle",count.ToString());PlayConfirm();
        }
        public void ResetHands(){third.ResetHand();fourth.ResetHand();Log("reset_hands","");}
        public void Hint(){hints++;hintUntil=Time.time+8;missionText.text=Instruction()+"\n힌트: HAND 03은 고개 방향을 따라오고 왼쪽 트리거로 아래 버튼을 누릅니다. HAND 04는 오른쪽 컨트롤러를 따라오고 그립으로 큐브를 집습니다. '손 복구'로 위치를 되돌릴 수 있습니다.";Log("hint",CurrentStage.ToString());}
        public void CubeGrab(int hand){if(current==null)return;if(hand==1)current.leftUses++;if(hand==2)current.rightUses++;Log("cube_grab",hand.ToString());}
        public void CubeDropped(){if(current==null)return;current.drops++;Log("cube_drop","");}
        public void RecordRemovedInput(int number){removedInputs++;if(number==3)removedInputs3++;else removedInputs4++;Log("input_after_removal",number.ToString());}
        public void PlayDeny(){if(audioSource && errorClip)audioSource.PlayOneShot(errorClip,0.18f);}
        AudioClip cueClip;
        public void PlayCue(){if(!audioSource)return;if(!cueClip)cueClip=ProceduralSfx.Ding();audioSource.PlayOneShot(cueClip,0.12f);}

        // 시점 회전 차단 — HAND 04가 오른쪽 컨트롤러를 쓰는 동안만. 스냅·연속 회전 Provider와 오른손 스틱 회전 입력을 함께 끄고, 끝나면 이전 상태로 되돌린다.
        // HMD 추적·XR Origin은 건드리지 않는다.
        UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider[] turnProviders;bool[] turnProvidersWere;
        void SuppressTurn(bool on)
        {
            if(on==turnSuppressed || rig==null || rig.origin==null)return;
            if(on){
                turnProviders=rig.origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider>(true)
                    .Where(p=>p is UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider || p is UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.ContinuousTurnProvider).ToArray();
                turnProvidersWere=turnProviders.Select(t=>t.enabled).ToArray();
            }
            turnSuppressed=on;
            if(turnProviders!=null)for(int i=0;i<turnProviders.Length;i++) if(turnProviders[i]) turnProviders[i].enabled=on?false:turnProvidersWere[i];
            foreach(var h in new[]{rig.leftHand,rig.rightHand})
                if(h && h.TryGetComponent<UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets.ControllerInputActionManager>(out var m))m.SetTurnAllowed(!on);
            Log("turn",on?"suppressed_hand04":"restored");
        }
        public void Log(string evt,string detail){log?.Log((int)CurrentStage,stageSeconds,evt,detail);}
        // 시점이 실제로 돌아갔을 때 원인을 남긴다 (XR Origin 회전 · 활성 회전 Provider · 오른쪽 스틱 값) — 기기 로그에서 확인
        TextMeshPro debugText;
        void UpdateDebugOverlay()
        {
            bool show=Debug.isDebugBuild && DevJumpMenu.ShowDebug;
            if(!show){if(debugText)debugText.gameObject.SetActive(false);return;}
            if(!debugText){
                var go=new GameObject("[BodyDebug]");debugText=go.AddComponent<TextMeshPro>();debugText.fontSize=0.28f;debugText.alignment=TextAlignmentOptions.TopLeft;
                debugText.rectTransform.sizeDelta=new Vector2(0.9f,0.8f);debugText.color=MuseumPalette.Black;debugText.textWrappingMode=TextWrappingModes.NoWrap;
                go.transform.position=WorkPoint(new Vector2(-1.25f,0.55f),0.55f);
            }
            debugText.gameObject.SetActive(true);
            if(rig.head)debugText.transform.rotation=Quaternion.LookRotation(debugText.transform.position-rig.head.position,Vector3.up);
            var rDev=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);bool rTracked=rDev.isValid && rDev.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool tr) && tr;
            string turns=rig.origin?string.Join(" ",rig.origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider>(true).Where(p=>p.GetType().Name.Contains("Turn")).Select(p=>p.GetType().Name.Replace("TurnProvider","")+"="+(p.enabled && p.gameObject.activeInHierarchy?"ON":"off"))):"-";
            debugText.text=$"<b>BODY DEBUG</b>\nStage  {CurrentStage}\nR controller tracked  {rTracked}\n"+
                $"HAND01 {LeftBase?.State}  HAND02 {RightBase?.State}\n"+
                $"HAND03 calibrated {third.Calibrated}  Δhead {third.HeadDelta.x:F1}°/{third.HeadDelta.y:F1}°  recal {third.Recalibrations}\n"+
                $"HAND04 tracking {fourth.TrackingEnabled}  grip {fourth.Grabbing}  armed {fourth.GripArmed}\nHAND04 Δ {fourth.ControllerDelta.x:F2},{fourth.ControllerDelta.y:F2},{fourth.ControllerDelta.z:F2}\n"+
                $"Turn: {turns}  suppressed {turnSuppressed}\nOrigin turns during HAND04  {OriginTurnsDuringHand4}";
        }
        float lastOriginYaw=float.NaN;InputAction rightStickProbe;public int OriginTurnsDuringHand4 {get;private set;}
        void WatchOriginTurn()
        {
            if(!rig || !rig.origin)return;
            float yaw=rig.origin.eulerAngles.y;
            if(!float.IsNaN(lastOriginYaw) && Mathf.Abs(Mathf.DeltaAngle(lastOriginYaw,yaw))>0.5f){
                if(rightStickProbe==null){rightStickProbe=new InputAction("BodyRStickProbe",InputActionType.Value,"<XRController>{RightHand}/{Primary2DAxis}");rightStickProbe.Enable();}
                var active=string.Join(",",rig.origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider>(false).Where(p=>p.enabled && p.GetType().Name.Contains("Turn")).Select(p=>p.GetType().Name));
                string d=$"from={lastOriginYaw:F1};to={yaw:F1};stage={CurrentStage};hand4={(fourth && fourth.Registered)};turnProviders=[{active}];rstick={rightStickProbe.ReadValue<Vector2>()}";
                if(fourth && fourth.Registered)OriginTurnsDuringHand4++;
                Log("origin_turn",d);Debug.Log("[BodyDebug] origin_turn "+d);
            }
            lastOriginYaw=yaw;
        }
        public void PlayConfirm(){if(audioSource && confirmClip)audioSource.PlayOneShot(confirmClip,0.3f);}
        static string Pose(Vector3 p)=>p.x.ToString("F3",CultureInfo.InvariantCulture)+":"+p.y.ToString("F3",CultureInfo.InvariantCulture)+":"+p.z.ToString("F3",CultureInfo.InvariantCulture);
        void SetButtons(bool on){foreach(var b in colorButtons)b.SetInteractable(on);spawnButton.SetInteractable(on);}
        void ClearCubes(){foreach(var c in cubes)if(c)Destroy(c.gameObject);cubes.Clear();}
        string Instruction()
        {
            switch(CurrentStage){
                case Stage.Intro:return "신체 확장 프로그램 접수 · 앞의 안내를 읽고 검정을 시작하세요.";
                case Stage.Tutorial:return "연습: 파란 큐브를 그립으로 잡고 표시된 받침 위에 놓으세요. 연습 기록은 비교에서 제외됩니다.";
                case Stage.Basic:return "색 선택 → 생성 → 그립으로 큐브를 옮겨 아래부터 RED → YELLOW → GREEN → BLUE 순서로 쌓으세요.";
                case Stage.PracticeThird:return !third.Calibrated?"세 번째 손이 버튼 줄 가운데에 지급되었습니다. 작업대 버튼을 편하게 바라봐 주세요 — 그 방향이 기준이 됩니다.":practiceReady?"확인! 고개로 HAND 03을 '다음 업무' 위로 옮기고 왼쪽 트리거를 누르세요.":"고개를 좌우로 조금 돌려 HAND 03을 "+colors[practiceColor]+" 버튼 위에 두고 왼쪽 트리거를 누르세요. (기준 다시 잡기: 왼쪽 스틱 누르기)";
                case Stage.ThreeHands:return awaitContinue?"조립 완료! HAND 03으로 '다음 업무'를 누르세요.":"HAND 03(고개 + 왼쪽 트리거)으로 색을 고르고 생성 → 오른손으로 큐브를 순서대로 쌓으세요.";
                case Stage.PracticeFourth:return !LeftLocked?"기존 왼손을 노란 SWITCH A(전원 유지) 위에 올리고 그립을 잠시 누르고 있으면 고정됩니다.":!RightLocked?"기존 오른손을 초록 SWITCH B(조립 장치) 위에 올리고 그립을 잠시 누르고 있으면 고정됩니다.":practiceReady?"확인! HAND 03으로 '다음 업무' 버튼을 누르세요.":$"HAND 04 확인 — {(fourth.FirstTrack>=0?"✓":"□")} 오른쪽 컨트롤러 움직이기  {(fourth.FirstRotate>=0?"✓":"□")} 돌리기  {(practice4Placed?"✓":"□")} 그립으로 큐브를 집어 받침 위에 놓기";
                case Stage.FourHands:return awaitContinue?"조립 완료! HAND 03으로 '다음 업무'를 누르세요.":"HAND 03으로 색을 고르고 생성 → HAND 04로 큐브를 집어 순서대로 쌓으세요. 기존 두 손은 장치를 유지합니다.";
                case Stage.Retest:return "추가 손을 회수했습니다. 처음과 동일한 순서와 스냅 범위로 큐브를 다시 쌓으세요.";
                default:return "오른쪽 기록 발급기에서 신체 사용 기록을 확인하세요.";
            }
        }
        void Refresh()
        {
            if(stageText)stageText.text="BODY EXPANSION TEST · "+CurrentStage+"\n"+stageSeconds.ToString("F1")+" s";
            if(missionText && Time.time>=hintUntil)missionText.text=Instruction();
            if(sequenceText)sequenceText.text=NeedsAssembly?string.Join(" → ",target.Select((c,i)=>(i<placed?"✓ ":"")+colors[c])):"고개 + 왼쪽 트리거 = HAND03 · 오른쪽 컨트롤러 + 그립 = HAND04";
            if(registrationText)registrationText.text="REGISTERED HANDS  "+(2+(third.Registered?1:0)+(fourth.Registered?1:0)).ToString("00")+" / 04\nHAND01  "+BaseStatus(LeftBase)+"\nHAND02  "+BaseStatus(RightBase)+"\nHAND03  "+third.StatusText+"\nHAND04  "+fourth.StatusText
                ;
            if(switchText)switchText.text="A: "+(switchA.HeldBy>0?"HAND"+switchA.HeldBy:"OFF")+"   B: "+(switchB.HeldBy>0?"HAND"+switchB.HeldBy:"OFF")+"\n조립: "+(Powered?"ON":"장치 고정 확인");
            if(spawnerText)spawnerText.text="CUBE SPAWNER · "+colors[selected]+"\nLIVE "+cubes.Count+" / "+config.maxCubes;
        }
        static string BaseStatus(BodyBaseHand h)=>h==null?"ACTIVE":h.State==BodyBaseHand.HandState.Locked?"LOCKED · "+(h.number==1?"SWITCH A":"SWITCH B"):"ACTIVE";
        bool TrackingValid()
        {
#if UNITY_EDITOR
            return true;
#else
            if(!Application.isFocused)return false;
            foreach(var node in new[]{XRNode.Head,XRNode.LeftHand,XRNode.RightHand}) {
                var d=InputDevices.GetDeviceAtXRNode(node);if(!d.isValid)return false;
                if(d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool valid) && !valid)return false;
            }
            return true;
#endif
        }
        void OnDisable(){SuppressTurn(false);ReturnBaseHands();}
        void OnDestroy()
        {
            if(!finished && log!=null && CurrentStage!=Stage.Intro){if(current!=null)current.seconds=stageSeconds;Publish("interrupted");}
            SuppressTurn(false);
            LeftBase?.Dispose();RightBase?.Dispose();
            log?.Close();exit?.Dispose();
            if(DialogueManager.Instance)DialogueManager.Instance.skipInputEnabled=true;
        }
    }
}
#endif
