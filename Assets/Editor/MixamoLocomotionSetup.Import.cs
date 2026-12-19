using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GraveRobbers.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace GraveRobbers.Editor
{
    public static partial class MixamoLocomotionSetup
    {
        static void ConfigureHuman(string path)
        {
            // Motion-only Mixamo files have no skinned mesh. Without preserving the
            // hierarchy Unity strips the Rigify bones, so the Hips transform is missing.
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            importer.importAnimation = true;
            HumanDescription cleared = importer.humanDescription;
            cleared.human = new HumanBone[0];
            cleared.skeleton = new SkeletonBone[0];
            importer.humanDescription = cleared;
            importer.SaveAndReimport();

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            bool hasSpine = FindNamed(model.transform, "spine") != null;
            importer = (ModelImporter)AssetImporter.GetAtPath(path);
            HumanDescription description = importer.humanDescription;
            if (hasSpine)
            {
                description.human = RigifyMap();
                description.skeleton = BuildSkeleton(model);
                importer.autoGenerateAvatarMappingIfUnspecified = false;
            }
            else
            {
                description.human = new HumanBone[0];
                description.skeleton = new SkeletonBone[0];
                importer.autoGenerateAvatarMappingIfUnspecified = true;
                Debug.LogWarning(path + " has no spine bone after generic import.");
            }

            importer.humanDescription = description;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.sourceAvatar = null;
            importer.preserveHierarchy = true;
            importer.importAnimation = true;
            ApplyClipSettings(importer);
            importer.SaveAndReimport();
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

        static void ConfigureClipToIdlePose(string path, bool loop, bool bakeHeight)
        {
            Dictionary<string, SkeletonBone> idlePose = IdlePose();
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            importer.importAnimation = true;
            HumanDescription cleared = importer.humanDescription;
            cleared.human = new HumanBone[0];
            cleared.skeleton = new SkeletonBone[0];
            importer.humanDescription = cleared;
            importer.SaveAndReimport();

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            importer = (ModelImporter)AssetImporter.GetAtPath(path);
            SkeletonBone[] skeleton = BuildSkeleton(model);
            for (int i = 0; i < skeleton.Length; i++)
            {
                if (!idlePose.TryGetValue(skeleton[i].name, out SkeletonBone source))
                    continue;

                SkeletonBone bone = skeleton[i];
                bone.position = source.position;
                bone.rotation = source.rotation;
                bone.scale = source.scale;
                skeleton[i] = bone;
            }

            HumanDescription description = importer.humanDescription;
            description.human = RigifyMap();
            description.skeleton = skeleton;
            importer.humanDescription = description;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.sourceAvatar = null;
            importer.autoGenerateAvatarMappingIfUnspecified = false;
            importer.preserveHierarchy = true;
            importer.importAnimation = true;
            ApplyClipSettings(importer, loop, bakeHeight);
            importer.SaveAndReimport();
        }

        static Dictionary<string, SkeletonBone> IdlePose()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(IdlePath);
            var pose = new Dictionary<string, SkeletonBone>();
            SkeletonBone[] bones = importer.humanDescription.skeleton;
            for (int i = 0; i < bones.Length; i++)
                pose[bones[i].name] = bones[i];
            return pose;
        }

        static HumanBone[] RigifyMap()
        {
            return new[]
            {
                Bone("spine", "Hips"),
                Bone("spine.001", "Spine"),
                Bone("spine.002", "Chest"),
                Bone("spine.003", "UpperChest"),
                Bone("spine.004", "Neck"),
                Bone("spine.005", "Head"),
                Bone("thigh.L", "LeftUpperLeg"),
                Bone("shin.L", "LeftLowerLeg"),
                Bone("foot.L", "LeftFoot"),
                Bone("toe.L", "LeftToes"),
                Bone("thigh.R", "RightUpperLeg"),
                Bone("shin.R", "RightLowerLeg"),
                Bone("foot.R", "RightFoot"),
                Bone("toe.R", "RightToes"),
                Bone("shoulder.L", "LeftShoulder"),
                Bone("upper_arm.L", "LeftUpperArm"),
                Bone("forearm.L", "LeftLowerArm"),
                Bone("hand.L", "LeftHand"),
                Bone("shoulder.R", "RightShoulder"),
                Bone("upper_arm.R", "RightUpperArm"),
                Bone("forearm.R", "RightLowerArm"),
                Bone("hand.R", "RightHand")
            };
        }

        static HumanBone Bone(string boneName, string humanName)
        {
            var bone = new HumanBone
            {
                boneName = boneName,
                humanName = humanName
            };
            bone.limit.useDefaultValues = true;
            return bone;
        }

        static SkeletonBone[] BuildSkeleton(GameObject model)
        {
            FieldInfo parentField = typeof(SkeletonBone).GetField(
                "parentName",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var bones = new List<SkeletonBone>();
            foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
            {
                var skeleton = new SkeletonBone
                {
                    name = bone.name,
                    position = bone.localPosition,
                    rotation = bone.localRotation,
                    scale = bone.localScale
                };

                if (parentField != null)
                {
                    object boxed = skeleton;
                    parentField.SetValue(boxed, bone.parent != null ? bone.parent.name : "");
                    skeleton = (SkeletonBone)boxed;
                }

                bones.Add(skeleton);
            }

            return bones.ToArray();
        }

        static void ApplyClipSettings(ModelImporter importer, bool loop = true, bool bakeHeight = true)
        {
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips == null)
                return;

            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].loopTime = loop;
                clips[i].loopPose = loop;
                clips[i].lockRootRotation = true;
                clips[i].lockRootHeightY = bakeHeight;
                clips[i].lockRootPositionXZ = true;
                clips[i].keepOriginalOrientation = true;
                clips[i].keepOriginalPositionY = true;
                clips[i].keepOriginalPositionXZ = false;
            }

            importer.clipAnimations = clips;
        }


        static AnimationClip FindClip(string path)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview"))
                    return clip;
            }

            return null;
        }

        static Avatar FindAvatar(string path)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Avatar avatar)
                    return avatar;
            }

            return null;
        }

    }
}
