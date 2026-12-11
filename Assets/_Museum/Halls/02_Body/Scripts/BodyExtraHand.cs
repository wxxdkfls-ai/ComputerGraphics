using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
namespace MuseumOfLies.Body
{
    /// <summary>
    /// Independent world-space hand. Raw HMD/controller transforms are read, never written.
    /// HAND 03: X를 누른 채 고개 방향(HMD)으로 이동, 놓으면 고정 (기존 방식 유지).
    /// HAND 04: 오른쪽 조이스틱으로 작업대 로컬 좌표에서 이동 (실제 오른손 추적과 분리) · A = 누르기/고정, 다시 A = 해제 ·
    ///          오른쪽 스틱 누르기 = 조작 모드 전환 (조작 모드 동안 스냅 회전 정지 — BodyGame이 처리).
    /// </summary>
    public class BodyExtraHand : MonoBehaviour
    {
        public enum HandState { Inactive, Idle, Controlling, Locked, Interacting, Returning, Removed }
        enum Press { None, Down, Up }
        public BodyGame game;
        public int number=3;
        public Transform model;
        public TMP_Text label;
        public HandState State {get;private set;}
        public bool Registered {get;private set;}
        public bool Locked => State==HandState.Locked || State==HandState.Interacting;
        public float ControlSeconds {get;private set;}
        public float LockSeconds {get;private set;}
        public int LockCount {get;private set;}
        public InputAction input;

        // ── 관찰 기록 (실제 입력으로만 증가) ──
        /// <summary>위치 변경(조작 시작) 횟수</summary>
        public int Moves {get;private set;}
        public int Unlocks {get;private set;}
        public int InteractFails {get;private set;}
        public int ModeActivations {get;private set;}
        public int ModeToggles {get;private set;}
        public float LongestLock {get;private set;}
        /// <summary>지급 시점(BodyGame 경과 시간). 아래 값들은 지급 후 경과 초, 없으면 -1.</summary>
        public float IssuedAt {get;private set;}=-1;
        public float FirstInput {get;private set;}=-1;
        public float FirstMove {get;private set;}=-1;
        public float FirstReach {get;private set;}=-1;
        public float FirstLock {get;private set;}=-1;
        public bool ControlMode {get;private set;}
        public bool Hovering {get;private set;}
        public string StatusText => !Registered ? (State==HandState.Removed ? "REMOVED" : "INACTIVE")
            : State==HandState.Locked ? "LOCKED" : press!=Press.None ? "INTERACTING" : State==HandState.Controlling ? "CONTROLLING" : "AVAILABLE";

        InputAction stick, toggle;
        Vector3 anchorMid, anchorPosition;
        bool held, moving;
        float lockStarted;
        // HAND 04
        Vector2 local;          // workbench-local XZ
        Press press; float pressT;

        public void Initialize()
        {
            input=new InputAction("BodyHand"+number,InputActionType.Button);
            input.AddBinding(number==3?"<XRController>{LeftHand}/primaryButton":"<XRController>{RightHand}/primaryButton");
            input.AddBinding(number==3?"<Keyboard>/q":"<Keyboard>/o");   // 에디터 대체 키 (E는 XR 시뮬레이터 컨트롤러 이동과 겹침)
            input.Enable();
            if(number==4) {
                stick=new InputAction("BodyHand4Stick",InputActionType.Value,expectedControlType:"Vector2");
                stick.AddBinding("<XRController>{RightHand}/{Primary2DAxis}");
                stick.AddCompositeBinding("2DVector").With("Up","<Keyboard>/i").With("Down","<Keyboard>/k").With("Left","<Keyboard>/j").With("Right","<Keyboard>/l");
                stick.Enable();
                toggle=new InputAction("BodyHand4Mode",InputActionType.Button);
                toggle.AddBinding("<XRController>{RightHand}/{Primary2DAxisClick}");
                toggle.AddBinding("<Keyboard>/u");
                toggle.Enable();
            }
            SetRegistered(false,false);
        }
        void OnDestroy(){input?.Dispose();stick?.Dispose();toggle?.Dispose();}

        public void SetRegistered(bool active,bool removed=false)
        {
            if(!active && State==HandState.Locked)EndLock();
            Registered=active;State=active?HandState.Idle:removed?HandState.Removed:HandState.Inactive;
            held=false;moving=false;press=Press.None;pressT=0;Hovering=false;
            if(!active)ControlMode=false;
            if(active && IssuedAt<0)IssuedAt=game?game.Elapsed:0;
            if(model)model.gameObject.SetActive(active);
            if(label)label.gameObject.SetActive(active);
            UpdateLabel();
        }
        public void ResetHand()
        {
            if(State==HandState.Locked)EndLock();
            State=Registered?HandState.Idle:HandState.Inactive;held=false;moving=false;press=Press.None;pressT=0;
            if(number==4){local=game.config.hand04Start;transform.position=WorldPoint(local,game.config.hand04HoverHeight);}
            else transform.position=new Vector3(-0.2f,game.config.workspaceMin.y,0.62f);
            game.Log("extra_reset",number.ToString());
        }

        /// <summary>HAND 04 조작 모드 (NORMAL ↔ HAND 04 CONTROL). source: "player" | "issue" | "removed".</summary>
        public void SetControlMode(bool on,string source)
        {
            if(number!=4 || ControlMode==on || (on && !Registered))return;
            ControlMode=on;
            if(source=="player"){ModeToggles++;if(on)ModeActivations++;}
            game.Log("hand4_mode",(on?"HAND04_CONTROL":"NORMAL")+";by="+source);
            if(game.audioSource && source=="player")game.PlayConfirm();
            UpdateLabel();
        }

        public void Tick(bool trackingValid)
        {
            if(input==null)return;
            if(!Registered) {
                // 회수 이후의 추가 손 전용 입력만 기록 (HAND03 = X, HAND04 = A · 오른쪽 스틱 누르기). 스틱 기울임은 회전과 겹치므로 제외.
                if(game.IsRetest && (input.WasPressedThisFrame() || (toggle!=null && toggle.WasPressedThisFrame())))game.RecordRemovedInput(number);
                return;
            }
            if(!trackingValid)return; // preserve last safe pose; do not release a switch due to tracking loss
            if(Locked)LockSeconds+=Time.deltaTime;
            if(game.config.researchAutomaticHands && game.mode==BodyGame.Mode.Research) {
                var target=number==3?game.switchA:game.switchB;
                transform.position=Vector3.Lerp(transform.position,target.contact.position,1-Mathf.Exp(-game.config.handSpeed*Time.deltaTime));
                State=HandState.Interacting;
                return;
            }
            if(number==4){TickJoystick();UpdateLabel();return;}

            bool down=input.IsPressed();
            if(down && !held) {
                if(State==HandState.Locked){EndLock();Unlocks++;}
                State=HandState.Controlling;Moves++;
                if(FirstInput<0)FirstInput=Since();
                anchorMid=Midpoint();anchorPosition=transform.position;
                game.Log("hand_control_start",number.ToString());
            }
            if(down) {
                ControlSeconds+=Time.deltaTime;
                Vector3 target=HeadTarget();
                var min=game.config.workspaceMin;var max=game.config.workspaceMax;
                target=new Vector3(Mathf.Clamp(target.x,min.x,max.x),min.y,Mathf.Clamp(target.z,min.z,max.z));
                transform.position=Vector3.Lerp(transform.position,target,1-Mathf.Exp(-game.config.handSpeed*Time.deltaTime));
                State=HandState.Controlling;
            }
            if(!down && held) {
                State=HandState.Locked;LockCount++;lockStarted=Time.time;
                if(FirstLock<0)FirstLock=Since();
                game.Log("hand_lock",number+";pos="+transform.position.ToString("F3"));game.PlayConfirm();
            }
            held=down;
            UpdateLabel();
        }

        // ── HAND 04: 오른쪽 조이스틱 ─────────────────────────────
        void TickJoystick()
        {
            var cfg=game.config;
            if(toggle.WasPressedThisFrame()){SetControlMode(!ControlMode,"player");if(FirstInput<0)FirstInput=Since();}
            bool a=input.WasPressedThisFrame();
            if(a && FirstInput<0)FirstInput=Since();

            Vector2 v=ControlMode?stick.ReadValue<Vector2>():Vector2.zero;
            float m=v.magnitude;
            v=m<cfg.hand04DeadZone?Vector2.zero:v/m*Mathf.InverseLerp(cfg.hand04DeadZone,1f,Mathf.Min(1f,m));   // radial dead zone, rescaled

            if(State==HandState.Locked) {
                // 고정 중에는 스틱 입력이 버튼을 해제하지 않는다. A로만 해제.
                if(a){EndLock();Unlocks++;press=Press.Up;pressT=1;State=HandState.Controlling;game.Log("hand_unlock","4");}
            }
            else if(press==Press.Down) {
                pressT+=Time.deltaTime/Mathf.Max(0.01f,cfg.hand04PressSeconds);
                if(pressT>=1) {
                    pressT=1;
                    if(OnTarget()) {
                        press=Press.None;State=HandState.Locked;LockCount++;lockStarted=Time.time;
                        if(FirstLock<0)FirstLock=Since();
                        game.Log("hand_lock","4;pos="+transform.position.ToString("F3"));game.PlayConfirm();
                    } else {
                        InteractFails++;press=Press.Up;game.Log("hand4_press_miss","pos="+transform.position.ToString("F3"));game.PlayDeny();
                    }
                }
            }
            else if(press==Press.Up) {
                pressT-=Time.deltaTime/Mathf.Max(0.01f,cfg.hand04PressSeconds);
                if(pressT<=0){pressT=0;press=Press.None;}
            }
            else {
                if(v!=Vector2.zero) {
                    if(!moving){moving=true;Moves++;if(FirstMove<0)FirstMove=Since();game.Log("hand_control_start","4");}
                    ControlSeconds+=Time.deltaTime;
                    local+=v*cfg.hand04Speed*Time.deltaTime;
                    local=new Vector2(Mathf.Clamp(local.x,cfg.hand04Min.x,cfg.hand04Max.x),Mathf.Clamp(local.y,cfg.hand04Min.y,cfg.hand04Max.y));
                } else if(moving){moving=false;game.Log("hand4_move_end","pos="+transform.position.ToString("F3"));}
                if(a){press=Press.Down;pressT=0;moving=false;game.Log("hand4_press","target="+OnTarget());}
                State=ControlMode||moving?HandState.Controlling:HandState.Idle;
            }

            bool hover=OnTarget();
            if(hover && !Hovering && State!=HandState.Locked){if(FirstReach<0)FirstReach=Since();game.Log("hand4_target_reach","B");game.PlayCue();}
            Hovering=hover;

            float height=State==HandState.Locked?0f:cfg.hand04HoverHeight*(1f-Mathf.SmoothStep(0,1,pressT));
            var target=WorldPoint(local,height);
            float k=1-Mathf.Exp(-Time.deltaTime/Mathf.Max(0.005f,cfg.hand04Smoothing));
            transform.position=Vector3.Lerp(transform.position,target,k);
        }
        bool OnTarget()
        {
            var sw=game.switchB; if(!sw || !sw.contact)return false;
            Vector3 d=transform.position-sw.contact.position;d.y=0;
            // compare against the commanded (not smoothed) position so a lock never depends on interpolation lag
            Vector3 c=WorldPoint(local,0)-sw.contact.position;c.y=0;
            return Mathf.Min(d.magnitude,c.magnitude)<game.config.hand04TargetRadius;
        }
        /// <summary>작업대 로컬 (x,z) → 월드. 고정 위치는 작업대 기준이라 XR Origin이 움직여도 손은 작업대에 남는다.</summary>
        Vector3 WorldPoint(Vector2 xz,float height)
        {
            var desk=game.workbench;
            float surface=game.config.workspaceMin.y;
            if(!desk)return new Vector3(xz.x,surface+height,xz.y);
            float ly=desk.InverseTransformPoint(new Vector3(0,surface,0)).y;
            return desk.TransformPoint(new Vector3(xz.x,ly+height,xz.y));
        }

        void EndLock()
        {
            float d=Time.time-lockStarted;
            if(d>LongestLock)LongestLock=d;
        }
        /// <summary>현재 진행 중인 고정까지 포함한 최장 고정 시간</summary>
        public float LongestLockNow => State==HandState.Locked?Mathf.Max(LongestLock,Time.time-lockStarted):LongestLock;
        float Since()=>IssuedAt<0?0:Mathf.Max(0,game.Elapsed-IssuedAt);

        void UpdateLabel()
        {
            if(!label)return;
            string st=StatusText;
            string kr=st=="LOCKED"?"위치 고정":st=="INTERACTING"?"상호작용 중":st=="CONTROLLING"?"조작 중":st=="REMOVED"?"회수 완료":"사용 가능";
            string extra=number==4 && Registered && Hovering && State!=HandState.Locked?"\nA · 누르기":"";
            label.text="HAND "+number.ToString("00")+" · "+st+"\n<size=80%>"+kr+"</size>"+extra;
        }
        Vector3 Midpoint()=> (game.rig.leftHand.position+game.rig.rightHand.position)*0.5f;
        Vector3 HeadTarget()
        {
            var ray=new Ray(game.rig.head.position,game.rig.head.forward);
            var plane=new Plane(Vector3.up,new Vector3(0,game.config.workspaceMin.y,0));
            if(plane.Raycast(ray,out float d) && d>0 && d<8) {
                var p=ray.GetPoint(d);p.x*=game.config.headGain;return p;
            }
            return transform.position;
        }
    }
}
