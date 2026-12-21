using UnityEngine;

namespace GraveRobbers.Interaction
{
    // The side contacts are measured on the meshes, not the bounds of the lid,
    // winding loop or bottle cap. Both wrists move with one rigid item.
    internal static class HeirloomGrip
    {
        // The FBX models face -Z. Keep the lid and winding crown away from the wrists.
        static readonly Quaternion FaceCarrier = Quaternion.Euler(0, 180, 0);

        internal static float Curl(LootItem loot, float phase)
        {
            // Only wrap fingertips around the far edge of the watch and lighter.
            float amount = loot.CarryBox.size.z < .16f && loot.CarryBox.size.y < .05f ? 49f : 24f;
            return amount * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.30f, .46f, phase));
        }

        static Vector3 Wrist(Transform hand, Vector3 fingers, Vector3 normal)
        {
            Transform end = hand ? hand.Find(hand.name + "_end") : null;
            float length = end ? Vector3.Distance(hand.position, end.position) : .174f;
            // The centre of the palm sits behind the thumb and curled fingertips.
            return -length * (.48f * fingers + .085f * normal);
        }

        // The prop stays on the giving palm until the receiving hand has closed.
        internal static void PassToLeft(Transform player, LootItem item, float phase)
        {
            var character = player.Find("Character");
            Transform left = CarryGrip.Find(character, "hand.L"), right = CarryGrip.Find(character, "hand.R");
            if (!left || !right || !item.CarryBox) return;
            bool received = phase >= .5f;
            CarryGrip.Apply(player, item, leftHand: received);
            float height = (left.parent.parent.position.y + right.parent.parent.position.y) * .5f;
            var middle = player.position + player.forward * .40f;
            middle.y = height - .19f;
            var facing = Quaternion.LookRotation(player.forward, Vector3.up);
            float meet = Mathf.SmoothStep(0f, 1f, Mathf.Min(phase, 1f - phase) / .46f);
            var box = item.CarryBox;
            var bottom = Vector3.Scale(box.center - Vector3.up * (box.size.y * .5f), item.transform.lossyScale);
            var rotation = Quaternion.Slerp(item.transform.rotation, facing * FaceCarrier, meet);
            var contact = Vector3.Lerp(item.transform.position + item.transform.rotation * bottom, middle, meet);
            item.PlaceAt(contact - rotation * bottom, rotation);

            // Approach from opposite sides so the wrists never cross.
            void Guide(Transform hand, float sign, bool holding)
            {
                var lower = hand.parent;
                var upper = lower.parent;
                Quaternion a = upper.localRotation, b = lower.localRotation, c = hand.localRotation;
                Vector3 side = player.right * sign;
                Vector3 fingers = (player.forward - side * .52f).normalized;
                Vector3 palm = (Vector3.up - side * .35f).normalized;
                Vector3 target = middle + side * .039f + WeaponGrip.WristOffset(hand, fingers, palm);
                WeaponGrip.FixedWrist(hand, target, fingers, palm, side);
                float t = holding ? meet : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.04f, .91f, meet));
                upper.localRotation = Quaternion.Slerp(a, upper.localRotation, t);
                lower.localRotation = Quaternion.Slerp(b, lower.localRotation, t);
                hand.localRotation = Quaternion.Slerp(c, hand.localRotation, t);
            }
            Guide(left, -1f, received);
            Guide(right, 1f, !received);
        }

        // Support the bottom face on either palm. Follow the animated pelvis in the doorway.
        internal static void CarryRight(LootItem loot, Transform hand, Vector3 hip, Quaternion facing, float seated,
            bool leftHand = false, float stride = 0f, float gait = 0f)
        {
            var box = loot.CarryBox;
            if (!box || !hand || !hand.parent || !hand.parent.parent) return;
            Vector3 side = facing * Vector3.right;
            if (leftHand) side = -side;
            Vector3 offset = Vector3.Lerp(new Vector3(.26f, .215f, .285f),
                new Vector3(.18f, .11f, .225f), seated);
            if (leftHand) offset.x = -offset.x;
            float direction = leftHand ? -1f : 1f;
            float swing = stride * .14f;
            // Swing on a shallow arc. Shorten the backswing before the wrist reaches the hip.
            offset.y += (leftHand ? -.145f : -.105f) * gait + swing * swing / .68f;
            offset.z += (leftHand ? -.118f : -.08f) * gait + swing;
            offset.x += direction * (.032f * Mathf.Max(0f, -stride) - .015f * gait);
            offset.z -= .065f * Mathf.Sin(Mathf.Clamp01(seated) * Mathf.PI);
            Vector3 wrist = hip + facing * offset;
            wrist += WeaponGrip.ReachCorrection(hand, wrist);
            Transform forearm = hand.parent;
            Transform upper = forearm.parent;
            Vector3 pole = upper.position + side * (.16f + .035f * gait)
                + facing * new Vector3(0, -.42f, -.14f + .055f * stride);
            WeaponGrip.SolveTwoBone(upper, forearm, hand, wrist, pole);

            // Keep the wrist nearly straight, even when locomotion shifts the shoulder.
            Vector3 axis = (hand.position - forearm.position).normalized;
            Quaternion desired = facing * Quaternion.Slerp(Quaternion.Euler(loot.carryEuler),
                Quaternion.Euler(-5f, 0f, 0f), seated);
            desired *= Quaternion.Euler(-6f * stride, (leftHand ? 7f : -7f) * gait, 0);
            Vector3 fingers = Vector3.RotateTowards(axis, desired * Vector3.forward, (10f + 12f * gait) * Mathf.Deg2Rad, 0);
            float roll = direction * (9f + 22f * gait - 6f * stride);
            Quaternion palm = Quaternion.LookRotation(fingers, facing * Vector3.up) *
                Quaternion.AngleAxis(roll, Vector3.forward);
            // Cup the item toward the body, mirrored when it changes hands.
            if (loot.TryGetComponent<Heirloom>(out var heirloom) && heirloom.UseInwardGrip)
            {
                float tilt = (1f - seated) * (1f - .65f * gait);
                palm *= Quaternion.Euler(-9f * tilt, -direction * 21f * tilt, direction * 26f * tilt);
                fingers = palm * Vector3.forward;
            }
            Vector3 normal = palm * Vector3.up;
            AlignArm(hand, normal);
            WeaponGrip.PoseHand(hand, fingers, normal);
            Vector3 contact = hand.position - WeaponGrip.WristOffset(hand, fingers, normal);
            Quaternion rotation = palm * FaceCarrier;
            Vector3 bottom = Vector3.Scale(box.center - Vector3.up * (.5f * box.size.y), loot.transform.lossyScale);
            loot.PlaceAt(contact - rotation * bottom, rotation);
        }

        // All four rigs share local +X on the palm side of the right forearm.
        // Roll around the elbow-wrist axis so the wrist position stays fixed.
        internal static void AlignArm(Transform hand, Vector3 normal, float lift = 1f)
        {
            Transform forearm = hand.parent;
            Vector3 axis = (hand.position - forearm.position).normalized;
            Vector3 from = Vector3.ProjectOnPlane(hand.name == "hand.L" ? -forearm.right : forearm.right, axis);
            Vector3 to = Vector3.ProjectOnPlane(normal, axis);
            if (to.sqrMagnitude < .001f) return;
            float roll = Vector3.SignedAngle(from, to, axis);
            forearm.rotation = Quaternion.AngleAxis(roll, axis) * forearm.rotation;

            // Turn the inside of the elbow toward the bend as the palm turns up.
            // Preserve the solved forearm orientation while rolling the upper arm.
            Transform upper = forearm.parent;
            Vector3 arm = (forearm.position - upper.position).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(axis, arm);
            if (lift <= 0f || bend.sqrMagnitude < .001f) return;
            Quaternion solved = forearm.rotation;
            float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(upper.right, arm), bend, arm);
            upper.rotation = Quaternion.AngleAxis(turn * lift, arm) * upper.rotation;
            forearm.rotation = solved;
        }

        internal static void Carry(LootItem loot, Transform left, Transform right,
            Vector3 rear, float shoulders, Quaternion facing)
        {
            Quaternion rotation = facing * Quaternion.Euler(loot.carryEuler);
            Vector3 side = rotation * Vector3.right;
            Vector3 fingers = rotation * Vector3.forward;
            rotation *= FaceCarrier;
            Vector3 scale = loot.transform.lossyScale;
            Vector3 l = rotation * Vector3.Scale(loot.leftPalm, scale) + Wrist(left, fingers, side);
            Vector3 r = rotation * Vector3.Scale(loot.rightPalm, scale) + Wrist(right, fingers, -side);
            var box = loot.CarryBox;
            Vector3 axis = Quaternion.Inverse(rotation) * (facing * Vector3.forward);
            Vector3 half = Vector3.Scale(box.size, scale) * .5f;
            float depth = Mathf.Abs(axis.y) * half.y + Mathf.Abs(axis.z) * half.z;
            Vector3 centre = rear + facing * Vector3.forward * (depth + .012f);
            centre.y = shoulders - .235f;
            Vector3 origin = centre - rotation * Vector3.Scale(box.center, scale);
            for (int i = 0; i < 4; i++)
            {
                origin += WeaponGrip.ReachCorrection(left, origin + l);
                origin += WeaponGrip.ReachCorrection(right, origin + r);
            }
            loot.PlaceAt(origin, rotation);
            WeaponGrip.FixedWrist(left, origin + l, fingers, side, -side);
            WeaponGrip.FixedWrist(right, origin + r, fingers, -side, side);
        }

        internal static Pose Pickup(Transform hand, int sign, LootItem loot, Transform player,
            Vector3 position, Quaternion rotation, float lift, float phase)
        {
            // Approach the nearest pair of edges even if the item was dropped backwards.
            Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(player.forward, Vector3.up));
            Quaternion carried = facing * Quaternion.Euler(loot.carryEuler);
            Vector3 contact = sign < 0 ? loot.leftPalm : loot.rightPalm;
            Vector3 scale = loot.transform.lossyScale;
            Vector3 outward = facing * Vector3.right * sign;
            Vector3 local = Quaternion.Inverse(rotation) * outward;
            Vector3 half = Vector3.Scale(loot.CarryBox.size, scale) * .5f;
            float edge = Mathf.Min(half.x / Mathf.Max(.001f, Mathf.Abs(local.x)),
                half.z / Mathf.Max(.001f, Mathf.Abs(local.z)));
            float blend = Mathf.SmoothStep(0f, 1f, lift);
            // Keep the wrists on opposite sides during a half turn.
            float align = Mathf.SmoothStep(0, 1, Mathf.Abs(local.x));
            Vector3 target = carried * FaceCarrier * Vector3.Scale(contact, scale);
            Vector3 offset = outward * Mathf.Lerp(edge, Mathf.Abs(contact.x * scale.x), align)
                + Vector3.ProjectOnPlane(target, outward) * align;
            offset = Vector3.Lerp(offset, target, blend);
            float opening = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.27f, .42f, phase));
            Vector3 fingers = Quaternion.Slerp(facing * Quaternion.Euler(24, 0, 0), carried, blend)
                * Vector3.forward;
            WeaponGrip.PoseHand(hand, fingers, -outward);
            return new Pose(position + offset + outward * (.035f * opening)
                + Wrist(hand, fingers, -outward), hand.rotation);
        }
    }
}
