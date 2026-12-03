using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
namespace MuseumOfLies.Body
{
    /// <summary>Independent world-space hand. Raw HMD/controller transforms are read, never written.</summary>
    public class BodyExtraHand : MonoBehaviour
    {
        public enum HandState { Inactive, Idle, Controlling, Locked, Interacting, Returning, Removed }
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
        Vector3 anchorMid, anchorPosition;
        bool held;
        public void Initialize()
        {
            input=new InputAction("BodyHand"+number,InputActionType.Button);
            input.AddBinding(number==3?"<XRController>{LeftHand}/primaryButton":"<XRController>{RightHand}/primaryButton");
            input.AddBinding(number==3?"<Keyboard>/q":"<Keyboard>/e");
            input.Enable();
            SetRegistered(false,false);
        }
        void OnDestroy(){input?.Dispose();}
        public void SetRegistered(bool active,bool removed=false)
        {
            Registered=active;State=active?HandState.Idle:removed?HandState.Removed:HandState.Inactive;
            held=false;
            if(model)model.gameObject.SetActive(active);
            if(label)label.gameObject.SetActive(active);
        }
        public void ResetHand()
        {
            State=Registered?HandState.Idle:HandState.Inactive;held=false;
            transform.position=new Vector3(number==3?-0.2f:0.2f,game.config.workspaceMin.y,0.7f);
            game.Log("extra_reset",number.ToString());
        }
        public void Tick(bool trackingValid)
        {
            if(input==null)return;
            if(!Registered) {
                if(game.IsRetest && input.WasPressedThisFrame())game.RecordRemovedInput(number);
                return;
            }
            if(!trackingValid)return; // preserve last safe pose; do not release a switch due to tracking loss
            if(Locked)LockSeconds+=Time.deltaTime;
            bool down=input.IsPressed();
            if(game.config.researchAutomaticHands && game.mode==BodyGame.Mode.Research) {
                var target=number==3?game.switchA:game.switchB;
                transform.position=Vector3.Lerp(transform.position,target.contact.position,1-Mathf.Exp(-game.config.handSpeed*Time.deltaTime));
                State=HandState.Interacting;
                return;
            }
            if(down && !held) {
                State=HandState.Controlling;
                anchorMid=Midpoint();anchorPosition=transform.position;
                game.Log("hand_control_start",number.ToString());
            }
            if(down) {
                ControlSeconds+=Time.deltaTime;
                Vector3 target=number==3?HeadTarget():anchorPosition+(Midpoint()-anchorMid)*game.config.midpointGain;
                var min=game.config.workspaceMin;var max=game.config.workspaceMax;
                target=new Vector3(Mathf.Clamp(target.x,min.x,max.x),min.y,Mathf.Clamp(target.z,min.z,max.z));
                transform.position=Vector3.Lerp(transform.position,target,1-Mathf.Exp(-game.config.handSpeed*Time.deltaTime));
                State=HandState.Controlling;
            }
            if(!down && held) {
                State=HandState.Locked;LockCount++;
                game.Log("hand_lock",number+";pos="+transform.position.ToString("F3"));game.PlayConfirm();
            }
            held=down;
            if(label)label.text="HAND "+number.ToString("00")+" · "+(Locked?"고정 / LOCKED":State==HandState.Controlling?"조작 중":"대기");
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
