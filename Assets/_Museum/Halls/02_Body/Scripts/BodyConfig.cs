using UnityEngine;
namespace MuseumOfLies.Body
{
    [CreateAssetMenu(menuName="Museum/Body configuration")]
    public class BodyConfig : ScriptableObject
    {
        public float snapRadius=0.14f;
        public float snapHoldSeconds=0.3f;
        public float handSpeed=18f;
        public float headGain=1f;
        public float midpointGain=2.2f;
        public float switchRadius=0.115f;
        public int practiceTrials=2;
        public float poseSampleInterval=0.2f;
        public int maxCubes=6;
        public Vector3 workspaceMin=new Vector3(-0.9f,1.005f,0.30f);
        public Vector3 workspaceMax=new Vector3(0.9f,1.005f,0.98f);
        [Header("HAND 03 — 고개 + 왼쪽 트리거")]
        [Tooltip("고개 떨림 보간 시간(초)")] public float hand03Smoothing=0.12f;
        [Tooltip("버튼 중심과의 수평 거리 — 이 안이면 그 버튼을 가리킨 것으로 본다")] public float hand03ButtonRadius=0.065f;
        [Header("HAND 04 — 오른쪽 컨트롤러 + 오프셋 · 그립 집기")]
        public float hand04GrabRadius=0.11f;
        [Header("(이전 조이스틱 방식 — 미사용)")]
        [Tooltip("이동 속도 m/s")] public float hand04Speed=0.45f;
        public float hand04DeadZone=0.15f;
        [Tooltip("위치 보간 시간(초) — 미끄러짐 없이 부드럽게")] public float hand04Smoothing=0.08f;
        [Tooltip("평소 작업대(스위치 접점) 위 높이 = 누르기 이동 거리")] public float hand04HoverHeight=0.045f;
        public float hand04PressSeconds=0.15f;
        [Tooltip("작업대 로컬 XZ 이동 범위 — 스위치 B 주변, 큐브 적층·생성 영역과 앞쪽 버튼 줄은 침범하지 않음")]
        public Vector2 hand04Min=new Vector2(0.30f,0.45f);
        public Vector2 hand04Max=new Vector2(0.90f,0.95f);
        public Vector2 hand04Start=new Vector2(0.62f,0.50f);
        [Tooltip("스위치 중심과의 수평 거리 — 이 안에서 A를 누르면 스위치를 누르고 고정")] public float hand04TargetRadius=0.09f;
        [Tooltip("HAND 04 지급 시 조작 모드를 자동으로 켠다 (해제는 오른쪽 스틱 누르기)")] public bool hand04AutoControlOnIssue=true;
        [Tooltip("Development research condition only. Never moves a hand in normal Visitor mode.")]
        public bool researchAutomaticHands;
    }
}
