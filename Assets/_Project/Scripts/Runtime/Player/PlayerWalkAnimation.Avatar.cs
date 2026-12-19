using System.Collections.Generic;
using System.Reflection;
using GraveRobbers.Interaction;
using UnityEngine;


namespace GraveRobbers.Player
{
    public partial class PlayerWalkAnimation
    {
        Avatar PoseSourceAvatar()
        {
            if (poseSource == null)
                return null;

            Animator animator = poseSource.GetComponent<Animator>();
            if (animator == null)
                animator = poseSource.GetComponentInChildren<Animator>(true);
            return animator != null ? animator.avatar : null;
        }


        static readonly string[] BoneMap =
        {
            "spine", "Hips",
            "spine.001", "Spine",
            "spine.002", "Chest",
            "spine.003", "UpperChest",
            "spine.004", "Neck",
            "spine.005", "Head",
            "thigh.L", "LeftUpperLeg",
            "shin.L", "LeftLowerLeg",
            "foot.L", "LeftFoot",
            "toe.L", "LeftToes",
            "thigh.R", "RightUpperLeg",
            "shin.R", "RightLowerLeg",
            "foot.R", "RightFoot",
            "toe.R", "RightToes",
            "shoulder.L", "LeftShoulder",
            "upper_arm.L", "LeftUpperArm",
            "forearm.L", "LeftLowerArm",
            "hand.L", "LeftHand",
            "shoulder.R", "RightShoulder",
            "upper_arm.R", "RightUpperArm",
            "forearm.R", "RightLowerArm",
            "hand.R", "RightHand"
        };

        Avatar BuildMatchedAvatar(GameObject visual)
        {
            if (poseSource == null)
                return null;

            GameObject source = Instantiate(poseSource);
            source.SetActive(false);
            try
            {
                MatchPose(visual.transform, source.transform);
                return BuildAvatar(visual, applyTPose: false);
            }
            finally
            {
                Destroy(source);
            }
        }

        static void MatchPose(Transform targetRoot, Transform sourceRoot)
        {
            string[][] chains =
            {
                new[] { "spine", "spine.001", "spine.002", "spine.003", "spine.004", "spine.005", "spine.006" },
                new[] { "shoulder.L", "upper_arm.L", "forearm.L", "hand.L", "hand.L_end" },
                new[] { "shoulder.R", "upper_arm.R", "forearm.R", "hand.R", "hand.R_end" },
                new[] { "thigh.L", "shin.L", "foot.L", "toe.L", "toe.L_end" },
                new[] { "thigh.R", "shin.R", "foot.R", "toe.R", "toe.R_end" }
            };

            for (int c = 0; c < chains.Length; c++)
            {
                string[] chain = chains[c];
                for (int i = 0; i < chain.Length - 1; i++)
                    MatchBone(targetRoot, sourceRoot, chain[i], chain[i + 1]);
            }
        }

        static void MatchBone(Transform targetRoot, Transform sourceRoot, string boneName, string childName)
        {
            Transform sourceBone = FindNamed(sourceRoot, boneName);
            Transform sourceChild = FindNamed(sourceRoot, childName);
            Transform targetBone = FindNamed(targetRoot, boneName);
            Transform targetChild = FindNamed(targetRoot, childName);
            if (sourceBone == null || sourceChild == null || targetBone == null || targetChild == null)
                return;

            Vector3 axis = sourceChild.position - sourceBone.position;
            if (axis.sqrMagnitude < 0.000001f)
                return;

            Vector3 secondary = sourceBone.forward;
            if (Mathf.Abs(Vector3.Dot(secondary.normalized, axis.normalized)) > 0.9f)
                secondary = sourceBone.right;

            Vector3 axisLocal = sourceRoot.InverseTransformDirection(axis);
            Vector3 secondaryLocal = sourceRoot.InverseTransformDirection(secondary);
            PointBone(
                targetBone,
                targetChild,
                targetRoot.TransformDirection(axisLocal),
                targetRoot.TransformDirection(secondaryLocal));
        }

        static Avatar BuildAvatar(GameObject visual, bool applyTPose = true)
        {
            if (applyTPose)
                ApplyTPose(visual.transform);
            var description = new HumanDescription
            {
                human = BuildHumanBones(visual.transform),
                skeleton = BuildSkeleton(visual.transform),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f
            };

            Avatar avatar = AvatarBuilder.BuildHumanAvatar(visual, description);
            if (avatar == null || !avatar.isValid)
            {
                if (avatar != null)
                    Object.Destroy(avatar);
                return null;
            }

            avatar.name = visual.name + "_Avatar";
            return avatar;
        }


        static HumanBone[] BuildHumanBones(Transform root)
        {
            var bones = new List<HumanBone>();
            for (int i = 0; i < BoneMap.Length; i += 2)
            {
                if (FindNamed(root, BoneMap[i]) == null)
                    continue;

                var bone = new HumanBone
                {
                    boneName = BoneMap[i],
                    humanName = BoneMap[i + 1]
                };
                bone.limit.useDefaultValues = true;
                bones.Add(bone);
            }

            return bones.ToArray();
        }

        static SkeletonBone[] BuildSkeleton(Transform root)
        {
            FieldInfo parentField = typeof(SkeletonBone).GetField(
                "parentName",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            var bones = new SkeletonBone[transforms.Length];
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform current = transforms[i];
                var bone = new SkeletonBone
                {
                    name = current.name,
                    position = current.localPosition,
                    rotation = current.localRotation,
                    scale = current.localScale
                };

                if (parentField != null)
                {
                    object boxed = bone;
                    parentField.SetValue(boxed, current == root ? "" : current.parent.name);
                    bone = (SkeletonBone)boxed;
                }

                bones[i] = bone;
            }

            return bones;
        }


    }
}
