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
        public XRGrabInteractable frameHandle;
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
        public bool FrameHeld {
            get {
                if(!frameHandle || !frameHandle.isSelected || Vector3.Distance(rig.leftHand.position,frameHandle.transform.position)>0.35f)return false;
                return frameHandle.interactorsSelecting.Any(x=>x.transform.IsChildOf(rig.leftHand));
            }
        }
        public bool Powered=>CurrentStage==Stage.ThreeHands?switchA.HeldBy==3 && third.Locked:
            CurrentStage==Stage.FourHands?switchA.HeldBy==3 && third.Locked && switchB.HeldBy==4 && fourth.Locked && FrameHeld:true;
        readonly List<BodyCube> cubes=new List<BodyCube>();
        readonly List<StageRecord> records=new List<StageRecord>();
        readonly string[] colors={"RED ●","YELLOW ▲","GREEN ■","BLUE ◆"};
        int[] target={0,1,2,3};
        int selected,placed,practiceTrial,removedInputs,removedInputs3,removedInputs4,hints,maxHands=2;
        float elapsed,stageSeconds,holdSeconds,sampleAt,exitHold,hintUntil;
        StageRecord current;
        bool finished,trackingWasValid=true,practiceReady;
        string adaptation="미응답",agency="미응답",ownership="미응답",ownership3="미응답",ownership4="미응답";
        bool hand4Confirmed, hand3Confirmed, extraRepeatSaid, extraStruggleSaid;   // 상황 반응 대사 — 실제 행동이 감지된 경우에만, 한 번씩
        // 오른쪽 스틱 스냅 회전 — HAND 04 조작 모드 동안만 정지, 그 외(해제·회수·종료·씬 전환)에는 원래 상태로 복원
        UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider[] turns;bool[] turnsWereEnabled;bool turnSuppressed;
        TextMeshPro modeTag;
        ExperimentLogger log;
        InputAction exit;
        AudioClip confirmClip,errorClip;
        void Start()
        {
            MuseumSession.EnsureStarted();
            if(MuseumSession.CurrentHall!="Body")MuseumSession.EnterExhibition("Body");
            log=new ExperimentLogger("Body",MuseumSession.ValidationMode?"editor_validation":mode==Mode.Research && config.researchAutomaticHands?"research_auto":"direct_control");
            log.Log(0,0,"arrival","visitor="+MuseumSession.VisitorId+";snap="+config.snapRadius+";mapping=X_head_RStick_A_lock");
            if(!workbench){var d=GameObject.Find("BODY UNIT 01 Workstation");if(d)workbench=d.transform;}
            third.game=fourth.game=this;third.Initialize();fourth.Initialize();third.ResetHand();fourth.ResetHand();
            BuildModeTag();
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
            intro.Apply(MuseumExhibitions.Body,"1. 그립으로 큐브를 잡고 표시된 순서대로 쌓으세요.\n2. HAND 03 — X를 누르는 동안 고개로 조작, 놓으면 고정.\n3. HAND 04 — 오른쪽 스틱으로 이동 · A로 누르기/고정 · 스틱 누르기로 조작 모드 전환.\n왼쪽 스틱 이동 · 오른쪽 스냅 회전(HAND 04 조작 중 정지) · B/Y 2초 종료.\n추가 손을 처음에는 도구처럼 느껴도 정상입니다. 무리한 동작은 피하세요.");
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
        IEnumerator RemoveExtras()
        {
            yield return new WaitForSeconds(3.2f);   // "지급된 구성품을 회수하겠습니다." 이후
            if(third.Registered){third.SetRegistered(false,true);Log("hand_removed","3");PlayConfirm();}
            yield return new WaitForSeconds(1.2f);
            if(fourth.Registered){fourth.SetRegistered(false,true);Log("hand_removed","4");PlayConfirm();}
        }
        public void Select(int index){selected=index;Refresh();}
        public BodyCube SpawnSelected()
        {
            if(!NeedsAssembly || !Powered || !TrackingReady) {Log("spawn_blocked","power_or_stage");return null;}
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
            if(next==Stage.PracticeThird){third.SetRegistered(true);third.ResetHand();maxHands=3;}
            if(next==Stage.PracticeFourth){
                fourth.SetRegistered(true);fourth.ResetHand();maxHands=4;
                if(config.hand04AutoControlOnIssue)fourth.SetControlMode(true,"issue");
            }
            if(next==Stage.Retest){
                // 추가 신체 회수: 안내 후 HAND 03 → HAND 04 순서로 비활성화, 기본 신체 구성 복원
                StartCoroutine(RemoveExtras());
                DialogueManager.Play("body_return",()=>StartCoroutine(Later(3f,()=>{if(CurrentStage==Stage.Retest)DialogueManager.Play("body_enough");})));
            }
            if(next==Stage.Basic)DialogueManager.Play("body_basic");
            if(next==Stage.PracticeThird && practiceTrial==0){DialogueManager.Play("body_basic_done");DialogueManager.Play("body_hand3");}   // 기본 두 손 과업 완료 → 추가 손 지급
            if(next==Stage.ThreeHands)DialogueManager.Play("body_hand3_hold");
            if(next==Stage.PracticeFourth && practiceTrial==0)DialogueManager.Play("body_hand4");
            if(next==Stage.FourHands)DialogueManager.Play("body_all");
            SetButtons(NeedsAssembly);continueButton.SetInteractable(false);
            if(next==Stage.Tutorial){selected=3;SpawnSelected();}
            Log("stage_start",current.stage);Refresh();
        }
        void Update()
        {
            if(log==null || Time.timeScale==0)return;
            SuppressTurn(fourth && fourth.Registered && fourth.ControlMode);
            UpdateModeTag();
            bool valid=TrackingValid();TrackingReady=valid;
            if(valid!=trackingWasValid){Log(valid?"tracking_resume":"tracking_pause","");trackingWasValid=valid;}
            if(exit.IsPressed() && CurrentStage!=Stage.Record && CurrentStage!=Stage.Done) {exitHold+=Time.unscaledDeltaTime;if(exitHold>=2){Exit();return;}} else exitHold=0;
            if(CurrentStage==Stage.Intro || CurrentStage==Stage.Survey || CurrentStage==Stage.Record || CurrentStage==Stage.Done)return;
            if(!valid){missionText.text="추적 일시정지 · 실패로 기록하지 않습니다.";return;}
            elapsed+=Time.deltaTime;stageSeconds+=Time.deltaTime;
            third.Tick(valid);fourth.Tick(valid);switchA.Tick();switchB.Tick();
            if(CurrentStage==Stage.PracticeThird || CurrentStage==Stage.PracticeFourth) {
                var hand=CurrentStage==Stage.PracticeThird?third:fourth;var sw=CurrentStage==Stage.PracticeThird?switchA:switchB;
                bool held=hand.Locked && sw.HeldBy==hand.number;
                holdSeconds=held?holdSeconds+Time.deltaTime:0;
                if(holdSeconds>=0.5f && !practiceReady){
                    practiceReady=true;continueButton.SetInteractable(true);PlayConfirm();
                    if(hand==fourth && !hand4Confirmed){hand4Confirmed=true;DialogueManager.Play("body_hand4_ok");}   // 실제 이동·누르기·고정이 확인된 경우에만
                    if(hand==third && !hand3Confirmed){hand3Confirmed=true;DialogueManager.Play("body_hand3_ok");}
                }
                // 반복 사용 / 적응 어려움 — 실제 기록 기준 (이동 12회 이상 · 누르기 실패 3회 이상 또는 40초 동안 고정 못함)
                if(!extraRepeatSaid && hand.Moves>=12){extraRepeatSaid=true;DialogueManager.Play("body_extra_repeat");}
                if(!extraStruggleSaid && !practiceReady && (hand.InteractFails>=3 || stageSeconds>40f)){extraStruggleSaid=true;DialogueManager.Play("body_extra_struggle");}
            }
            if(NeedsAssembly) {
                foreach(var c in cubes.ToArray()) {
                    if(!c || c.Docked || c.grab.isSelected)continue;
                    int nearest=-1;float dist=config.snapRadius;
                    for(int i=0;i<target.Length;i++) {float d=Vector3.Distance(c.transform.position,slots[i].position);if(d<dist){dist=d;nearest=i;}}
                    if(nearest<0){c.nearSlot=false;continue;}
                    if(nearest==placed && c.colorIndex==target[placed] && Powered && (CurrentStage!=Stage.FourHands || c.LastHand==2)) {
                        c.Dock(slots[placed].position);slotLamps[placed].sharedMaterial=lampOn;placed++;current.correct++;Log("correct_placement",c.colorIndex+";slot="+(placed-1));PlayConfirm();
                        if(placed==target.Length)holdSeconds=0;
                    }
                    else if(!c.nearSlot && Powered){current.errors++;Log("placement_error","color="+c.colorIndex+";slot="+nearest);if(audioSource)audioSource.PlayOneShot(errorClip,0.25f);}
                    c.nearSlot=true;
                }
                if(placed==target.Length && Powered){holdSeconds+=Time.deltaTime;if(holdSeconds>=config.snapHoldSeconds){CompleteStage();return;}}
            }
            if(elapsed>=sampleAt){sampleAt=elapsed+config.poseSampleInterval;Log("pose","rawH="+Pose(rig.head.position)+";rawL="+Pose(rig.leftHand.position)+";rawR="+Pose(rig.rightHand.position)+";extra3="+Pose(third.transform.position)+";extra4="+Pose(fourth.transform.position));}
            Refresh();
        }
        public void Continue()
        {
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
            int total=maxHands>=4?4:maxHands>=3?3:2;
            if(question>=total){ownership=maxHands>=4?$"HAND03 {ownership3} / HAND04 {ownership4}":ownership3;IssueRecord(true);return;}
            string[] prompts={"체험을 진행할수록 추가된 손을 조종하는 것이 자연스러워졌습니까?","추가된 손의 움직임이 자신의 의도에 따라 이루어진다고 느끼셨습니까?",
                "HAND 03 — 추가로 지급된 세 번째 손을\n자신의 신체처럼 느끼셨습니까?","HAND 04 — 추가로 지급된 네 번째 손을\n자신의 신체처럼 느끼셨습니까?"};
            survey.Ask("BODY EXPERIENCE · "+(question+1)+" / "+total,prompts[question],new[]{"1 · 전혀 그렇지 않음","2","3 · 보통","4","5 · 매우 그러함"},i=>{
                string value=i<0?"미응답":(i+1).ToString();
                if(question==0)adaptation=value;else if(question==1)agency=value;else if(question==2)ownership3=value;else ownership4=value;
                Log("experience_response",question+"="+value);Ask(question+1);
            });
        }
        public void Exit(){if(CurrentStage==Stage.Record || CurrentStage==Stage.Done)return;IssueRecord(false);}
        void IssueRecord(bool completed)
        {
            if(current!=null && !current.complete)current.seconds=stageSeconds;
            finished=true;CurrentStage=Stage.Record;ClearCubes();SetButtons(false);survey.Hide();intro.Show(false);
            third.SetRegistered(false,true);fourth.SetRegistered(false,true);continueButton.SetInteractable(false);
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
            R("hand3_locks",third.LockCount);R("hand4_locks",fourth.LockCount);R("hand3_lock_seconds",third.LockSeconds.ToString("F1"));R("hand4_lock_seconds",fourth.LockSeconds.ToString("F1"));
            R("mapping","HAND01: left controller; HAND02: right controller; HAND03: HMD direction while X held, release to lock; HAND04: right stick (workbench XZ) in HAND04 control mode, A to press/lock, A again to release, stick click toggles mode");
            string S(float v)=>v<0?"":v.ToString("F1",CultureInfo.InvariantCulture);
            string Trials(string stage)=>string.Join("|",records.Where(x=>x.stage.StartsWith(stage+"_") && x.complete).Select(x=>x.seconds.ToString("F1",CultureInfo.InvariantCulture)));
            R("hand3_moves",third.Moves);R("hand4_moves",fourth.Moves);R("hand3_unlocks",third.Unlocks);R("hand4_unlocks",fourth.Unlocks);
            R("hand3_lock_max",maxHands>=3?S(third.LongestLockNow):"");R("hand4_lock_max",maxHands>=4?S(fourth.LongestLockNow):"");
            R("hand3_first_lock",S(third.FirstLock));
            R("hand4_first_input",S(fourth.FirstInput));R("hand4_first_move",S(fourth.FirstMove));R("hand4_first_reach",S(fourth.FirstReach));R("hand4_first_lock",S(fourth.FirstLock));
            R("hand4_move_to_lock",fourth.FirstMove>=0 && fourth.FirstLock>=0?S(fourth.FirstLock-fourth.FirstMove):"");
            R("hand4_press_fails",fourth.InteractFails);R("hand4_mode_activations",fourth.ModeActivations);R("hand4_mode_toggles",fourth.ModeToggles);
            R("hand3_practice",Trials("PracticeThird"));R("hand4_practice",Trials("PracticeFourth"));
            var three=records.FirstOrDefault(x=>x.stage=="ThreeHands");var four=records.FirstOrDefault(x=>x.stage=="FourHands");
            R("three_hands_seconds",three!=null && three.complete?S(three.seconds):"");R("four_hands_seconds",four!=null && four.complete?S(four.seconds):"");
            R("after_removal_inputs_hand3",removedInputs3);R("after_removal_inputs_hand4",removedInputs4);
            R("ownership_hand3",ownership3);R("ownership_hand4",maxHands>=4?ownership4:"미지급");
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
        public void Hint(){hints++;hintUntil=Time.time+8;missionText.text=Instruction()+"\n힌트: HAND 03은 X를 누르는 동안 이동·놓으면 고정, HAND 04는 스틱으로 이동·A로 누르기/해제. '손 복구'로 위치를 되돌릴 수 있습니다.";Log("hint",CurrentStage.ToString());}
        public void CubeGrab(int hand){if(current==null)return;if(hand==1)current.leftUses++;if(hand==2)current.rightUses++;Log("cube_grab",hand.ToString());}
        public void CubeDropped(){if(current==null)return;current.drops++;Log("cube_drop","");}
        public void RecordRemovedInput(int number){removedInputs++;if(number==3)removedInputs3++;else removedInputs4++;Log("input_after_removal",number.ToString());}
        public void PlayDeny(){if(audioSource && errorClip)audioSource.PlayOneShot(errorClip,0.18f);}
        AudioClip cueClip;
        public void PlayCue(){if(!audioSource)return;if(!cueClip)cueClip=ProceduralSfx.Ding();audioSource.PlayOneShot(cueClip,0.12f);}

        void SuppressTurn(bool on)
        {
            if(on==turnSuppressed || rig==null || rig.origin==null)return;
            if(turns==null){turns=rig.origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider>(true);turnsWereEnabled=turns.Select(t=>t.enabled).ToArray();}
            turnSuppressed=on;
            for(int i=0;i<turns.Length;i++) if(turns[i]) turns[i].enabled=on?false:turnsWereEnabled[i];
            Log("snap_turn",on?"suppressed_hand04_control":"restored");
        }
        void BuildModeTag()
        {
            if(!rig || !rig.rightHand)return;
            var go=new GameObject("HAND04_ModeTag");go.transform.SetParent(rig.rightHand,false);go.transform.localPosition=new Vector3(0,0.07f,0.03f);
            modeTag=go.AddComponent<TextMeshPro>();modeTag.fontSize=0.16f;modeTag.alignment=TextAlignmentOptions.Center;modeTag.textWrappingMode=TextWrappingModes.NoWrap;
            modeTag.rectTransform.sizeDelta=new Vector2(0.3f,0.06f);go.SetActive(false);
        }
        void UpdateModeTag()
        {
            if(!modeTag)return;
            bool show=fourth && fourth.Registered && CurrentStage!=Stage.Record && CurrentStage!=Stage.Done;
            if(modeTag.gameObject.activeSelf!=show)modeTag.gameObject.SetActive(show);
            if(!show)return;
            modeTag.text=fourth.ControlMode?"<b>HAND 04 CONTROL</b>\n<size=75%>네 번째 손 조작 중 · 스틱 누르기 = 해제</size>":"<b>NORMAL MODE</b>\n<size=75%>일반 이동 · 스틱 누르기 = HAND 04</size>";
            modeTag.color=fourth.ControlMode?MuseumPalette.Body:MuseumPalette.LightGray;
            if(rig.head)modeTag.transform.rotation=Quaternion.LookRotation(modeTag.transform.position-rig.head.position,Vector3.up);
        }
        public void Log(string evt,string detail){log?.Log((int)CurrentStage,stageSeconds,evt,detail);}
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
                case Stage.PracticeThird:return practiceReady?"HAND 03 고정 확인! '다음 업무' 버튼을 누르세요.":"X를 누른 채 고개로 HAND 03을 SWITCH A에 옮기고, X를 놓아 고정하세요.";
                case Stage.ThreeHands:return "HAND 03으로 SWITCH A를 고정한 뒤 큐브를 생성하고 순서대로 쌓으세요.";
                case Stage.PracticeFourth:return practiceReady?"HAND 04 고정 확인! '다음 업무' 버튼을 누르세요.":"오른쪽 스틱으로 HAND 04를 SWITCH B 위로 옮기고, A를 눌러 스위치를 누른 채 고정하세요.";
                case Stage.FourHands:return "HAND 03→SWITCH A, HAND 04→SWITCH B 고정 · 왼손 그립으로 프레임을 유지하며 오른손으로 큐브를 배치하세요.";
                case Stage.Retest:return "추가 손을 회수했습니다. 처음과 동일한 순서와 스냅 범위로 큐브를 다시 쌓으세요.";
                default:return "오른쪽 기록 발급기에서 신체 사용 기록을 확인하세요.";
            }
        }
        void Refresh()
        {
            if(stageText)stageText.text="BODY EXPANSION TEST · "+CurrentStage+"\n"+stageSeconds.ToString("F1")+" s";
            if(missionText && Time.time>=hintUntil)missionText.text=Instruction();
            if(sequenceText)sequenceText.text=NeedsAssembly?string.Join(" → ",target.Select((c,i)=>(i<placed?"✓ ":"")+colors[c])):"X+고개 = HAND03 · 오른쪽 스틱 + A = HAND04";
            if(registrationText)registrationText.text="REGISTERED HANDS  "+(2+(third.Registered?1:0)+(fourth.Registered?1:0)).ToString("00")+" / 04\nHAND01 / 02  ACTIVE\nHAND03  "+third.StatusText+"\nHAND04  "+fourth.StatusText
                +(fourth.Registered?"\nMODE  "+(fourth.ControlMode?"HAND 04 CONTROL":"NORMAL"):"");
            if(switchText)switchText.text="A: "+(switchA.HeldBy>0?"HAND"+switchA.HeldBy:"OFF")+"   B: "+(switchB.HeldBy>0?"HAND"+switchB.HeldBy:"OFF")+"\n프레임: "+(FrameHeld?"왼손 유지":"대기")+"   조립: "+(Powered?"ON":"전원/프레임 확인");
            if(spawnerText)spawnerText.text="CUBE SPAWNER · "+colors[selected]+"\nLIVE "+cubes.Count+" / "+config.maxCubes;
        }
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
        void OnDisable(){SuppressTurn(false);}
        void OnDestroy()
        {
            if(!finished && log!=null && CurrentStage!=Stage.Intro){if(current!=null)current.seconds=stageSeconds;Publish("interrupted");}
            SuppressTurn(false);
            log?.Close();exit?.Dispose();
            if(DialogueManager.Instance)DialogueManager.Instance.skipInputEnabled=true;
        }
    }
}
