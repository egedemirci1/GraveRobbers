using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Shared wrist orientation and arm IK for the project's Rigify characters.
    public static class WeaponGrip
    {
        public static Vector3 ReachableContact(Transform hand, Vector3 contact, Vector3 fixedAxis = default)
        {
            if (hand == null || hand.parent == null || hand.parent.parent == null)
                return contact;

            Vector3 elbow = hand.parent.position;
            Vector3 shoulder = hand.parent.parent.position;
            float reach = Vector3.Distance(shoulder, elbow) + Vector3.Distance(elbow, hand.position);
            Transform end = hand.Find(hand.name + "_end");
            float palmLength = end != null ? Vector3.Distance(hand.position, end.position) * .5f : .08f;
            float radius = reach + palmLength * .66f;
            Vector3 delta = contact - shoulder;
            // Intersect the reach sphere with the plane that preserves torso clearance.
            Vector3 fixedOffset = fixedAxis * Mathf.Clamp(Vector3.Dot(delta, fixedAxis), -radius, radius);
            float remaining = Mathf.Sqrt(Mathf.Max(0f, radius * radius - fixedOffset.sqrMagnitude));
            return shoulder + fixedOffset + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(delta, fixedAxis), remaining);
        }

        public static void Plant(Transform hand, Vector3 contact, Vector3 outward, Vector3 forward, Vector3 side,
            Vector3? elbowGuide = null, float supportRoll = 0f)
        {
            if (hand == null || hand.parent == null || hand.parent.parent == null)
                return;

            Transform forearm = hand.parent;
            Transform upper = forearm.parent;
            Transform end = hand.Find(hand.name + "_end");
            float halfPalm = end != null ? Vector3.Distance(hand.position, end.position) * 0.5f : 0.08f;
            Vector3 palm = contact + outward * .03f;
            Vector3 pole = upper.position + side * .24f + (elbowGuide ?? Vector3.down) * .42f;
            Vector3 fingers = forward;
            if (elbowGuide.HasValue)
            {
                // Solve for the surface of the rotated palm, not the centre of the wrist.
                Vector3 normal = -outward;
                for (int i = 0; i < 10; i++)
                {
                    Vector3 wrist = contact - fingers * halfPalm - normal * .03f;
                    SolveTwoBone(upper, forearm, hand, wrist, pole);
                    Vector3 direction = (hand.position - forearm.position).normalized;
                    Vector3 constrained = Vector3.RotateTowards(direction, forward, .5f, 0f);
                    // Keep the final orientation paired with the wrist solved for it.
                    if (i == 9 || Vector3.Dot(fingers, constrained) > .99999f)
                        break;
                    fingers = Vector3.Slerp(fingers, constrained, .65f);
                    normal = Quaternion.FromToRotation(forward, fingers) * -outward;
                }
                if (supportRoll > 0f)
                    HeirloomGrip.AlignArm(hand, Vector3.Slerp(-forearm.right, normal, supportRoll), supportRoll);
                PoseHand(hand, fingers, normal);
                return;
            }

            // Keep the wrist close to the forearm direction while retaining the palm contact.
            for (int i = 0; i < 3; i++)
            {
                SolveTwoBone(upper, forearm, hand, palm - fingers * halfPalm, pole);
                Vector3 arm = (hand.position - forearm.position).normalized;
                fingers = Vector3.RotateTowards(forward, arm, .45f, 0f);
            }
            PoseHand(hand, fingers, -outward);
        }

        internal static void ShovelArmRoll(Transform hand, float side, float weight)
        {
            if (!hand || !hand.parent || !hand.parent.parent || weight <= 0f) return;
            var elbow = hand.parent;
            var shoulder = elbow.parent;
            Vector3 fore = (hand.position - elbow.position).normalized;
            Vector3 upper = (elbow.position - shoulder.position).normalized;
            // Transport the hand's transverse axis back across each joint without adding
            // the bend angle to the roll. Keep the solved hand and elbow positions fixed.
            Vector3 palm = Quaternion.FromToRotation(hand.rotation * FingerLocal(hand), fore) * hand.right;
            Vector3 lowerAxis = Quaternion.AngleAxis(-side * 15f, fore) * palm;
            Vector3 upperAxis = Quaternion.FromToRotation(fore, upper) *
                (Quaternion.AngleAxis(-side * 35f, fore) * lowerAxis);
            Quaternion grip = hand.rotation;
            Quaternion lower = Quaternion.AngleAxis(weight * Vector3.SignedAngle(
                Vector3.ProjectOnPlane(elbow.right, fore), lowerAxis, fore), fore) * elbow.rotation;
            shoulder.rotation = Quaternion.AngleAxis(weight * Vector3.SignedAngle(
                Vector3.ProjectOnPlane(shoulder.right, upper), upperAxis, upper), upper) * shoulder.rotation;
            elbow.rotation = lower;
            hand.rotation = grip;
        }

        internal static void GripShaft(Transform hand, Vector3 contact, Vector3 shaft, Vector3 right, float spacing)
        {
            if (!hand || !hand.parent || !hand.parent.parent) return;
            var elbow = hand.parent;
            var shoulder = elbow.parent;
            var end = hand.Find("hand.L_end");
            float length = end ? Vector3.Distance(hand.position, end.position) : .174f;
            Vector3 pole = shoulder.position - right * .24f + Vector3.down * .42f;
            float along = Vector3.Dot(contact - shoulder.position, shaft);
            // Keep room between hands while drawing the support hand back on long strokes.
            float slide = Mathf.Min(Mathf.Max(0f, along - .36f), Mathf.Max(0f, Mathf.Min(.13f, spacing - .21f)));
            contact -= shaft * slide;
            along -= slide;
            pole += shaft * Mathf.Clamp(along * .85f, -.26f, .26f);
            float reach = Vector3.Distance(shoulder.position, elbow.position)
                + Vector3.Distance(elbow.position, hand.position) - .002f;
            Vector3 baseAxis = Vector3.Cross(Vector3.up, shaft).normalized;
            Vector3 acrossGrip = baseAxis;
            Vector3 fingers = acrossGrip;
            Vector3 normal = Vector3.Cross(shaft, acrossGrip);
            // Rotate around the handle, keeping the centre of ShovelGripL on its axis.
            for (int i = 0; i < 5; ++i)
            {
                Vector3 wrist = contact - length * (.44f * fingers + .16f * normal);
                // Slide along the wood if the wrist would exceed the arm's reach.
                float across = Vector3.ProjectOnPlane(wrist - shoulder.position, shaft).sqrMagnitude;
                float available = Mathf.Sqrt(Mathf.Max(0f, reach * reach - across));
                wrist += shaft * Mathf.Clamp(Mathf.Clamp(along, -available, available) - along, -.04f, .04f);
                SolveTwoBone(shoulder, elbow, hand, wrist, pole);
                if (i == 4) break;
                Vector3 arm = (hand.position - elbow.position).normalized;
                // Limit roll when the forearm points along the shaft and its projection
                // becomes unreliable. Let the knuckles lean slightly toward the forearm.
                float roll = Mathf.Atan2(Vector3.Dot(arm, Vector3.Cross(shaft, baseAxis)),
                    Mathf.Max(.12f, Vector3.Dot(arm, baseAxis))) * Mathf.Rad2Deg;
                var target = Quaternion.AngleAxis(Mathf.Clamp(roll, -58f, 58f), shaft) * baseAxis;
                acrossGrip = Vector3.Slerp(acrossGrip, target, .55f);
                normal = Vector3.Cross(shaft, acrossGrip);
                fingers = Vector3.RotateTowards(acrossGrip, Vector3.ProjectOnPlane(arm, normal).normalized,
                    .32f, 0f);
            }
            HeirloomGrip.AlignArm(hand, normal);
            PoseHand(hand, fingers, normal);
        }

        internal static void TriggerHand(Transform hand, Vector3 trigger, Quaternion frame,
            Vector3 side, Vector3 guide, float weight, float maxTurn = 180f, float maxReach = float.PositiveInfinity)
        {
            if (!hand || weight <= 0f) return;
            var end = hand.Find(hand.name + "_end");
            if (!end || !hand.parent || !hand.parent.parent) return;
            var lower = hand.parent;
            var upper = lower.parent;
            // Index pad measured on the curled mesh, relative to the hand-to-end length.
            float length = Vector3.Distance(hand.position, end.position);
            Vector3 pad = frame * new Vector3(-.2475f, .1545f, .894f) * length;
            Quaternion desired = frame * Quaternion.LookRotation(Vector3.up, Vector3.forward);
            Quaternion target = Quaternion.RotateTowards(hand.rotation, desired,
                Mathf.Min(Quaternion.Angle(hand.rotation, desired) * weight, maxTurn * weight));
            Vector3 currentPad = target * (Quaternion.Inverse(desired) * pad);
            Vector3 correction = trigger - currentPad - hand.position;
            Vector3 wrist = hand.position + Vector3.ClampMagnitude(correction, maxReach) * weight;
            SolveTwoBone(upper, lower, hand, wrist, upper.position + side * .24f + guide * .42f);
            HeirloomGrip.AlignArm(hand, target * Vector3.right, weight);
            hand.rotation = target;
        }

        internal static Vector3 WristOffset(Transform hand, Vector3 fingers, Vector3 normal)
        {
            Transform end = hand ? hand.Find(hand.name + "_end") : null;
            float length = end ? Vector3.Distance(hand.position, end.position) * .5f : .08f;
            return -fingers * length - normal * .03f;
        }

        internal static Vector3 ReachCorrection(Transform hand, Vector3 target)
        {
            if (!hand || !hand.parent || !hand.parent.parent) return Vector3.zero;
            Transform elbow = hand.parent;
            Vector3 shoulder = elbow.parent.position;
            float reach = Vector3.Distance(shoulder, elbow.position)
                + Vector3.Distance(elbow.position, hand.position) - .01f;
            Vector3 delta = target - shoulder;
            return Vector3.ClampMagnitude(delta, reach) - delta;
        }

        internal static void FixedWrist(Transform hand, Vector3 target, Vector3 fingers, Vector3 normal, Vector3 side)
        {
            if (!hand || !hand.parent || !hand.parent.parent) return;
            Transform upper = hand.parent.parent;
            SolveTwoBone(upper, hand.parent, hand, target, upper.position + side * .24f + Vector3.down * .42f);
            PoseHand(hand, fingers, normal);
        }

        internal static void PoseHand(Transform hand, Vector3 fingerWorld, Vector3 palmWorld)
        {
            if (hand == null)
                return;

            Vector3 fingerLocal = FingerLocal(hand);
            Vector3 palmLocal = PalmLocal(hand, fingerLocal);
            if (fingerLocal.sqrMagnitude < 0.5f || palmLocal.sqrMagnitude < 0.5f)
                return;

            Vector3 finger = fingerWorld.normalized;
            Vector3 palm = Vector3.ProjectOnPlane(palmWorld, finger);
            if (palm.sqrMagnitude < 0.0001f)
                return;
            palm.Normalize();

            Quaternion rotation = Quaternion.FromToRotation(fingerLocal, finger);
            Vector3 palmNow = rotation * palmLocal;
            palmNow = Vector3.ProjectOnPlane(palmNow, finger);
            if (palmNow.sqrMagnitude < 0.0001f)
                return;

            float twist = Vector3.SignedAngle(palmNow, palm, finger);
            hand.rotation = Quaternion.AngleAxis(twist, finger) * rotation;
        }

        static Vector3 FingerLocal(Transform hand)
        {
            Transform end = hand.Find(hand.name + "_end");
            if (end == null)
            {
                for (int i = 0; i < hand.childCount; i++)
                {
                    Transform child = hand.GetChild(i);
                    if (child.name.EndsWith("_end"))
                    {
                        end = child;
                        break;
                    }
                }
            }

            if (end != null && end.localPosition.sqrMagnitude > 0.0001f)
                return end.localPosition.normalized;

            return Vector3.up;
        }

        /// <summary>
        /// Right palm faces local +X, left palm faces local -X, so the two palms meet on the gun.
        /// </summary>
        static Vector3 PalmLocal(Transform hand, Vector3 fingerLocal)
        {
            bool left = hand.name.EndsWith(".L");
            Vector3 candidate = left ? Vector3.left : Vector3.right;
            if (Mathf.Abs(Vector3.Dot(candidate, fingerLocal)) > 0.7f)
                candidate = left ? Vector3.down : Vector3.up;

            return Vector3.ProjectOnPlane(candidate, fingerLocal).normalized;
        }

        internal static void SolveTwoBone(Transform upper, Transform forearm, Transform hand, Vector3 target, Vector3 pole)
        {
            float upperLen = Vector3.Distance(upper.position, forearm.position);
            float foreLen = Vector3.Distance(forearm.position, hand.position);
            if (upperLen < 0.02f || foreLen < 0.02f)
                return;

            Vector3 shoulder = upper.position;
            float reach = Mathf.Clamp(
                Vector3.Distance(shoulder, target),
                Mathf.Abs(upperLen - foreLen) + 0.001f,
                upperLen + foreLen - 0.001f);
            Vector3 toTarget = (target - shoulder).normalized;
            float cosShoulder = Mathf.Clamp(
                (upperLen * upperLen + reach * reach - foreLen * foreLen) / (2f * upperLen * reach),
                -1f,
                1f);
            float sinShoulder = Mathf.Sqrt(Mathf.Max(0f, 1f - cosShoulder * cosShoulder));

            Vector3 bend = Vector3.ProjectOnPlane(pole - shoulder, toTarget);
            if (bend.sqrMagnitude < 0.0001f)
                bend = Vector3.ProjectOnPlane(Vector3.down, toTarget);
            if (bend.sqrMagnitude < 0.0001f)
                return;

            Vector3 elbow = shoulder + toTarget * (upperLen * cosShoulder) + bend.normalized * (upperLen * sinShoulder);
            Aim(upper, forearm.position, elbow);
            Aim(forearm, hand.position, target);
        }

        static void Aim(Transform bone, Vector3 currentEnd, Vector3 desiredEnd)
        {
            Vector3 from = currentEnd - bone.position;
            Vector3 to = desiredEnd - bone.position;
            if (from.sqrMagnitude < 0.0000001f || to.sqrMagnitude < 0.0000001f)
                return;

            bone.rotation = Quaternion.FromToRotation(from, to) * bone.rotation;
        }

    }
}
