using System.Collections.Generic;
using System.Reflection;
using GraveRobbers.Interaction;
using UnityEngine;


namespace GraveRobbers.Player
{
    public partial class PlayerWalkAnimation
    {
        static void ApplyTPose(Transform root)
        {
            Vector3 up = root.up;
            Vector3 forward = root.forward;
            Vector3 left = -root.right;
            Vector3 right = root.right;
            Vector3 down = -up;

            PointChain(root, new[] { "spine", "spine.001", "spine.002", "spine.003", "spine.004", "spine.005", "spine.006" }, up);

            Vector3 leftReach = (left + forward * 0.12f).normalized;
            Vector3 rightReach = (right + forward * 0.12f).normalized;
            PointBone(FindNamed(root, "shoulder.L"), FindNamed(root, "upper_arm.L"), left, up);
            PointBone(FindNamed(root, "upper_arm.L"), FindNamed(root, "forearm.L"), left, up);
            PointBone(FindNamed(root, "forearm.L"), FindNamed(root, "hand.L"), leftReach, up);
            PointBone(FindNamed(root, "hand.L"), FindNamed(root, "hand.L_end"), leftReach, up);

            PointBone(FindNamed(root, "shoulder.R"), FindNamed(root, "upper_arm.R"), right, up);
            PointBone(FindNamed(root, "upper_arm.R"), FindNamed(root, "forearm.R"), right, up);
            PointBone(FindNamed(root, "forearm.R"), FindNamed(root, "hand.R"), rightReach, up);
            PointBone(FindNamed(root, "hand.R"), FindNamed(root, "hand.R_end"), rightReach, up);

            // Aim only lines the bone up with its child. Rigify leaves the toe rolled
            // about 180 degrees off the foot, so the humanoid T-pose keeps that twist
            // and the walk cycle rolls the left ankle. The hint puts the knee forward
            // and the top of the foot up after the aim.
            PointBone(FindNamed(root, "thigh.L"), FindNamed(root, "shin.L"), (down + left * 0.06f).normalized, forward);
            PointBone(FindNamed(root, "shin.L"), FindNamed(root, "foot.L"), (down + forward * 0.18f).normalized, forward);
            PointBone(FindNamed(root, "foot.L"), FindNamed(root, "toe.L"), forward, up);
            PointBone(FindNamed(root, "toe.L"), FindNamed(root, "toe.L_end"), forward, up);

            PointBone(FindNamed(root, "thigh.R"), FindNamed(root, "shin.R"), (down + right * 0.06f).normalized, forward);
            PointBone(FindNamed(root, "shin.R"), FindNamed(root, "foot.R"), (down + forward * 0.18f).normalized, forward);
            PointBone(FindNamed(root, "foot.R"), FindNamed(root, "toe.R"), forward, up);
            PointBone(FindNamed(root, "toe.R"), FindNamed(root, "toe.R_end"), forward, up);
        }

        static void PointChain(Transform root, string[] names, Vector3 direction)
        {
            for (int i = 0; i < names.Length - 1; i++)
                PointBone(FindNamed(root, names[i]), FindNamed(root, names[i + 1]), direction);
        }

        static void PointBone(Transform bone, Transform child, Vector3 desiredDirection)
        {
            PointBone(bone, child, desiredDirection, Vector3.zero);
        }

        static void PointBone(Transform bone, Transform child, Vector3 desiredDirection, Vector3 twistHint)
        {
            if (bone == null || child == null)
                return;

            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude < 0.000001f || desiredDirection.sqrMagnitude < 0.000001f)
                return;

            Vector3 reference = Vector3.ProjectOnPlane(twistHint, current);
            bool hasTwist = reference.sqrMagnitude > 0.000001f;
            Vector3 localReference = Vector3.zero;
            if (hasTwist)
                localReference = Quaternion.Inverse(bone.rotation) * reference.normalized;

            bone.rotation = Quaternion.FromToRotation(current, desiredDirection) * bone.rotation;
            if (!hasTwist)
                return;

            Vector3 axis = child.position - bone.position;
            Vector3 have = Vector3.ProjectOnPlane(bone.rotation * localReference, axis);
            Vector3 want = Vector3.ProjectOnPlane(twistHint, axis);
            if (have.sqrMagnitude < 0.000001f || want.sqrMagnitude < 0.000001f)
                return;

            bone.rotation = Quaternion.FromToRotation(have, want) * bone.rotation;
        }


        static Transform FindNamed(Transform root, string boneName)
        {
            if (root.name == boneName)
                return root;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindNamed(root.GetChild(i), boneName);
                if (found != null)
                    return found;
            }

            return null;
        }

        void RestorePose()
        {
            if (_bones == null)
                return;

            for (int i = 0; i < _bones.Length; i++)
            {
                Transform bone = _bones[i];
                if (bone == null)
                    continue;

                bone.localPosition = _localPositions[i];
                bone.localRotation = _localRotations[i];
                bone.localScale = _localScales[i];
            }
        }

    }
}
