using UnityEditor;
using UnityEngine;

namespace GraveRobbers.Editor
{
    // These four rigs have a single bone per hand. Bend the fingertips in bind space
    // at import time so runtime meshes can stay non-readable.
    sealed class CarryHandImporter : AssetPostprocessor
    {
        void OnPostprocessModel(GameObject root)
        {
            if (assetPath != "Assets/Idle.fbx" &&
                assetPath != "Assets/Floreswa/Models/male01_2.fbx" &&
                assetPath != "Assets/Floreswa/Models/male02_1.fbx" &&
                assetPath != "Assets/Floreswa/Models/male03_1.fbx")
                return;

            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = skin.sharedMesh;
                var bones = skin.bones;
                var bind = mesh.bindposes;
                var vertices = mesh.vertices;
                var weights = mesh.boneWeights;
                var delta = new Vector3[vertices.Length];
                if (weights.Length != vertices.Length)
                    continue;

                for (int b = 0; b < bones.Length; b++)
                {
                    var hand = bones[b];
                    if (!hand || (hand.name != "hand.R" && hand.name != "hand.L"))
                        continue;
                    var end = hand.Find(hand.name + "_end");
                    if (!end)
                        continue;
                    Vector3 finger = end.localPosition.normalized;
                    Vector3 inward = hand.name == "hand.R" ? Vector3.right : Vector3.left;
                    float length = end.localPosition.magnitude;
                    float start = length * .52f;
                    float radius = length * .23f;
                    Matrix4x4 inverse = bind[b].inverse;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        if (weights[i].boneIndex0 != b)
                            continue;
                        Vector3 p = bind[b].MultiplyPoint3x4(vertices[i]);
                        float arc = Vector3.Dot(p, finger) - start;
                        if (arc <= 0)
                            continue;
                        float angle = arc / radius;
                        float r = radius - Vector3.Dot(p, inward);
                        Vector3 offset = finger * (r * Mathf.Sin(angle) - arc)
                            + inward * (r * (1 - Mathf.Cos(angle)));
                        delta[i] = inverse.MultiplyVector(offset);
                    }
                }
                mesh.AddBlendShapeFrame("CarryCurl", 100, delta, null, null);
            }
        }
    }
}
