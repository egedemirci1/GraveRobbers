#if UNITY_EDITOR
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // The axe pivot is at the middle of the leather wrap.
    internal static class AxeGrip
    {
        static Vector3 Wrist(Transform hand, Vector3 grip, Vector3 fingers, Vector3 palm)
        {
            var end = hand.Find("hand.R_end");
            float length = end ? Vector3.Distance(hand.position,end.position) : .174f;
            // CarryCurlR bends around a circle centred just beyond the knuckles.
            return grip - length*(.52f*fingers + .205f*palm);
        }

        internal static void Carry(Transform hand, Transform player, Vector3 grip, Quaternion rotation)
        {
            if (!hand || !hand.parent || !hand.parent.parent) return;
            var elbow = hand.parent;
            var shoulder = elbow.parent;
            Vector3 pole = shoulder.position + player.right*.31f - Vector3.up*.48f - player.forward*.14f;
            var fingers = player.forward;
            Vector3 normal = -player.right;
            for (int i=0;i<5;i++)
            {
                Vector3 wrist = Wrist(hand,grip,fingers,normal);
                WeaponGrip.SolveTwoBone(shoulder,elbow,hand,wrist,pole);
                if (i==4) break;
                var forearm = (hand.position-elbow.position).normalized;
                // Allow a little flex, distributing the rest through elbow and shoulder.
                fingers = Vector3.RotateTowards(forearm,player.forward,.22f,0);
                normal = Vector3.ProjectOnPlane(rotation*Vector3.left,fingers).normalized;
            }
            WeaponGrip.PoseHand(hand,fingers,normal);
            WeaponGrip.ShovelArmRoll(hand,1f,1f);
        }

        // Match the centre and axis of HiltGripR in CarryHandImporter.
        internal static void Hilt(Transform hand,Transform player,LootItem item,Vector3 grip,Quaternion rotation,float swing)
        {
            if (!hand || !hand.parent || !hand.parent.parent)
            {
                item.PlaceAt(grip,rotation);
                return;
            }
            var end = hand.Find("hand.R_end");
            float length = end ? Vector3.Distance(hand.position,end.position) : .174f;
            var elbow = hand.parent;
            var shoulder = elbow.parent;
            var pole = shoulder.position + player.right*.24f + Vector3.down*.42f;
            var axis = rotation*Vector3.up;
            var attack = rotation*Quaternion.Euler(0,-48,0);
            var hold = Quaternion.Slerp(rotation,attack,swing);
            // Re-solve the wrist as the knuckles turn around the handle.
            Vector3 localGrip = length*new Vector3(-.18f,0,.45f);
            for (int i=0;i<5;i++)
            {
                WeaponGrip.SolveTwoBone(shoulder,elbow,hand,grip-hold*localGrip,pole);
                if (swing>=1f) break;
                var forearm = (hand.position-elbow.position).normalized;
                var fingers = Vector3.RotateTowards(forearm,rotation*Vector3.forward,12f*Mathf.Deg2Rad,0);
                if (Vector3.Cross(fingers,axis).sqrMagnitude<.01f) break;
                hold = Quaternion.Slerp(Quaternion.LookRotation(fingers,axis),attack,swing);
            }
            // Tilt the handle with the fist while preserving the authored strike.
            rotation = Quaternion.FromToRotation(axis,hold*Vector3.up)*rotation;
            Vector3 offset = hold*localGrip;
            WeaponGrip.PoseHand(hand,hold*Vector3.forward,hold*Vector3.left);
            WeaponGrip.ShovelArmRoll(hand,1,1);
            item.PlaceAt(hand.position+offset,rotation);
        }

        internal static Pose Scoop(Transform hand, Transform player, Vector3 grip,
            Quaternion start, float lift, float phase)
        {
            var carry = hand.rotation;
            var end = hand.Find("hand.R_end");
            Vector3 fingerLocal = end ? end.localPosition.normalized : Vector3.up;
            var axis = start*Vector3.up;
            Vector3 palm = Vector3.ProjectOnPlane(Vector3.up,axis);
            if (palm.sqrMagnitude<.1f) palm = -player.right;
            palm.Normalize();
            Vector3 fingers = Vector3.Cross(axis,palm);
            if (Vector3.Dot(fingers,player.forward)<0) fingers = -fingers;
            fingers = Vector3.RotateTowards(player.forward,fingers,.65f,0).normalized;
            WeaponGrip.PoseHand(hand,fingers,palm);
            var turn = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.92f,lift));
            var orientation = Quaternion.Slerp(hand.rotation,carry,turn);
            hand.rotation = carry;
            // Slide in from the player's side before closing around the underside.
            float approach = 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.38f,phase));
            var point = grip-player.forward*(.115f*approach);
            Vector3 wrist = Wrist(hand,point,orientation*fingerLocal,orientation*Vector3.right);
            return new Pose(wrist,orientation);
        }

        internal static void Settle(Transform hand,Pose target,Vector3 pole,float reach,float lift)
        {
            var lower = hand.parent;
            var upper = lower.parent;
            var end = hand.Find("hand.R_end");
            var forward = target.rotation*(end ? end.localPosition.normalized : Vector3.up);
            var normal = target.rotation*Vector3.right;
            var grip = target.position-Wrist(hand,Vector3.zero,forward,normal);
            float weight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1,reach)) *
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,lift)));
            Vector3 original = hand.position;
            Quaternion rotation = hand.rotation;
            // Roll around the grip as the forearm descends. Keep the wrist behind the
            // knuckles instead of holding the palm horizontal at full extension.
            for (int i=0;i<5 && weight>0;i++)
            {
                var arm = (hand.position-lower.position).normalized;
                var fingers = Vector3.RotateTowards(arm,forward,.42f,0);
                var adjust = Quaternion.FromToRotation(forward,fingers);
                Vector3 to = Wrist(hand,grip,fingers,adjust*normal);
                WeaponGrip.SolveTwoBone(upper,lower,hand,Vector3.Lerp(original,to,weight),
                    upper.position+pole);
                hand.rotation = Quaternion.Slerp(rotation,adjust*target.rotation,weight);
            }
            WeaponGrip.ShovelArmRoll(hand,1f,reach);
        }
    }
}
#endif
