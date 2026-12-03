using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 유혹 이벤트 공통 (기획서 04 §15.5). 도전 경과 시간이 ScheduledTime에 도달하면 Fire.
    /// 초기화 시 ResetEvent로 원래 상태로 정리되고, 다음 도전에서 스케줄이 다시 시작된다.
    /// 접촉 대상(contacts)이 만져지면 OnInteracted로 "실제 조작 결과"를 짧게 보여 준 뒤 초기화된다.
    /// </summary>
    public abstract class TemptationEvent : MonoBehaviour
    {
        public enum EventType { System, Visual, Auditory, Social, Reward, Unknown }

        public string id = "event";
        public string displayName = "이벤트";
        public EventType type = EventType.Visual;
        [Tooltip("Seconds into the attempt (prototype value — tune on device)")]
        public float triggerTime = 30f;
        [Tooltip("Included in condition A (timer + basic guidance only)")]
        public bool inMinimalCondition = false;
        [Tooltip("Exhibit mode: its time is shuffled with the other shuffle events every attempt")]
        public bool shuffleInExhibit = false;
        [Tooltip("Objects whose touch resets the attempt (may be empty)")]
        public Temptation[] contacts = new Temptation[0];

        public bool Fired { get; protected set; }
        public float ScheduledTime { get; set; }

        DoNothingGame _game;
        protected DoNothingGame Game => _game != null ? _game : (_game = FindFirstObjectByType<DoNothingGame>());

        protected virtual void Awake()
        {
            ScheduledTime = triggerTime;
            foreach (var c in contacts) if (c) c.owner = this;
            ResetEvent();
        }

        public void Fire()
        {
            if (Fired) return;
            Fired = true;
            OnFire();
        }

        protected abstract void OnFire();

        /// <summary>Back to the hidden / initial state. Must set Fired = false.</summary>
        public abstract void ResetEvent();

        /// <summary>The player touched one of our objects: show the real result. Returns seconds to show it before the reset finishes.</summary>
        public virtual float OnInteracted(Temptation t) => 0.8f;
    }
}
