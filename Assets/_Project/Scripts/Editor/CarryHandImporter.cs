using UnityEditor;
using UnityEngine;

namespace GraveRobbers.Editor
{
    // These four rigs have a single bone per hand. Bend the fingertips in bind space
    // at import time so runtime meshes can stay non-readable.
    sealed class CarryHandImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 10;

        void OnPostprocessModel(GameObject root)
        {
            if (assetPath != "Assets/_Project/Animation/Characters/Locomotion/Idle.fbx" &&
                assetPath != "Assets/ThirdParty/Floreswa/Models/male01_2.fbx" &&
                assetPath != "Assets/ThirdParty/Floreswa/Models/male02_1.fbx" &&
                assetPath != "Assets/ThirdParty/Floreswa/Models/male03_1.fbx")
                return;

            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = skin.sharedMesh;
                var bones = skin.bones;
                var bind = mesh.bindposes;
                var vertices = mesh.vertices;
                var weights = mesh.boneWeights;
                var left = new Vector3[vertices.Length];
                var right = new Vector3[vertices.Length];
                var trigger = new Vector3[vertices.Length];
                var shaft = new Vector3[vertices.Length];
                var hilt = new Vector3[vertices.Length];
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
                    var delta = hand.name == "hand.L" ? left : right;
                    Vector3 inward = hand.name == "hand.R" ? Vector3.right : Vector3.left;
                    Vector3 indexSide = Vector3.Cross(inward, finger).normalized;
                    float length = end.localPosition.magnitude;
                    float start = length * .52f;
                    float radius = length * .23f;
                    Matrix4x4 inverse = bind[b].inverse;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        if (weights[i].boneIndex0 != b)
                            continue;
                        Vector3 p = bind[b].MultiplyPoint3x4(vertices[i]);
                        if (delta == right)
                        {
                            // Close around the 50 mm leather wrap. The thumb curls in opposition.
                            float along = Vector3.Dot(p, finger) / length;
                            float depth = Vector3.Dot(p, inward) / length;
                            float lateral = Vector3.Dot(p, indexSide) / length;
                            bool thumb = depth > .065f && lateral > .15f;
                            float alongGrip = along - .45f;
                            if (alongGrip > 0 || thumb)
                            {
                                // The thumb runs along the positive index side. Wrap from
                                // base to tip, retaining its thickness outside the fingers.
                                float bend = thumb ? -Mathf.Lerp(1.12f, 3.04f, Mathf.InverseLerp(.25f,.68f,along))
                                    : Mathf.Min(alongGrip / .151f, 4.22f);
                                float ring = thumb ? Mathf.Clamp(.24f + .72f*(.34f*along-depth), .16f, .30f)
                                    : Mathf.Max(.145f,.202f-depth*.9f);
                                hilt[i] = inverse.MultiplyVector(length * (
                                    finger * (ring * Mathf.Sin(bend) - alongGrip) +
                                    inward * (.18f - depth - ring * Mathf.Cos(bend))));
                            }
                        }
                        if (delta == left)
                        {
                            // Match the wrist offset used by CarryGrip on the 46 mm wrapped shaft.
                            float distance = Vector3.Dot(p, finger) - length * .44f;
                            if (distance > 0f)
                            {
                                float centre = length * .16f;
                                float depth = Vector3.Dot(p, inward);
                                float bend = Mathf.Min(distance / (length * .165f), 3.85f);
                                float ring = Mathf.Max(.132f * length, .145f * length - depth * .8f);
                                // The thumb approaches from the opposite side of the shaft.
                                if (depth > .065f * length && Vector3.Dot(p, indexSide) < -.2f * length)
                                {
                                    bend = -Mathf.Clamp(depth / length * 8f, .35f, 2.4f);
                                    ring = length * .17f;
                                }
                                shaft[i] = inverse.MultiplyVector(
                                    finger * (ring * Mathf.Sin(bend) - distance) +
                                    inward * (centre - depth - ring * Mathf.Cos(bend)));
                            }
                        }
                        float arc = Vector3.Dot(p, finger) - start;
                        if (arc <= 0)
                            continue;
                        float angle = arc / radius;
                        float r = radius - Vector3.Dot(p, inward);
                        Vector3 offset = finger * (r * Mathf.Sin(angle) - arc)
                            + inward * (r * (1 - Mathf.Cos(angle)));
                        delta[i] = inverse.MultiplyVector(offset);
                        if (delta == right)
                        {
                            // Additive correction over CarryCurlR. Leave the middle fingers on the grip.
                            float side = Vector3.Dot(p, indexSide) / length;
                            float index = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.055f, .145f, side));
                            // Preserve finger length as the index curls around a wider arc.
                            float bend = angle * .56f;
                            float indexRadius = radius / .56f - Vector3.Dot(p, inward);
                            Vector3 relaxed = finger * (indexRadius * Mathf.Sin(bend) - arc)
                                + inward * (indexRadius * (1f - Mathf.Cos(bend)))
                                + indexSide * (.035f * length * Mathf.Clamp01(arc / radius));
                            trigger[i] = inverse.MultiplyVector(relaxed - offset) * index;
                        }
                    }
                }
                mesh.AddBlendShapeFrame("CarryCurlL", 100, left, null, null);
                mesh.AddBlendShapeFrame("CarryCurlR", 100, right, null, null);
                mesh.AddBlendShapeFrame("TriggerIndexR", 100, trigger, null, null);
                mesh.AddBlendShapeFrame("ShovelGripL", 100, shaft, null, null);
                mesh.AddBlendShapeFrame("HiltGripR", 100, hilt, null, null);
            }
        }
    }
}
