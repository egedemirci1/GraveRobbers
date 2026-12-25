using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal static class GrenadePose
    {
        static readonly Vector3 Ready = new(.14f, .015f, .42f);
        static readonly Vector3 SmokeReady = new(.015f, .015f, .42f);
        static readonly Vector3 Cocked = new(.34f, .17f, -.08f);

        static Vector3 ReadyPoint(LootItem item) => item && item.IsSmokeGrenade ? SmokeReady : Ready;

        static float Ease(float t, float a, float b) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        internal static void Carry(LootItem item, Transform right, Transform left, Vector3 axis,
            float shoulders, Quaternion facing)
        {
            axis.y = shoulders;
            PoseHands(item, right, left, axis, facing, ReadyPoint(item), 0f, 0f, 0f);
        }

        internal static Vector3 Throw(Transform player, LootItem held, Vector3 direction,
            float t, float release, float end)
        {
            var model = player.Find("Character");
            Transform right = CarryGrip.Find(model, "hand.R"), left = CarryGrip.Find(model, "hand.L");
            Vector3 center = player.position + Vector3.up * 1.42f;
            if (!right || !left || !right.parent || !left.parent) return center + direction * .46f;
            center.y = (right.parent.parent.position.y + left.parent.parent.position.y) * .5f;
            Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(player.forward, Vector3.up));
            float draw = Ease(t, .1f, .34f);
            float swing = Mathf.InverseLerp(.34f, release, t);
            float follow = Ease(t, release, release + .15f);
            float recover = Ease(t, release + .09f, end);
            Vector3 aim = Quaternion.Inverse(facing) * direction;
            Vector3 launch = new(.17f, .13f + aim.y * .24f, .51f - Mathf.Abs(aim.y) * .12f);
            Vector3 point = Vector3.Lerp(ReadyPoint(held), Cocked, draw);
            // Accelerate over the shoulder, then let the arm cross the chest.
            point = Vector3.Lerp(point, launch, swing * swing)
                + Vector3.up * (.115f * Mathf.Sin(Mathf.PI * swing));
            point = Vector3.Lerp(point, new Vector3(-.025f, -.16f, .415f), follow);
            return PoseHands(held, right, left, center, facing, point, draw, swing, recover);
        }

        static Vector3 PoseHands(LootItem item, Transform right, Transform left, Vector3 center,
            Quaternion facing, Vector3 point, float draw, float swing, float recover)
        {
            Vector3 side = facing * Vector3.right;
            Vector3 forward = facing * Vector3.forward;
            Vector3 palm = center + facing * point;
            Vector3 fingers = Vector3.Slerp(forward, Vector3.up, draw * (1f - swing));
            Vector3 wrist = palm + WeaponGrip.WristOffset(right, fingers, -side);
            Vector3 correction = WeaponGrip.ReachCorrection(right, wrist);
            palm += correction;
            BlendHand(right, wrist + correction, fingers, -side, side, recover);
            Vector3 brace = Vector3.Lerp(ReadyPoint(item) + new Vector3(-.05f, .045f, .005f),
                new Vector3(-.24f, -.1f, .38f), draw);
            Vector3 grip = center + facing * brace + correction * (1f - draw);
            BlendHand(left, grip + WeaponGrip.WristOffset(left, forward, side), forward, side, -side, recover);
            if (item) item.PlaceAt(palm, facing * Quaternion.Euler(-32f * draw + 55f * swing, 90f, 0));
            return palm;
        }

        static void BlendHand(Transform hand, Vector3 wrist, Vector3 fingers, Vector3 normal,
            Vector3 side, float recover)
        {
            if (!hand) return;
            Transform lower = hand.parent, upper = lower.parent;
            Quaternion a = upper.localRotation, b = lower.localRotation, c = hand.localRotation;
            WeaponGrip.FixedWrist(hand, wrist, fingers, normal, side);
            if (recover <= 0f) return;
            upper.localRotation = Quaternion.Slerp(upper.localRotation, a, recover);
            lower.localRotation = Quaternion.Slerp(lower.localRotation, b, recover);
            hand.localRotation = Quaternion.Slerp(hand.localRotation, c, recover);
        }
    }
}
