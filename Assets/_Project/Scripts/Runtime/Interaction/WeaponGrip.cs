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
            Vector3? elbowGuide = null)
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
