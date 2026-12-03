using UnityEngine;

namespace MuseumOfLies.Weight
{
    public enum WeightClass { Light, Medium, Heavy, Extreme }

    /// <summary>
    /// 상품별 체감 무게 표현 (Rigidbody 질량과 무관 — XR에서 물체 위치를 직접 제어하므로 질량만으로는 무게가 느껴지지 않는다).
    /// 실제 추적 손·HMD는 건드리지 않고, 잡은 시점 기준 실제 손 변위에서 가상 물체의 목표 위치를 계산한다.
    /// 모든 값은 과장된 차이를 확인하기 위한 초기 프로토타입 값이며 Quest 3 실기에서 조정한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Museum/Weight Profile")]
    public sealed class WeightProfile : ScriptableObject
    {
        public WeightClass weightClass = WeightClass.Light;

        [Header("독립 효과 스위치")]
        public bool useMovementGain = true;
        public bool useLiftResistance = true;
        public bool useSpeedLimit = true;
        public bool useInertia = true;

        [Header("이동 반응 (잡은 시점 기준 실제 손 변위 × 비율)")]
        [Range(0.05f, 1f)] public float movementGain = 1f;
        [Tooltip("실제 손이 이 높이만큼 올라가야 물체가 바닥에서 떨어진다 (m)")]
        [Range(0f, 0.2f)] public float liftResistanceDistance = 0f;
        [Tooltip("가상 물체 최대 이동 속도 (m/s)")]
        [Range(0.1f, 6f)] public float maxFollowSpeed = 4f;
        [Tooltip("가속 한계 (m/s²)")]
        [Range(0.5f, 60f)] public float acceleration = 40f;
        [Tooltip("감속 한계 (m/s²) — 낮을수록 멈출 때 더 밀린다")]
        [Range(0.5f, 60f)] public float deceleration = 40f;
        [Tooltip("이동 방향 전환 저항 0–1")]
        [Range(0f, 0.9f)] public float inertiaStrength = 0f;
        [Tooltip("회전이 손을 따라오는 속도 (1/s)")]
        [Range(1f, 40f)] public float rotationFollow = 30f;

        [Header("안전")]
        [Tooltip("실제 손과 가상 잡기 지점의 최대 차이 (m). 넘으면 저항을 더하지 않는다")]
        [Range(0.02f, 0.3f)] public float maxHandOffset = 0.03f;

        [Header("양손 · 끌기")]
        [Tooltip("양손으로 잡았을 때 이동 비율·속도에 곱하고 들어 올리기 저항을 나눈다")]
        [Range(1f, 6f)] public float twoHandMultiplier = 1f;
        [Tooltip("한 손으로는 들 수 없고 작업대 위에서 밀거나 끌어야 한다")]
        public bool oneHandDragOnly;
        [Tooltip("작업대 위에서 끌 때 수평 이동 비율 감소 0–1")]
        [Range(0f, 0.9f)] public float dragResistance = 0f;

        [Header("피드백")]
        [Range(0f, 1f)] public float hapticAmplitude = 0.1f;
        [Range(0.01f, 0.2f)] public float hapticDuration = 0.02f;
        public AudioClip impactAudioClip;
        [Tooltip("잡을 때 소리 (없으면 상품 프리팹의 소리)")]
        public AudioClip grabAudioClip;
        [Range(0.5f, 1.5f)] public float impactPitch = 1f;
        [Range(0f, 1f)] public float impactVolume = 0.5f;

        [Header("환경 반응")]
        [Tooltip("배송 플랫폼이 눌리는 깊이 (m)")]
        [Range(0f, 0.04f)] public float platformSink = 0.002f;
        [Tooltip("작업대에 내려놓을 때 작업대의 미세한 흔들림 (m)")]
        [Range(0f, 0.015f)] public float benchImpact = 0f;

        public float Gain => useMovementGain ? movementGain : 1f;
        public float Lift => useLiftResistance ? liftResistanceDistance : 0f;
        public float Speed => useSpeedLimit ? maxFollowSpeed : 6f;
        public float Inertia => useInertia ? inertiaStrength : 0f;

        /// <summary>RESEARCH MODE: 기준 프로필의 모든 감각 단서(소리·햅틱·관성·환경)를 그대로 두고 한 가지 변수만 이 프로필 값으로 바꾼 런타임 복사본.</summary>
        public static WeightProfile ResearchVariant(WeightProfile baseline, WeightProfile condition, WeightResearchVariable variable)
        {
            var p = Instantiate(baseline);
            p.name = $"{baseline.name}+{variable}:{condition.name}";
            p.weightClass = condition.weightClass;
            switch (variable)
            {
                case WeightResearchVariable.MovementGain: p.movementGain = condition.movementGain; p.useMovementGain = true; break;
                case WeightResearchVariable.LiftResistance: p.liftResistanceDistance = condition.liftResistanceDistance; p.useLiftResistance = true; break;
                case WeightResearchVariable.MaxFollowSpeed: p.maxFollowSpeed = condition.maxFollowSpeed; p.useSpeedLimit = true; break;
            }
            p.maxHandOffset = Mathf.Max(baseline.maxHandOffset, condition.maxHandOffset);   // safety bound only
            p.oneHandDragOnly = false;
            return p;
        }

        /// <summary>프로필이 없는 기존 데이터(movementRatio만 있음)용 런타임 프로필.</summary>
        public static WeightProfile FromLegacyRatio(float ratio)
        {
            var p = CreateInstance<WeightProfile>();
            p.name = $"Legacy_{ratio:0.00}";
            p.weightClass = ratio >= 0.9f ? WeightClass.Light : ratio >= 0.5f ? WeightClass.Medium : WeightClass.Heavy;
            p.movementGain = ratio; p.maxHandOffset = 0.10f;
            return p;
        }
    }

    public enum WeightResearchVariable { MovementGain, LiftResistance, MaxFollowSpeed }
}
