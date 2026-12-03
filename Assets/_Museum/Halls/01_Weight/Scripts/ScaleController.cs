using System.Linq;
using UnityEngine;

namespace MuseumOfLies.Weight
{
    public sealed class ScaleController : MonoBehaviour
    {
        public WeightSlot[] slots;

        public WeightCube[] ReadSettled() => slots.Select(x => x.Product)
            .Where(x => x && x.Settled).Distinct().ToArray();

        public static int Sum(WeightCube[] goods) => goods.Sum(x => x.Units);
    }
}
