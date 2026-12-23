using UnityEngine;

namespace GraveRobbers.Interaction
{
    // One approach shared by the server, the targeting prompt and the pickup pose.
    internal readonly struct CargoReach
    {
        internal readonly Vector3 Contact;
        internal const float MaxSpan = 1.24f;
        internal readonly float Step, Depth;
        internal readonly bool Active, Reachable;
        readonly Vector3 rail, along;
        internal float RailHeight => rail.y;

        internal static CargoReach Plan(Vector3 feet, Vector3 contact)
        {
            if (!CargoBed.Contains(contact)) return default;
            return new CargoReach(PickupVehicle.Current.transform, feet, contact);
        }

        internal CargoReach(Transform truck, Vector3 feet, Vector3 contact)
        {
            this = default;
            Vector3 p = truck.InverseTransformPoint(feet);
            Vector3 q = truck.InverseTransformPoint(contact);
            // A player already standing on the deck uses normal ground pickup.
            if (p.y >= CargoBed.Height(p.z) - .15f && Mathf.Abs(p.x) <= 1.16f &&
                p.z >= -3.49f && p.z <= -1.06f) return;
            Active = true;
            Contact = contact;
            Vector3 delta = q - p;
            delta.y = 0;
            float distance = delta.magnitude;
            if (distance < .01f) return;
            Vector3 direction = delta / distance;
            // Intersect the approach with the chassis expanded by the capsule radius.
            float side = Mathf.Sign(p.x);
            float sideTravel = Mathf.Abs(p.x) > 1.16f && direction.x * side < -.001f
                ? (Mathf.Abs(p.x) - 1.53f) / Mathf.Abs(direction.x) : float.NegativeInfinity;
            float rearTravel = p.z < -3.49f && direction.z > .001f
                ? (-3.86f - p.z) / direction.z : float.NegativeInfinity;
            bool rear = rearTravel > sideTravel;
            if (float.IsNegativeInfinity(Mathf.Max(sideTravel, rearTravel))) return;
            Step = Mathf.Clamp(Mathf.Max(sideTravel, rearTravel), 0f, .55f);
            Vector3 stance = p + direction * Step;
            float span = distance - Step;
            Depth = Mathf.InverseLerp(.62f, MaxSpan, span);
            if (span > MaxSpan || stance.z > -1.04f) return;
            Reachable = true;
            // Rest the free palm on the top face of the rail or tailgate.
            Vector3 support = rear
                ? new Vector3(Mathf.Clamp(stance.x, -.85f, .85f), 1.335f, -3.41f)
                : new Vector3(side * 1.08f, 1.335f, Mathf.Clamp(stance.z, -3.04f, -1.36f));
            rail = truck.TransformPoint(support);
            along = rear ? truck.right : truck.forward;
        }

        internal void Lean(Transform hips, Transform spine, Vector3 feet, float phase)
        {
            Vector3 forward = Vector3.ProjectOnPlane(Contact - feet, Vector3.up).normalized;
            Vector3 axis = Vector3.Cross(Vector3.up, forward);
            float low = Mathf.InverseLerp(1.48f, .97f, Contact.y - feet.y);
            float weight = Ease(0f, .36f, phase) * (1f - Ease(.5f, 1f, phase));
            float pitch = (5f + 38f * Depth + 15f * low) * weight;
            hips.position += (forward * (.035f + .12f * Depth) - Vector3.up * (.055f * low)) * weight;
            hips.rotation = Quaternion.AngleAxis(pitch * .4f, axis) * hips.rotation;
            spine.rotation = Quaternion.AngleAxis(pitch * .6f, axis) * spine.rotation;
        }

        // Both pickup and placement traverse this path. Rotate around the box
        // centre so an offset pivot cannot sweep a long tool through the rail.
        internal void OverRail(LootItem item, Vector3 bed, Quaternion resting, Vector3 carry,
            Quaternion held, float lift, out Vector3 position, out Quaternion rotation)
        {
            float across = Ease(.25f, .8f, lift);
            rotation = Quaternion.Slerp(resting, held, across);
            var box = item.CarryBox;
            Vector3 scale = item.transform.lossyScale;
            Vector3 pivot = Vector3.Scale(box.center, scale);
            Vector3 half = Vector3.Scale(box.size, scale) * .5f;
            Vector3 up = Quaternion.Inverse(rotation) * Vector3.up;
            float radius = Vector3.Dot(half, new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)));
            Vector3 from = bed + resting * pivot;
            Vector3 to = carry + held * pivot;
            Vector3 center = Vector3.Lerp(from, to, across);
            float high = Mathf.Max(RailHeight + radius + .075f, Mathf.Max(from.y, to.y));
            center.y = Mathf.Lerp(Mathf.Lerp(from.y, high, Ease(0f, .25f, lift)),
                to.y, Ease(.8f, 1f, lift));
            position = center - rotation * pivot;
        }

        internal void Brace(Transform hand, Transform player, float phase)
        {
            if (!Reachable) return;
            float weight = Ease(.32f, .7f, Depth) * Ease(0f, .28f, phase) * (1f - Ease(.58f, .94f, phase));
            if (weight <= 0f || !hand || !hand.parent || !hand.parent.parent) return;
            Vector3 contact = rail + along * Vector3.Dot(-player.right * .23f, along);
            Vector3 fingers = player.forward;
            Vector3 wrist = contact + WeaponGrip.WristOffset(hand, fingers, Vector3.down);
            Vector3 target = Vector3.Lerp(hand.position, wrist, weight)
                + Vector3.up * (.14f * Mathf.Sin(Mathf.PI * weight));
            Quaternion rest = hand.rotation;
            WeaponGrip.FixedWrist(hand, target, fingers, Vector3.down, -player.right);
            hand.rotation = Quaternion.Slerp(rest, hand.rotation, weight);
        }

        static float Ease(float a, float b, float phase) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, phase));
    }
}
