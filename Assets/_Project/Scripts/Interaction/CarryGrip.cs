using GraveRobbers.Player;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public static class CarryGrip
    {
        public static void Apply(Transform player, LootItem loot)
        {
            BoxCollider box = loot.CarryBox;
            if (box == null)
                return;

            Transform character = player.Find("Character");
            Transform chest = Find(character, "spine.003");
            Transform head = Find(character, "spine.005");
            Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Quaternion rotation = Quaternion.LookRotation(forward);
            Vector3 scale = box.transform.lossyScale;
            Vector3 half = Vector3.Scale(box.size, scale) * 0.5f;
            CharacterController body = player.GetComponent<CharacterController>();
            loot.SetCarrier(body);
            Vector3 axis = body != null ? player.TransformPoint(body.center) : player.position;
            float radius = body != null ? body.radius * Mathf.Max(player.lossyScale.x, player.lossyScale.z) : 0.35f;
            float near = radius + 0.025f;
            if (chest != null)
                near = Mathf.Max(near, Vector3.Dot(chest.position - axis, forward) + 0.21f);

            Transform left = Find(character, "hand.L");
            Transform rightHand = Find(character, "hand.R");
            float shoulders = left != null && rightHand != null
                ? (left.parent.parent.position.y + rightHand.parent.parent.position.y) * .5f
                : player.position.y + 1.46f;
            Vector3 rear = axis + forward * near;

            if (loot.leftPalm != loot.rightPalm)
            {
                Quaternion local = Quaternion.Euler(loot.carryEuler);
                Vector3 l = local * Vector3.Scale(loot.leftPalm, scale);
                Vector3 r = local * Vector3.Scale(loot.rightPalm, scale);
                if (loot.IsWeapon)
                {
                    // Follow the avatar's facing. Anchor the hands, not the end of the box.
                    float span = l.z - r.z;
                    float behind = half.z + box.center.z * scale.z + r.z;
                    float longPose = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .19f, behind));
                    float lateral = Mathf.Lerp(.105f, .215f, longPose);
                    float distance = Mathf.Clamp(.52f - span, .20f, .38f);
                    float pitch = player.TryGetComponent(out PlayerController controller) ? controller.LookPitch : 0f;
                    float kick = loot.Kick;
                    // Only the rendered pose eases out. Camera and network look retain their full range.
                    float posePitch = PosePitch(pitch - 7f * kick);
                    rotation *= Quaternion.Euler(posePitch, -11f * longPose, 0);
                    Vector3 aim = rotation * Vector3.forward;
                    Vector3 down = rotation * Vector3.down;
                    Vector3 shoulder = axis + right * lateral;
                    shoulder.y = shoulders;
                    Vector3 anchor = shoulder + aim * (distance - .045f * kick) + down * (.035f * longPose);
                    float steep = Mathf.SmoothStep(0, 1, Mathf.Abs(posePitch) / 55f);
                    float clearance = Mathf.Lerp(.14f, .23f, steep);
                    anchor += forward * Mathf.Max(0f, clearance - Vector3.Dot(anchor - shoulder, forward));
                    // Translate the entire pose so both contacts remain reachable without stretching bones.
                    Vector3 separation = rotation * (l - r);
                    anchor = WeaponGrip.ReachableContact(rightHand, anchor);
                    anchor = WeaponGrip.ReachableContact(left, anchor + separation) - separation;
                    // Keep the rear of long props outside the chest even after the reach correction.
                    if (longPose > 0f && chest != null)
                    {
                        float chestSide = Vector3.Dot(anchor - chest.position, right);
                        float correction = Mathf.Max(0f, .235f - chestSide) * longPose;
                        anchor += right * correction;
                        anchor = WeaponGrip.ReachableContact(left, anchor + separation, right) - separation;
                    }
                    Vector3 origin = anchor - rotation * r;
                    loot.PlaceAt(origin, rotation * local);
                    Vector3 bend = Vector3.Lerp(Vector3.down, -forward, Mathf.Clamp01(posePitch / 52f));
                    WeaponGrip.Plant(left, origin + rotation * l, down, aim, -right, bend);
                    WeaponGrip.Plant(rightHand, anchor, right, aim, right, bend);
                    return;
                }

                // Project the oriented collider onto the player's forward axis.
                Vector3 normal = Quaternion.Inverse(local) * Vector3.forward;
                float depth = Vector3.Dot(half, new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z)));
                Vector3 pivot = rear - right * ((l.x + r.x) * .5f)
                    + forward * (depth - Vector3.Dot(normal, Vector3.Scale(box.center, scale)));
                pivot.y = shoulders - .13f - Mathf.Max(l.y, r.y);
                loot.PlaceAt(pivot, rotation * local);
                WeaponGrip.Plant(left, pivot + rotation * l, Vector3.down, forward, -right);
                WeaponGrip.Plant(rightHand, pivot + rotation * r, loot.rightPalmOnSide ? right : Vector3.down, forward, right);
                return;
            }

            rear.y = shoulders - .23f;
            if (head != null)
                rear.y = Mathf.Min(rear.y, head.position.y - .10f - half.y);
            rear.y = Mathf.Max(rear.y, player.position.y + half.y + .08f);
            loot.PlaceAt(rear + forward * half.z - rotation * Vector3.Scale(box.center, scale), rotation);
            PlantSide(left, rear, -right, forward, half);
            PlantSide(rightHand, rear, right, forward, half);
        }

        static float PosePitch(float pitch)
        {
            const float start = 25f;
            float excess = Mathf.Abs(pitch) - start;
            if (excess <= 0f)
                return pitch;

            float range = pitch > 0f ? 24f : 33f;
            return Mathf.Sign(pitch) * (start + range * (float)System.Math.Tanh(excess / range));
        }

        static void PlantSide(Transform hand, Vector3 rear, Vector3 side, Vector3 forward, Vector3 half)
        {
            if (hand == null)
                return;
            Transform elbow = hand.parent;
            Vector3 shoulder = elbow.parent.position;
            float reach = Vector3.Distance(shoulder, elbow.position) + Vector3.Distance(elbow.position, hand.position) - .008f;
            Vector3 face = rear + side * half.x;
            float lateral = Vector3.Dot(face - shoulder, side) + .03f;
            float along = Vector3.Dot(face - shoulder, forward);
            float vertical = Mathf.Sqrt(Mathf.Max(0, reach * reach - lateral * lateral - along * along));
            float margin = Mathf.Max(0, half.y - .055f);
            face.y = Mathf.Clamp(shoulder.y - Mathf.Min(.19f, vertical), rear.y - margin, rear.y + margin);
            float dy = face.y - shoulder.y;
            float depth = Mathf.Sqrt(Mathf.Max(0, reach * reach - lateral * lateral - dy * dy)) - along + .085f;
            face += forward * Mathf.Clamp(depth, .018f, Mathf.Min(.11f, half.z));
            WeaponGrip.Plant(hand, face, side, forward, side);
        }

        static Transform Find(Transform root, string bone)
        {
            if (root == null || root.name == bone)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform match = Find(root.GetChild(i), bone);
                if (match != null)
                    return match;
            }
            return null;
        }
    }
}
