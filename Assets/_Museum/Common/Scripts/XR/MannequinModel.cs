using System;
using System.Linq;
using UnityEngine;

namespace MuseumOfLies.Common
{
    public sealed class MannequinModel
    {
        public const string AssetPath = "Assets/_Museum/Common/Meshes/마네킹리깅완료.fbx";

        public Transform Root { get; }
        public Transform Head { get; }
        public Transform Hips { get; }
        public Transform[] Arm { get; }
        public Transform[] Forearm { get; }
        public Transform[] Hand { get; }
        public Transform[] Thigh { get; }
        public Transform[] Shin { get; }
        public Transform[] Foot { get; }

        public MannequinModel(GameObject instance, Material material, Vector3 forward)
        {
            Root = instance.transform;
            var transforms = instance.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name) => transforms.First(t => t.name == name ||
                t.name.EndsWith(":" + name, StringComparison.Ordinal) ||
                t.name.EndsWith("_" + name, StringComparison.Ordinal));
            Transform[] Pair(string name) => new[] { Bone("Left" + name), Bone("Right" + name) };
            Head = Bone("Head");
            Hips = Bone("Hips");
            Arm = Pair("Arm");
            Forearm = Pair("ForeArm");
            Hand = Pair("Hand");
            Thigh = Pair("UpLeg");
            Shin = Pair("Leg");
            Foot = Pair("Foot");

            var toe = Bone("LeftToeBase").position - Foot[0].position;
            Root.rotation = Quaternion.FromToRotation(Vector3.ProjectOnPlane(toe, Vector3.up), forward) * Root.rotation;
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.updateWhenOffscreen = true;
                if (material)
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
            }
        }

        public static void Aim(Transform joint, Transform child, Vector3 direction)
        {
            if (direction.sqrMagnitude > 0.000001f)
                joint.rotation = Quaternion.FromToRotation(child.position - joint.position, direction) * joint.rotation;
        }

        public Bounds MeshBounds(Transform space)
        {
            var bounds = new Bounds();
            bool first = true;
            var mesh = new Mesh();
            foreach (var renderer in Root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.BakeMesh(mesh);
                // The FBX mesh transform carries a 100x unit conversion already accounted for by skinning.
                var matrix = space.worldToLocalMatrix *
                    Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                foreach (var vertex in mesh.vertices)
                {
                    var point = matrix.MultiplyPoint3x4(vertex);
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                    else bounds.Encapsulate(point);
                }
            }
            if (Application.isPlaying) UnityEngine.Object.Destroy(mesh);
            else UnityEngine.Object.DestroyImmediate(mesh);
            return bounds;
        }
    }
}
