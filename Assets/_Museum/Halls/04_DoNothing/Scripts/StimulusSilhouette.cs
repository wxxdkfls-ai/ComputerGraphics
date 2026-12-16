using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 이벤트 05 — 측면 관찰창 너머의 인간형 실루엣. 기존 마네킹 모델을 어둡게, 뒤에서 비추는 젖빛 창 사이를 천천히 가로지른다.
    /// 창 바깥 부분은 벽판(fascia)에 가려진다. 플레이어에게 다가오거나 멈춰 서지 않는다.
    /// </summary>
    public class StimulusSilhouette : MonoBehaviour
    {
        public Transform figure;
        public Transform from, to;                 // 창 양옆 바깥(가려진 곳)
        [Tooltip("가로지르는 시간 (s)")] public float crossSeconds = 4f;
        public AudioSource steps;

        float _t = -1f, _dur;
        public bool Active => _t >= 0f;

        void Awake() { if (figure) figure.gameObject.SetActive(false); if (steps && !steps.clip) steps.clip = DoNothingSfx.Steps(); }

        public void Pass(float seconds)
        {
            _dur = seconds > 0f ? seconds : crossSeconds; _t = 0f;
            if (figure) { figure.gameObject.SetActive(true); figure.position = from.position; figure.rotation = Quaternion.LookRotation(to.position - from.position); }
            if (steps) steps.Play();
        }

        public void Stop() { _t = -1f; if (figure) figure.gameObject.SetActive(false); if (steps) steps.Stop(); }

        void Update()
        {
            if (_t < 0f || !figure) return;
            _t += Time.deltaTime;
            float u = Mathf.Clamp01(_t / _dur);
            var p = Vector3.Lerp(from.position, to.position, u);
            p.y += Mathf.Abs(Mathf.Sin(u * Mathf.PI * 7f)) * 0.012f;   // 걸음
            figure.position = p;
            if (u >= 1f) Stop();
        }
    }
}
