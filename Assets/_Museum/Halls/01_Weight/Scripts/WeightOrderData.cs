using System;
using UnityEngine;

namespace MuseumOfLies.Weight
{
    public enum WeightRule { Target, Sort, Any }
    public enum WeightProductType { Paper, Wood, Metal, Unknown, Empty, Parcel, Practice, Plastic, Special }

    /// <summary>기획서 01 §8 단계: 튜토리얼 → 기본 감별 → 일반 주문 → 특수 상품 → 최종 정렬.</summary>
    public enum WeightStage { Tutorial, Basic, Standard, Special, Final }

    [CreateAssetMenu(menuName = "Museum/Weight Order")]
    public sealed class WeightOrderData : ScriptableObject
    {
        [Serializable]
        public sealed class Product
        {
            public string objectId;
            public WeightCube prefab;
            [Min(0)] public int units;
            [Range(0.1f, 1f)] public float movementRatio = 1f;
        }

        [Header("Spec stage (기획서 01)")]
        public WeightStage stage = WeightStage.Standard;
        [Tooltip("Products to ship (1 for single orders, 3 for the final sort)")]
        [Min(1)] public int shipCount = 1;
        [Tooltip("Identical products: same look/sound/mass — only the movement ratio differs")]
        public bool identical;

        public string orderId;
        public string title;
        [TextArea] public string request;
        public string goal;
        public WeightRule rule;
        [Min(1)] public int minimumItems = 1;
        [Min(1)] public int maximumItems = 1;
        [Min(0)] public int targetUnits;
        public bool shuffle;
        public bool showEmptyGraphic;
        public Product[] products;

        public bool Accepts(int count, int units) =>
            count >= minimumItems && count <= maximumItems &&
            (rule != WeightRule.Target || units == targetUnits);
    }
}
