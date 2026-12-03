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
            Docked=true;grab.enabled=false;
            var rb=GetComponent<Rigidbody>();rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;
            transform.SetPositionAndRotation(position,Quaternion.identity);
        }
        void Update()
        {
            if(Docked || game==null || !game.TrackingReady || Time.timeScale==0)return;
            if(!grab.isSelected && transform.position.y<0.45f) {
                var rb=GetComponent<Rigidbody>();rb.linearVelocity=rb.angularVelocity=Vector3.zero;
                transform.SetPositionAndRotation(initial,Quaternion.identity);game.CubeDropped();
            }
        }
    }
}
