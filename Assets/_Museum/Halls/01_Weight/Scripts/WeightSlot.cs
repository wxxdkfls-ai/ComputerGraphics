using UnityEngine;

namespace MuseumOfLies.Weight
{
    public enum WeightStation { Incoming, Scale, Sort, Pack, Delivery, Inspect, Ship }

    public sealed class WeightSlot : MonoBehaviour
    {
        public WeightStation station;
        [Min(0.04f)] public float radius = 0.12f;
        [Min(0.04f)] public float releaseHeight = 0.34f;
        public WeightCube Product { get; internal set; }

        internal bool CanReceive(Vector3 center, float bottom)
        {
            var delta = center - transform.position;
            float gap = bottom - transform.position.y;
            return !Product && gap >= -0.035f && gap <= releaseHeight &&
                delta.x * delta.x + delta.z * delta.z <= radius * radius;
        }
    }
}
