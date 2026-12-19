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
        static RuntimeAnimatorController CreateController(
            AnimationClip idle,
            AnimationClip walk,
            AnimationClip run,
            AnimationClip jump,
            AnimationClip carryIdle,
            AnimationClip carryWalk,
            AnimationClip carryRun,
            AnimationClip rifleIdle,
            AnimationClip rifleWalk,
            AnimationClip rifleRun)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
                AssetDatabase.DeleteAsset(ControllerPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Sprint", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Carry", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Armed", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idleState = machine.AddState("Idle", new Vector3(300f, 0f, 0f));
            AnimatorState walkState = machine.AddState("Walk", new Vector3(300f, 70f, 0f));
            AnimatorState runState = machine.AddState("Run", new Vector3(300f, 140f, 0f));
            AnimatorState jumpState = machine.AddState("Jump", new Vector3(80f, 70f, 0f));
            AnimatorState carryIdleState = machine.AddState("CarryIdle", new Vector3(560f, 0f, 0f));
            AnimatorState carryWalkState = machine.AddState("CarryWalk", new Vector3(560f, 70f, 0f));
            AnimatorState carryRunState = machine.AddState("CarryRun", new Vector3(560f, 140f, 0f));
            AnimatorState rifleIdleState = machine.AddState("RifleIdle", new Vector3(820f, 0f, 0f));
            AnimatorState rifleWalkState = machine.AddState("RifleWalk", new Vector3(820f, 70f, 0f));
            AnimatorState rifleRunState = machine.AddState("RifleRun", new Vector3(820f, 140f, 0f));
            idleState.motion = idle;
            walkState.motion = walk;
            runState.motion = run;
            jumpState.motion = jump;
            carryIdleState.motion = carryIdle;
            carryWalkState.motion = carryWalk;
            carryRunState.motion = carryRun;
            rifleIdleState.motion = rifleIdle;
            rifleWalkState.motion = rifleWalk;
            rifleRunState.motion = rifleRun;
            // The capsule already arcs through the air. Sped-up playback of the
            // whole clip (crouch, flight, and landing) fights that arc.
            jumpState.speed = 1f;
            machine.defaultState = idleState;

            AnimatorControllerParameter[] parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name != "Grounded")
                    continue;

                parameters[i].defaultBool = true;
                controller.parameters = parameters;
                break;
            }

            AnimatorCondition handsFree = Condition(AnimatorConditionMode.IfNot, 0f, "Carry");
            AnimatorCondition notArmed = Condition(AnimatorConditionMode.IfNot, 0f, "Armed");
            AnimatorCondition carrying = Condition(AnimatorConditionMode.If, 0f, "Carry");
            AnimatorCondition armed = Condition(AnimatorConditionMode.If, 0f, "Armed");
            Link(idleState, runState, Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"), Condition(AnimatorConditionMode.If, 0f, "Sprint"), handsFree, notArmed);
            Link(idleState, walkState, Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"), Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), handsFree, notArmed);
            Link(walkState, runState, Condition(AnimatorConditionMode.If, 0f, "Sprint"), handsFree, notArmed);
            Link(walkState, idleState, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"), handsFree, notArmed);
            Link(runState, walkState, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.2f, "Speed"), handsFree, notArmed);
            Link(runState, idleState, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"), handsFree, notArmed);

            Link(idleState, rifleRunState, armed, Condition(AnimatorConditionMode.If, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(idleState, rifleWalkState, armed, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(idleState, rifleIdleState, armed, Condition(AnimatorConditionMode.Less, 0.4f, "Speed"));
            Link(walkState, rifleRunState, armed, Condition(AnimatorConditionMode.If, 0f, "Sprint"));
            Link(walkState, rifleWalkState, armed);
            Link(runState, rifleIdleState, armed, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));
            Link(runState, rifleWalkState, armed, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"));
            Link(runState, rifleRunState, armed);

            Link(idleState, carryRunState, carrying, Condition(AnimatorConditionMode.If, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(idleState, carryWalkState, carrying, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(idleState, carryIdleState, carrying, Condition(AnimatorConditionMode.Less, 0.4f, "Speed"));
            Link(walkState, carryRunState, carrying, Condition(AnimatorConditionMode.If, 0f, "Sprint"));
            Link(walkState, carryWalkState, carrying);
            Link(runState, carryIdleState, carrying, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));
            Link(runState, carryWalkState, carrying, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"));
            Link(runState, carryRunState, carrying);

            Link(carryIdleState, carryRunState, Condition(AnimatorConditionMode.If, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(carryIdleState, carryWalkState, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(carryWalkState, carryRunState, Condition(AnimatorConditionMode.If, 0f, "Sprint"));
            Link(carryWalkState, carryIdleState, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));
            Link(carryRunState, carryWalkState, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.2f, "Speed"));
            Link(carryRunState, carryIdleState, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));

            Link(carryRunState, runState, handsFree, notArmed, Condition(AnimatorConditionMode.If, 0f, "Sprint"));
            Link(carryWalkState, walkState, handsFree, notArmed);
            Link(carryIdleState, idleState, handsFree, notArmed);
            Link(carryRunState, idleState, handsFree, notArmed, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));
            Link(carryWalkState, idleState, handsFree, notArmed, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));

            Link(rifleIdleState, rifleRunState, Condition(AnimatorConditionMode.If, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(rifleIdleState, rifleWalkState, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(rifleWalkState, rifleRunState, Condition(AnimatorConditionMode.If, 0f, "Sprint"));
            Link(rifleWalkState, rifleIdleState, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));
            Link(rifleRunState, rifleWalkState, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.2f, "Speed"));
            Link(rifleRunState, rifleIdleState, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));
            Link(rifleRunState, runState, notArmed, handsFree, Condition(AnimatorConditionMode.If, 0f, "Sprint"));
            Link(rifleWalkState, walkState, notArmed, handsFree);
            Link(rifleIdleState, idleState, notArmed, handsFree);
            Link(rifleRunState, idleState, notArmed, handsFree, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));
            Link(rifleWalkState, idleState, notArmed, handsFree, Condition(AnimatorConditionMode.Less, 0.2f, "Speed"));

            AnimatorStateTransition intoJump = machine.AddAnyStateTransition(jumpState);
            intoJump.hasExitTime = false;
            intoJump.hasFixedDuration = true;
            intoJump.duration = 0.08f;
            intoJump.offset = 0.34f;
            intoJump.canTransitionToSelf = false;
            intoJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

            Link(jumpState, rifleRunState, Condition(AnimatorConditionMode.If, 0f, "Grounded"), armed, Condition(AnimatorConditionMode.If, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(jumpState, rifleWalkState, Condition(AnimatorConditionMode.If, 0f, "Grounded"), armed, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(jumpState, rifleIdleState, Condition(AnimatorConditionMode.If, 0f, "Grounded"), armed, Condition(AnimatorConditionMode.Less, 0.4f, "Speed"));
            Link(jumpState, carryRunState, Condition(AnimatorConditionMode.If, 0f, "Grounded"), carrying, Condition(AnimatorConditionMode.If, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(jumpState, carryWalkState, Condition(AnimatorConditionMode.If, 0f, "Grounded"), carrying, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(jumpState, carryIdleState, Condition(AnimatorConditionMode.If, 0f, "Grounded"), carrying, Condition(AnimatorConditionMode.Less, 0.4f, "Speed"));
            Link(jumpState, runState, Condition(AnimatorConditionMode.If, 0f, "Grounded"), handsFree, notArmed, Condition(AnimatorConditionMode.If, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(jumpState, walkState, Condition(AnimatorConditionMode.If, 0f, "Grounded"), handsFree, notArmed, Condition(AnimatorConditionMode.IfNot, 0f, "Sprint"), Condition(AnimatorConditionMode.Greater, 0.4f, "Speed"));
            Link(jumpState, idleState, Condition(AnimatorConditionMode.If, 0f, "Grounded"), handsFree, notArmed, Condition(AnimatorConditionMode.Less, 0.4f, "Speed"));
            return controller;
        }

        static void Link(AnimatorState from, AnimatorState to, params AnimatorCondition[] conditions)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = 0.12f;
            transition.exitTime = 0f;
            transition.offset = 0f;
            for (int i = 0; i < conditions.Length; i++)
                transition.AddCondition(conditions[i].mode, conditions[i].threshold, conditions[i].parameter);
        }

        static AnimatorCondition Condition(AnimatorConditionMode mode, float threshold, string parameter)
        {
            return new AnimatorCondition
            {
                mode = mode,
                threshold = threshold,
                parameter = parameter
            };
        }

        static void AssignPlayer(RuntimeAnimatorController controller)
        {
            GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
            var walk = player.GetComponent<PlayerWalkAnimation>();
            if (walk != null)
            {
                var so = new SerializedObject(walk);
                so.FindProperty("locomotionController").objectReferenceValue = controller;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var body = player.GetComponent<PlayerController>();
            var bodySo = new SerializedObject(body);
            SerializedProperty characters = bodySo.FindProperty("characterPrefabs");
            GameObject[] bodies =
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(IdlePath),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Floreswa/Prefabs/male02_1.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Floreswa/Prefabs/male03_1.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Floreswa/Prefabs/male01_2.prefab")
            };
            if (characters != null)
            {
                characters.arraySize = bodies.Length;
                for (int i = 0; i < bodies.Length; i++)
                    characters.GetArrayElementAtIndex(i).objectReferenceValue = bodies[i];
            }
            bodySo.ApplyModifiedPropertiesWithoutUndo();

            if (walk != null)
            {
                var pose = new SerializedObject(walk);
                pose.FindProperty("poseSource").objectReferenceValue = bodies[0];
                pose.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
            PrefabUtility.UnloadPrefabContents(player);
        }


    }
}
