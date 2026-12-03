using System;
using UnityEngine;

namespace MuseumOfLies.Weight
{
    public enum WeightRule { Target, Sort, Any }
    public enum WeightProductType { Paper, Wood, Metal, Unknown, Empty, Parcel }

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
