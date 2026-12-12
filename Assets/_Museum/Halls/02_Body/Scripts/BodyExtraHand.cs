#if UNITY_EDITOR
using System.Linq;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
namespace MuseumOfLies.Body
{
    /// <summary>
    /// 추가로 지급된 손. 실제 HMD·컨트롤러 추적은 읽기만 하고 절대 바꾸지 않는다.
    /// HAND 03 (왼손 모양): 버튼 줄 중앙(Hand03Anchor)에서 시작. 플레이어가 버튼 영역을 편하게 바라보며 고개가 안정되면 그 방향을 기준으로 삼고,
    ///   기준에서의 좌우 회전 → 작업대 좌우, 상하 회전 → 앞뒤로 옮긴다 (Roll 무시 · 데드존 · 보간). 왼쪽 트리거 = 아래 버튼 누르기, 누르는 동안 위치 유지.
    ///   왼쪽 스틱 누르기 또는 '손 복구' = 기준 다시 잡기. 기준은 매 프레임 갱신하지 않는다.
    /// HAND 04 (오른손 모양): 큐브 트레이 위에 지급. 지급 순간의 오른쪽 컨트롤러 위치·회전(XR Origin 기준 공간)을 저장하고, 이후의 변화량을 1:1로 옮긴다.
    ///   위치 추적은 지급 즉시 시작한다. 고정에 쓴 그립이 아직 눌려 있으면 그 그립을 뗀 뒤부터만 잡기를 허용한다.
    /// </summary>
    public class BodyExtraHand : MonoBehaviour
    {
        public enum HandState { Inactive, Active, Returning, Removed }
        public BodyGame game;
        public int number=3;
        public Transform model;
        public TMP_Text label;
        public HandState State {get;private set;}
        public bool Registered {get;private set;}
        public float ControlSeconds {get;private set;}
        public InputAction input;   // HAND 03 = 왼쪽 트리거 · HAND 04 = 오른쪽 그립

        // ── 관찰 기록 (실제 입력으로만 증가) ──
        public int Presses {get;private set;}          // HAND 03: 활성 버튼을 실제로 누른 횟수
        public int PressErrors {get;private set;}      // HAND 03: 버튼 밖에서 누름 · 비활성 버튼
        public int Grabs {get;private set;}            // HAND 04: 큐브 집기
        public int Releases {get;private set;}
        public float IssuedAt {get;private set;}=-1;   // BodyGame 경과 시간
        public float FirstPress {get;private set;}=-1; // 지급 후 경과 초
        public float FirstGrab {get;private set;}=-1;
        public string StatusText => !Registered ? (State==HandState.Removed ? "REMOVED" : "INACTIVE") : held ? "HOLDING" : "ACTIVE";
        public PhysicalButton Hovered {get;private set;}
        public bool IsHolding=>held!=null;
        public PhysicalButton LastPressed {get;private set;}
        public float LastPressTime {get;private set;}=-99f;

        // HAND 03
        Vector2 headNeutral, anchorXZ, lastAngles; float rowMinX=-0.8f, rowMaxX=0.8f, calibStable; bool pressHold;
        public bool Calibrated {get;private set;}
        public int Recalibrations {get;private set;}
        public float CalibratedAt {get;private set;}=-1;
        public Vector2 HeadDelta {get;private set;}
        InputAction recalibrate, otherStick;
        // HAND 04
        Vector3 ctrlStartLocal, handStartPos; Quaternion ctrlStartLocalRot=Quaternion.identity, handStartRot=Quaternion.identity, originStartRot=Quaternion.identity;
        bool gripArmed;
        public bool TrackingEnabled {get;private set;}
        public bool GripArmed=>gripArmed;
        public Vector3 ControllerDelta {get;private set;}
        public float FirstTrack {get;private set;}=-1;   // 지급 후 처음으로 컨트롤러 이동(2 cm)이 반영된 시점
        public float FirstRotate {get;private set;}=-1;  // 처음으로 15° 이상 회전이 반영된 시점
        public bool Grabbing=>input!=null && input.IsPressed();
        BodyCube held;
        Transform catchPoint;
        float pressAnim;

        public void Initialize()
        {
            input=new InputAction("BodyHand"+number,InputActionType.Button);
            if(number==3){input.AddBinding("<XRController>{LeftHand}/triggerPressed");input.AddBinding("<Keyboard>/q");}
            else{input.AddBinding("<XRController>{RightHand}/gripPressed");input.AddBinding("<Keyboard>/o");}
            input.Enable();
            if(number==3){
                recalibrate=new InputAction("Hand3Recenter",InputActionType.Button,"<XRController>{LeftHand}/{Primary2DAxisClick}");recalibrate.AddBinding("<Keyboard>/r");recalibrate.Enable();
                otherStick=new InputAction("Hand3OtherStick",InputActionType.Button,"<XRController>{RightHand}/{Primary2DAxisClick}");otherStick.Enable();   // 두 스틱 동시 = 개발자 메뉴
            }
            catchPoint=GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="CatchPoint");
            SetRegistered(false,false);
        }
        void OnDestroy(){input?.Dispose();recalibrate?.Dispose();otherStick?.Dispose();}

        public void SetRegistered(bool on,bool removed=false)
        {
            if(!on && held)Release();
            if(!on && Hovered){Hovered.SetHover(false);Hovered=null;}
            bool was=Registered;
            Registered=on;State=on?HandState.Active:removed?HandState.Removed:HandState.Inactive;
            if(model)model.gameObject.SetActive(on);
            if(label)label.gameObject.SetActive(on);
            if(on && !was){IssuedAt=game.Elapsed;ResetHand();game.Log("hand_registered",number.ToString());}
            UpdateLabel();
        }

        /// <summary>HAND 03: 버튼 줄 중앙에 두고 기준 방향을 새로 잡는다 · HAND 04: 트레이 위에 두고 그 순간의 컨트롤러 자세를 기준으로 저장.</summary>
        public void ResetHand()
        {
            if(held)Release();
            if(number==3){
                ComputeButtonRow();
                transform.position=game.WorkPoint(anchorXZ,0.06f);
                if(Calibrated)Recalibrations++;
                Calibrated=false;calibStable=0f;pressHold=false;
                game.Log("hand3_calibrate_wait","anchor="+anchorXZ.ToString("F2"));
            }
            else AnchorControllerHand();
            game.Log("extra_reset",number.ToString());
        }
        /// <summary>Hand03Anchor — 실제 버튼 배치에서 계산 (버튼 줄 중앙, 좌우 끝).</summary>
        void ComputeButtonRow()
        {
            float minX=float.MaxValue,maxX=float.MinValue,sumX=0,sumZ=0;int n=0;
            foreach(var b in game.PressableButtons){
                if(!b)continue;var l=game.workbench?game.workbench.InverseTransformPoint(b.transform.position):b.transform.position;
                minX=Mathf.Min(minX,l.x);maxX=Mathf.Max(maxX,l.x);sumX+=l.x;sumZ+=l.z;n++;
            }
            if(n==0){anchorXZ=new Vector2(0,0.38f);return;}
            anchorXZ=new Vector2((minX+maxX)*0.5f,sumZ/n);rowMinX=minX;rowMaxX=maxX;
        }

        public void Tick(bool trackingValid)
        {
            if(input==null)return;
            if(!Registered) {
                // 회수 이후에도 추가 손 전용 입력이 있었는지 (HAND 03 = 왼쪽 트리거). 오른쪽 그립은 기존 오른손 잡기와 같아 기록하지 않는다.
                if(number==3 && game.IsRetest && input.WasPressedThisFrame())game.RecordRemovedInput(3);
                return;
            }
            if(!trackingValid)return;   // 추적이 끊기면 마지막 위치 유지
            ControlSeconds+=Time.deltaTime;
            if(number==3)TickHead();else TickController();
            UpdateLabel();
        }

        // ── HAND 03 — 고개 ─────────────────────────────
        void TickHead()
        {
            var cfg=game.config;
            if(recalibrate.WasPressedThisFrame() && !otherStick.IsPressed()){ResetHand();game.Log("hand3_recalibrate","stick");}
            var ang=HeadAngles();
            Vector2 target=anchorXZ;
            if(!Calibrated){
                // 버튼 영역을 편하게 바라보고 고개가 안정된 순간에만 기준을 잡는다 (작업대와 무관한 방향이면 기다린다)
                var anchorW=game.WorkPoint(anchorXZ,0f);
                bool facing=Vector3.Angle(game.rig.head.forward,anchorW-game.rig.head.position)<cfg.hand03CalibrateAngle;
                bool steady=(ang-lastAngles).magnitude<Mathf.Max(0.5f,25f*Time.deltaTime);
                calibStable=facing && steady?calibStable+Time.deltaTime:0f;
                if(calibStable>=cfg.hand03CalibrateHold){Calibrated=true;headNeutral=ang;CalibratedAt=Since();game.Log("hand3_calibrated","yaw="+ang.x.ToString("F1")+";pitch="+ang.y.ToString("F1"));game.PlayCue();}
            } else if(!pressHold) {
                float yaw=Dead(Mathf.DeltaAngle(headNeutral.x,ang.x),cfg.hand03DeadZone), pitch=Dead(ang.y-headNeutral.y,cfg.hand03DeadZone);
                HeadDelta=new Vector2(yaw,pitch);
                float half=Mathf.Max(anchorXZ.x-rowMinX,rowMaxX-anchorXZ.x)+0.04f;
                target=anchorXZ+new Vector2(Mathf.Clamp(yaw/Mathf.Max(1f,cfg.hand03YawRange),-1f,1f)*half,Mathf.Clamp(pitch/Mathf.Max(1f,cfg.hand03PitchRange),-1f,1f)*cfg.hand03Depth);
                target.x=Mathf.Clamp(target.x,rowMinX-0.04f,rowMaxX+0.04f);
                target.y=Mathf.Clamp(target.y,cfg.workspaceMin.z,cfg.workspaceMax.z);
            }
            lastAngles=ang;
            if(pressHold){
                if(!input.IsPressed())pressHold=false;   // 트리거를 놓으면 다시 고개를 따라간다
            } else {
                var goal=game.WorkPoint(target,0.06f);
                float k=1-Mathf.Exp(-Time.deltaTime/Mathf.Max(0.02f,cfg.hand03Smoothing));
                transform.position=Vector3.Lerp(transform.position,goal,k);
            }
            // 누르는 모양만 아래로 (위치 기준점은 그대로)
            if(model)model.localPosition=Vector3.up*(0.055f-0.035f*Mathf.Sin(Mathf.Clamp01(pressAnim)*Mathf.PI));
            if(pressAnim>0)pressAnim-=Time.deltaTime/0.25f;

            var hover=NearestButton();
            if(hover!=Hovered){if(Hovered)Hovered.SetHover(false);Hovered=hover;if(Hovered)Hovered.SetHover(true);}
            if(input.WasPressedThisFrame()){pressHold=Hovered!=null;Press();}
        }
        static float Dead(float v,float dz)=>Mathf.Abs(v)<=dz?0f:v-Mathf.Sign(v)*dz;
        void Press()
        {
            pressAnim=1f;
            if(Hovered && Hovered.interactable) {
                Presses++;if(FirstPress<0)FirstPress=Since();
                game.Log("hand3_press",Hovered.name);LastPressed=Hovered;LastPressTime=Time.time;Hovered.PressRemote();
            } else {
                PressErrors++;game.Log("hand3_press_miss",Hovered?Hovered.name+";disabled":"none");
                if(Hovered)Hovered.PressRemote();else game.PlayDeny();   // 비활성 버튼은 버튼 자체의 거부음
            }
        }
        /// <summary>에디터 검증용 — 플레이어가 버튼 영역을 바라보아 기준이 잡힌 것과 같은 상태.</summary>
        public void TestCalibrate(){if(number!=3 || !Registered)return;Calibrated=true;headNeutral=HeadAngles();CalibratedAt=Since();}
        /// <summary>에디터 검증용 — HAND 03을 버튼 위에 두고 왼쪽 트리거를 누른 것과 같은 경로로 누른다.</summary>
        public void TestPressAt(PhysicalButton b)
        {
            if(number!=3 || !Registered || !b)return;
            transform.position=b.transform.position+Vector3.up*0.06f;
            if(Hovered && Hovered!=b)Hovered.SetHover(false);
            Hovered=b;b.SetHover(true);Press();
        }
        PhysicalButton NearestButton()
        {
            PhysicalButton best=null;float bestD=game.config.hand03ButtonRadius;
            Vector3 p=transform.position;
            foreach(var b in game.PressableButtons) {
                if(!b || !b.gameObject.activeInHierarchy)continue;
                Vector3 d=b.transform.position-p;d.y=0;
                if(d.magnitude<bestD){bestD=d.magnitude;best=b;}
            }
            return best;
        }
        Vector2 HeadAngles()
        {
            var forward = game.rig.head.forward;
            if (game.workbench) forward = game.workbench.InverseTransformDirection(forward);
            return new Vector2(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg,
                Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg);
        }

        // ── HAND 04 — 오른쪽 컨트롤러 변화량 ─────────────────────────────
        // 기준 공간 = XR Origin. 컨트롤러의 원점 기준 위치·회전 변화량만 옮기므로, 원점이 움직여도 손에 이중으로 반영되지 않는다.
        Transform Origin=>game.rig.origin;
        Vector3 CtrlLocal(Transform c)=>Origin?Origin.InverseTransformPoint(c.position):c.position;
        Quaternion CtrlLocalRot(Transform c)=>Origin?Quaternion.Inverse(Origin.rotation)*c.rotation:c.rotation;
        void AnchorControllerHand()
        {
            var ctrl=game.rig.rightHand;if(!ctrl)return;
            var anchor=game.spawnPoint?game.spawnPoint.position+Vector3.up*0.035f:game.WorkPoint(game.config.hand04Start,0.12f);
            transform.SetPositionAndRotation(anchor,ctrl.rotation);   // 지급 순간 회전은 실제 오른손과 같은 방향 (갑자기 뒤집히지 않게)
            transform.position+=anchor-GrabPoint();                  // 손바닥(잡기 지점)이 트레이 위에 오도록
            handStartPos=transform.position;handStartRot=transform.rotation;
            ctrlStartLocal=CtrlLocal(ctrl);ctrlStartLocalRot=CtrlLocalRot(ctrl);originStartRot=Origin?Origin.rotation:Quaternion.identity;
            gripArmed=!input.IsPressed();   // 오른손 고정에 쓴 그립이 아직 눌려 있으면 뗀 뒤부터 잡기 허용 (위치 추적은 바로 시작)
            TrackingEnabled=true;ControllerDelta=Vector3.zero;
            game.Log("hand4_anchor","grip_armed="+gripArmed);
        }
        void TickController()
        {
            var ctrl=game.rig.rightHand;
            if(!ctrl){TrackingEnabled=false;return;}
            TrackingEnabled=true;
            var originRot=Origin?Origin.rotation:Quaternion.identity;
            var dp=(CtrlLocal(ctrl)-ctrlStartLocal)*game.config.hand04Sensitivity;
            var dr=CtrlLocalRot(ctrl)*Quaternion.Inverse(ctrlStartLocalRot);
            ControllerDelta=dp;
            transform.SetPositionAndRotation(handStartPos+originRot*dp,originRot*dr*Quaternion.Inverse(originStartRot)*handStartRot);
            if(FirstTrack<0 && dp.magnitude>0.02f){FirstTrack=Since();game.Log("hand4_first_track",dp.magnitude.ToString("F3"));}
            if(FirstRotate<0 && Quaternion.Angle(Quaternion.identity,dr)>15f){FirstRotate=Since();game.Log("hand4_first_rotate","");}
            if(!gripArmed){if(!input.IsPressed())gripArmed=true;}
            else {
                if(input.WasPressedThisFrame() && !held)TryGrab();
                if(held && !input.IsPressed())Release();
            }
            if(held)held.transform.SetPositionAndRotation(GrabPoint(),transform.rotation);
        }
        Vector3 GrabPoint()=>catchPoint?catchPoint.position:transform.position;
        /// <summary>에디터 검증용 — HAND 04를 큐브 위로 옮겨 그립으로 집은 것과 같은 경로, 그리고 지정 위치에 놓기.</summary>
        public void TestGrabAndPlace(BodyCube cube,Vector3 at)
        {
            if(number!=4 || !Registered || !cube)return;
            transform.position+=cube.transform.position-GrabPoint();
            TryGrab();
            if(held!=cube)return;
            cube.transform.position=at;Release();cube.GetComponent<Rigidbody>().isKinematic=true;
        }
        void TryGrab()
        {
            var p=GrabPoint();
            var cube=game.LiveCubes.Where(c=>c && !c.Docked && !c.Held).OrderBy(c=>Vector3.Distance(c.transform.position,p)).FirstOrDefault();
            if(cube==null || Vector3.Distance(cube.transform.position,p)>game.config.hand04GrabRadius){game.Log("hand4_grab_miss","");return;}
            held=cube;cube.SetHeldByExtra(true,4);Grabs++;if(FirstGrab<0)FirstGrab=Since();
            game.Log("hand4_grab",cube.colorIndex.ToString());MuseumHaptics.UITick();
        }
        void Release()
        {
            if(!held)return;
            var c=held;held=null;Releases++;
            if(c)c.SetHeldByExtra(false,4);
            game.Log("hand4_release","");
        }

        float Since()=>IssuedAt<0?0:Mathf.Max(0,game.Elapsed-IssuedAt);
        void UpdateLabel()
        {
            if(!label)return;
            string kr=number==3?(!Calibrated?"작업대 버튼을 편하게 바라봐 주세요":Hovered?"트리거로 누르기":"고개로 이동"):held?"큐브를 잡고 있음":!gripArmed?"그립을 한 번 놓아 주세요":"그립으로 집기";
            label.text="HAND "+number.ToString("00")+" · "+StatusText+"\n<size=80%>"+kr+"</size>";
            label.transform.position=transform.position+Vector3.up*0.17f;
            if(game.rig.head)label.transform.rotation=Quaternion.LookRotation(label.transform.position-game.rig.head.position,Vector3.up);
        }
    }
}
#endif
