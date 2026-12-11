using System.Linq;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
namespace MuseumOfLies.Body
{
    /// <summary>
    /// 추가로 지급된 손. 실제 HMD·컨트롤러 추적은 읽기만 하고 절대 바꾸지 않는다.
    /// HAND 03 (왼손 모양): 지급 시 고개 방향을 기준으로 버튼 줄 위를 따라간다 · 왼쪽 트리거 = 아래 버튼 누르기 (고개만으로는 입력되지 않음).
    /// HAND 04 (오른손 모양): HAND 02가 고정된 뒤 오른쪽 컨트롤러의 위치·회전을 받는다 — 기존 손과 다른 위치에서 시작(고정 오프셋) · 그립 = 큐브 집기/놓기.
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

        Vector3 offset;
        Vector2 headNeutral, headStart;
        bool controllerReady;
        BodyCube held;
        Transform catchPoint;
        float pressAnim;

        public void Initialize()
        {
            input=new InputAction("BodyHand"+number,InputActionType.Button);
            if(number==3){input.AddBinding("<XRController>{LeftHand}/triggerPressed");input.AddBinding("<Keyboard>/q");}
            else{input.AddBinding("<XRController>{RightHand}/gripPressed");input.AddBinding("<Keyboard>/o");}
            input.Enable();
            catchPoint=GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="CatchPoint");
            SetRegistered(false,false);
        }
        void OnDestroy(){input?.Dispose();}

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

        /// <summary>HAND 03: 작업대 앞쪽 시작 위치 · HAND 04: 시작 위치에 나타나고, 그 순간의 컨트롤러 위치와의 차이를 오프셋으로 유지.</summary>
        public void ResetHand()
        {
            if(held)Release();
            if (number == 3)
            {
                var anchor = game.spawnButton ? game.spawnButton.transform.position : game.WorkPoint(new Vector2(-0.1f, 0.38f), 0f);
                var local = game.workbench ? game.workbench.InverseTransformPoint(anchor) : anchor;
                headStart = new Vector2(local.x, local.z);
                headNeutral = HeadAngles();
                transform.position = game.WorkPoint(headStart, 0.06f);
            }
            else
            {
                controllerReady = false;
                RecenterControllerHand();
            }
            game.Log("extra_reset",number.ToString());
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
            Vector3 target=HeadTarget();
            var local=game.workbench?game.workbench.InverseTransformPoint(target):target;
            local.x=Mathf.Clamp(local.x,cfg.workspaceMin.x,cfg.workspaceMax.x);local.z=Mathf.Clamp(local.z,cfg.workspaceMin.z,cfg.workspaceMax.z);
            target=game.WorkPoint(new Vector2(local.x,local.z),0.06f-0.04f*Mathf.Sin(Mathf.Clamp01(pressAnim)*Mathf.PI));
            // 머리의 작은 떨림이 손을 흔들지 않도록 시간 상수로 보간
            float k=1-Mathf.Exp(-Time.deltaTime/Mathf.Max(0.02f,cfg.hand03Smoothing));
            transform.position=Vector3.Lerp(transform.position,target,k);
            if(pressAnim>0)pressAnim-=Time.deltaTime/0.25f;

            var hover=NearestButton();
            if(hover!=Hovered){if(Hovered)Hovered.SetHover(false);Hovered=hover;if(Hovered)Hovered.SetHover(true);}
            if(input.WasPressedThisFrame())Press();
        }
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

        Vector3 HeadTarget()
        {
            var angles = HeadAngles();
            float yaw = Mathf.Clamp(Mathf.DeltaAngle(headNeutral.x, angles.x), -30f, 30f);
            float pitch = Mathf.Clamp(angles.y - headNeutral.y, -20f, 20f);
            return game.WorkPoint(headStart + new Vector2(yaw * 0.038f, pitch * 0.019f), 0.06f);
        }

        // HAND 04 starts at the output tray. Releasing the grip used to lock HAND 02
        // sets the neutral controller pose and makes the next grip a fresh grab.
        void RecenterControllerHand()
        {
            var ctrl = game.rig.rightHand;
            if (!ctrl) return;
            var anchor = game.spawnPoint
                ? game.spawnPoint.position + Vector3.up * 0.035f
                : game.WorkPoint(game.config.hand04Start, 0.12f);
            transform.SetPositionAndRotation(anchor, ctrl.rotation);
            transform.position += anchor - GrabPoint();
            offset = transform.position - ctrl.position;
        }

        void TickController()
        {
            var ctrl = game.rig.rightHand;
            if (!ctrl) return;
            if (!controllerReady)
            {
                if (input.IsPressed()) return;
                RecenterControllerHand();
                controllerReady = true;
            }
            transform.SetPositionAndRotation(ctrl.position + offset, ctrl.rotation);
            if (input.WasPressedThisFrame() && !held) TryGrab();
            if (held && !input.IsPressed()) Release();
            if (held) held.transform.SetPositionAndRotation(GrabPoint(), transform.rotation);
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
            string kr=number==3?(Hovered?"트리거로 누르기":"고개로 이동"):held?"큐브를 잡고 있음":"그립으로 집기";
            label.text="HAND "+number.ToString("00")+" · "+StatusText+"\n<size=80%>"+kr+"</size>";
            label.transform.position=transform.position+Vector3.up*0.17f;
            if(game.rig.head)label.transform.rotation=Quaternion.LookRotation(label.transform.position-game.rig.head.position,Vector3.up);
        }
    }
}
