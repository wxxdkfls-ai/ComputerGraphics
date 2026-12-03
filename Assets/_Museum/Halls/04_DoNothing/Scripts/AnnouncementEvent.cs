using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 시설 안내 방송 / 정면 디스플레이 문구. 선택적으로 빨간 버튼 표시를 바꾸거나(보상 제안, 마지막 확인) 상자 뚜껑을 살짝 들어 올린다.
    /// </summary>
    public class AnnouncementEvent : TemptationEvent
    {
        public AudioClip clip;
        [TextArea] public string displayText;
        public RedButtonEvent button;
        public RedButtonEvent.Mode buttonMode = RedButtonEvent.Mode.Normal;
        [TextArea] public string buttonLabel;
        public PackageEvent peekPackage;

        protected override void OnFire()
        {
            Game.Announce(clip, displayText);
            if (button && buttonMode != RedButtonEvent.Mode.Normal) button.SetMode(buttonMode, buttonLabel);
            if (peekPackage) peekPackage.Peek();
        }

        public override void ResetEvent() { Fired = false; }
    }
}
