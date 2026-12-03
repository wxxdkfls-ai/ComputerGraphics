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
        public Vector3 workspaceMin=new Vector3(-1.1f,1.005f,0.45f);
        public Vector3 workspaceMax=new Vector3(1.1f,1.005f,1.45f);
        [Tooltip("Development research condition only. Never moves a hand in normal Visitor mode.")]
        public bool researchAutomaticHands;
    }
}
