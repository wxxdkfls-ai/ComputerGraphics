#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using MuseumOfLies.Common;
namespace MuseumOfLies.Body
{
    /// <summary>
    /// 장치 스위치 — A: 전원 유지(HAND 01 왼손) · B: 조립 장치 활성화(HAND 02 오른손).
    /// 고정된 기존 손이 있는 동안 계속 켜져 있다 (모델만이 아니라 실제 활성 상태와 연동).
    /// </summary>
    public class BodyHoldSwitch : MonoBehaviour
    {
        public BodyGame game;
        public Transform contact,cap;
        public Renderer lamp;
        public Material off,on;
        public TMP_Text label;
        public string switchId="A";
        public string title="POWER HOLD · 전원 유지";
        public bool awaitingLock;   // 지금 이 스위치에 손을 고정해야 하는 단계인지 (안내 문구용)
        public int HeldBy {get;private set;}
        public float HeldSeconds {get;private set;}
        int lockedBy; float progress=-1f; int progressHand;
        public void SetLocked(int hand,bool locked)
        {
            if(locked){lockedBy=hand;game.Log("switch_lock",switchId+";hand="+hand);}
            else if(lockedBy==hand){lockedBy=0;game.Log("switch_unlock",switchId+";hand="+hand);}
            HeldBy=lockedBy;   // 고정 즉시 장치 상태에 반영
        }
        public void SetLockProgress(int hand,float p){progress=p;progressHand=hand;}
        public void Tick()
        {
            HeldBy=lockedBy;
            if(HeldBy>0)HeldSeconds+=Time.deltaTime;
            if(lamp)lamp.sharedMaterial=HeldBy>0?on:off;
            if(cap)cap.localPosition=new Vector3(0,HeldBy>0?-0.012f:0,0);
            string hand=switchId=="A"?"왼손":"오른손";
            if(label)label.text=title+"\n"+(HeldBy>0?"HAND "+HeldBy.ToString("00")+" · LOCKED":progress>=0?$"{hand} 고정 중 · {Mathf.RoundToInt(progress*100)}%":awaitingLock?$"{hand}을 올리고 그립 유지 → 고정":"OFF");
            progress=-1f;
        }
    }
}
#endif
