using TMPro;
using UnityEngine;
using MuseumOfLies.Common;
namespace MuseumOfLies.Body
{
    public class BodyHoldSwitch : MonoBehaviour
    {
        public BodyGame game;
        public Transform contact,cap;
        public Renderer lamp;
        public Material off,on;
        public TMP_Text label;
        public string switchId="A";
        public int HeldBy {get;private set;}
        public float HeldSeconds {get;private set;}
        public void Tick()
        {
            int hand=0;
            foreach(var extra in new[]{game.third,game.fourth})
                // HAND 04는 위를 지나가는 것만으로는 켜지지 않는다 — A로 눌러 고정했을 때만 유지로 인정
                if(extra.Registered && (extra.number!=4 || extra.State==BodyExtraHand.HandState.Locked || extra.State==BodyExtraHand.HandState.Interacting)
                   && Vector3.Distance(extra.transform.position,contact.position)<game.config.switchRadius) {hand=extra.number;break;}
            if(hand==0) {
                if(Vector3.Distance(game.rig.leftHand.position,contact.position)<0.09f)hand=1;
                else if(Vector3.Distance(game.rig.rightHand.position,contact.position)<0.09f)hand=2;
            }
            if(hand!=HeldBy)game.Log("switch",switchId+";hand="+hand);
            HeldBy=hand;
            if(hand>0)HeldSeconds+=Time.deltaTime;
            if(lamp)lamp.sharedMaterial=hand>0?on:off;
            if(cap)cap.localPosition=new Vector3(0,hand>0?-0.012f:0,0);
            bool hover=hand==0 && switchId=="B" && game.fourth && game.fourth.Registered && game.fourth.Hovering;
            if(label)label.text="SWITCH "+switchId+"\n"+(hand>0?"HAND "+hand.ToString("00")+" · ON":hover?"HAND 04 · A로 누르기":"유지 필요 · OFF");
        }
    }
}
