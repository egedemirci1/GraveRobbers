using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GraveRobbers.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace GraveRobbers.Editor
{
    /// <summary>
    /// Imports the Mixamo idle (with skin) as male1 and retargets walk and run onto that avatar.
    /// Runs once from the editor menu, or automatically when Temp has the setup flag.
    /// </summary>
    public static partial class MixamoLocomotionSetup
    {
        const string IdlePath = "Assets/_Project/Animation/Characters/Locomotion/Idle.fbx";
        const string WalkPath = "Assets/_Project/Animation/Characters/Locomotion/Walking.fbx";
        const string RunPath = "Assets/_Project/Animation/Characters/Locomotion/Fast Run (1).fbx";
        const string JumpPath = "Assets/_Project/Animation/Characters/Locomotion/Jumping.fbx";
        const string CarryIdlePath = "Assets/_Project/Animation/Characters/Carry/Carrying-idle.fbx";
        const string CarryWalkPath = "Assets/_Project/Animation/Characters/Carry/carrying-Walking.fbx";
        const string CarryRunPath = "Assets/_Project/Animation/Characters/Carry/Carrying-Running.fbx";
        const string RifleIdlePath = "Assets/_Project/Animation/Characters/Rifle/Rifle Idle.fbx";
        const string RifleWalkPath = "Assets/_Project/Animation/Characters/Rifle/Walk With Rifle.fbx";
        const string RifleRunPath = "Assets/_Project/Animation/Characters/Rifle/Rifle-Run Forward.fbx";
        const string ControllerPath = "Assets/_Project/Resources/PlayerLocomotion.controller";
        const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";
        const string FlagName = "grave_robbers_mixamo_locomotion.flag";

        static bool _waitingForPlayMode;

        [InitializeOnLoadMethod]
        static void ScheduleRequestedSetup()
        {
            EditorApplication.delayCall += RunIfRequested;
        }

        [MenuItem("Grave Robbers/Setup Mixamo Locomotion")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play Mode, then run Grave Robbers/Setup Mixamo Locomotion.");
                return;
            }

            if (!File.Exists(IdlePath) || !File.Exists(WalkPath) || !File.Exists(RunPath) || !File.Exists(JumpPath)
                || !File.Exists(CarryIdlePath) || !File.Exists(CarryWalkPath) || !File.Exists(CarryRunPath)
                || !File.Exists(RifleIdlePath) || !File.Exists(RifleWalkPath) || !File.Exists(RifleRunPath))
            {
                Debug.LogError("Need the locomotion clips, the carrying clips, and the three rifle clips.");
                return;
            }

            Avatar avatar = FindAvatar(IdlePath);
            AnimationClip idle = FindClip(IdlePath);
            if (avatar == null || !avatar.isValid || !avatar.isHuman || idle == null)
            {
                ConfigureHuman(IdlePath);
                avatar = FindAvatar(IdlePath);
                idle = FindClip(IdlePath);
            }

            if (avatar == null || !avatar.isValid || !avatar.isHuman || idle == null)
            {
                Debug.LogError("Idle.fbx did not import as a humanoid character.");
                return;
            }

            // Motion clips were given avatars from their own first frame, so the
            // muscle axes do not match Idle. Rebuild those avatars on Idle's pose.
            ConfigureClipToIdlePose(WalkPath, loop: true, bakeHeight: true);
            ConfigureClipToIdlePose(RunPath, loop: true, bakeHeight: true);
            // Jump's vertical travel stays root motion. The capsule already moves the
            // body, so baking that height into the pose lifts the mesh and drops it
            // again around the middle of the clip.
            ConfigureClipToIdlePose(JumpPath, loop: false, bakeHeight: false);
            ConfigureClipToIdlePose(CarryIdlePath, loop: true, bakeHeight: true);
            ConfigureClipToIdlePose(CarryWalkPath, loop: true, bakeHeight: true);
            ConfigureClipToIdlePose(CarryRunPath, loop: true, bakeHeight: true);
            ConfigureClipToIdlePose(RifleIdlePath, loop: true, bakeHeight: true);
            ConfigureClipToIdlePose(RifleWalkPath, loop: true, bakeHeight: true);
            ConfigureClipToIdlePose(RifleRunPath, loop: true, bakeHeight: true);
            AnimationClip walk = FindClip(WalkPath);
            AnimationClip run = FindClip(RunPath);
            AnimationClip jump = FindClip(JumpPath);
            AnimationClip carryIdle = FindClip(CarryIdlePath);
            AnimationClip carryWalk = FindClip(CarryWalkPath);
            AnimationClip carryRun = FindClip(CarryRunPath);
            AnimationClip rifleIdle = FindClip(RifleIdlePath);
            AnimationClip rifleWalk = FindClip(RifleWalkPath);
            AnimationClip rifleRun = FindClip(RifleRunPath);
            if (walk == null || run == null || jump == null || carryIdle == null || carryWalk == null || carryRun == null
                || rifleIdle == null || rifleWalk == null || rifleRun == null)
            {
                Debug.LogError("A locomotion, carrying, or rifle clip has no animation.");
                return;
            }

            RuntimeAnimatorController controller = CreateController(idle, walk, run, jump, carryIdle, carryWalk, carryRun, rifleIdle, rifleWalk, rifleRun);
            AssignPlayer(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("Idle, Walk, Run, Jump, carrying, and rifle clips play on the character's own model.");
        }

        static void RunIfRequested()
        {
            string flag = Path.Combine(Directory.GetCurrentDirectory(), "Temp", FlagName);
            if (!File.Exists(flag))
                return;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += RunIfRequested;
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (_waitingForPlayMode)
                    return;

                _waitingForPlayMode = true;
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
                return;
            }

            File.Delete(flag);
            Setup();
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
                return;

            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            _waitingForPlayMode = false;
            EditorApplication.delayCall += RunIfRequested;
        }

    }
}
