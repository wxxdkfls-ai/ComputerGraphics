#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
namespace MuseumOfLies.Body
{
    public class BodyCube : MonoBehaviour
    {
        public BodyGame game;
        public int colorIndex;
        public XRGrabInteractable grab;
        public bool Docked {get;private set;}
        public bool nearSlot;
        Vector3 initial;
        public int LastHand {get;private set;}
        /// <summary>HAND 04가 직접 잡고 있는 중 (XR 잡기와 별개 — 오른쪽 컨트롤러 입력은 HAND 04로만 간다)</summary>
        public bool HeldByExtra {get;private set;}
        public bool Held=>HeldByExtra || (grab && grab.isSelected);
        public void SetHeldByExtra(bool held,int hand)
        {
            HeldByExtra=held;
            var rb=GetComponent<Rigidbody>();
            if(held){LastHand=hand;game.CubeGrab(hand);rb.isKinematic=true;grab.enabled=false;}
            else if(!Docked){rb.isKinematic=false;rb.linearVelocity=rb.angularVelocity=Vector3.zero;grab.enabled=true;}
        }
        void Start()
        {
            initial=transform.position;
            grab.selectEntered.AddListener(e=>{
                var tr=e.interactorObject.transform;
                LastHand=tr.IsChildOf(game.rig.leftHand)?1:tr.IsChildOf(game.rig.rightHand)?2:0;
                game.CubeGrab(LastHand);
            });
        }
        public void Dock(Vector3 position)
        {
            Docked=true;HeldByExtra=false;grab.enabled=false;
            var rb=GetComponent<Rigidbody>();rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;
            transform.SetPositionAndRotation(position,Quaternion.identity);
        }
        void Update()
        {
            if(Docked || game==null || !game.TrackingReady || Time.timeScale==0)return;
            if(!Held && transform.position.y<0.45f) {
                var rb=GetComponent<Rigidbody>();rb.linearVelocity=rb.angularVelocity=Vector3.zero;
                transform.SetPositionAndRotation(initial,Quaternion.identity);game.CubeDropped();
            }
        }
    }
}
#endif
