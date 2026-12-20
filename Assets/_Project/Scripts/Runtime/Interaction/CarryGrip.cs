using GraveRobbers.Player;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public static class CarryGrip
    {
        public static void ApplyHolstered(Transform player, LootItem loot)
        {
            BoxCollider box = loot.CarryBox;
            if (!box) return;
            loot.SetCarrier(player.GetComponent<CharacterController>());
            var character = player.Find("Character");
            var chest = Find(character, "spine.003");
            var hips = Find(character, "spine");
            Vector3 up = chest && hips ? (chest.position - hips.position).normalized : player.up;
            if (up.sqrMagnitude < .5f) up = player.up;
            Vector3 forward = Vector3.Cross(player.right, up).normalized;
            Quaternion rotation = Quaternion.LookRotation(-up + player.right * .48f, -forward);
            Vector3 center = (chest ? chest.position - up * .12f : player.position + up * 1.24f)
                - forward * .23f;
            Vector3 pivot = center - rotation * Vector3.Scale(box.center, loot.transform.lossyScale);
            loot.PlaceAt(pivot, rotation);
        }

        public static void Apply(Transform player, LootItem loot, float digPhase = -1f, float release = 0f,
            bool leftHand = false, bool singleHandWeapon = false, float reload = 0f, float reloadPhase = 0f, float lowered = 0f, float stride = 0f, float gait = 0f)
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

            if (loot.OneHanded)
            {
                Vector3 hip = axis;
                hip.y = shoulders - .50f;
                HeirloomGrip.CarryRight(loot, leftHand ? left : rightHand, hip, rotation, 0f, leftHand, stride, gait);
                return;
            }

            if (loot.leftPalm != loot.rightPalm)
            {
                if (loot.TryGetComponent<Heirloom>(out _))
                {
                    HeirloomGrip.Carry(loot, left, rightHand, rear, shoulders, rotation);
                    return;
                }
                Quaternion local = Quaternion.Euler(loot.carryEuler);
                Vector3 l = local * Vector3.Scale(loot.leftPalm, scale);
                Vector3 r = local * Vector3.Scale(loot.rightPalm, scale);
                if (loot.fuelCan)
                {
                    // Place the wrist in the open handle and brace the tank with the other hand.
                    Vector3 grip = axis + right * .085f + forward * .425f;
                    grip.y = shoulders - .245f;
                    Vector3 support = rotation * (l - r);
                    Vector3 rightOffset = CanWrist(rightHand, forward, Vector3.up);
                    Vector3 leftOffset = CanWrist(left, forward, right);
                    // Translate the rigid can, preserving both contacts on shorter avatars.
                    for (int i = 0; i < 4; i++)
                    {
                        grip += WeaponGrip.ReachCorrection(left, grip + support + leftOffset);
                        grip += WeaponGrip.ReachCorrection(rightHand, grip + rightOffset);
                    }
                    loot.PlaceAt(grip - rotation * r, rotation * local);
                    WeaponGrip.FixedWrist(rightHand, grip + rightOffset, forward, Vector3.up, right);
                    WeaponGrip.FixedWrist(left, grip + support + leftOffset, forward, right, -right);
                    return;
                }
                if (loot.IsShovel)
                {
                    // Right hand on the D grip, left hand on the wrapped shaft.
                    Vector3 shaft = (-right * .83f + forward * .46f + Vector3.up * .31f).normalized;
                    Quaternion orientation = Quaternion.LookRotation(shaft, -forward + Vector3.up * .5f);
                    Vector3 grip = axis + right * .30f + forward * .24f;
                    grip.y = shoulders - .39f;
                    if (release > 0f)
                    {
                        // Ease the D grip clear of the capsule before opening the hands.
                        grip += (forward * .18f + Vector3.up * .15f - right * .025f) * release;
                        shaft = Vector3.Slerp(shaft, (-right + Vector3.up * .12f).normalized, release);
                        orientation = Quaternion.LookRotation(shaft, Vector3.Slerp(orientation * Vector3.up, -forward, release));
                    }
                    if (digPhase >= 0 && digPhase < 1)
                    {
                        // Wind up, drive the tip down, lever the blade back, then recover.
                        float lift = Ease(digPhase, 0, .24f);
                        float strike = Ease(digPhase, .24f, .48f);
                        float scoop = Ease(digPhase, .54f, .77f);
                        float recover = Ease(digPhase, .77f, 1f);
                        float lean = strike * (1 - recover);
                        Transform spine = Find(character, "spine.001");
                        if (spine != null)
                            spine.rotation = rotation * Quaternion.Euler(lean * (53 - 38 * scoop),
                                (lift * 12 - strike * 18 - scoop * 9) * (1 - recover), 0)
                                * Quaternion.Inverse(rotation) * spine.rotation;

                        Vector3 handle = Vector3.Lerp(new Vector3(.28f, 1.44f, .23f),
                            new Vector3(.075f, 1.08f, .39f), strike);
                        handle = Vector3.Lerp(handle, new Vector3(.28f, .96f, .19f), scoop);
                        float weight = lift * (1 - recover);
                        grip = Vector3.Lerp(grip, player.position + rotation * handle, weight);
                        Vector3 direction = Vector3.Slerp(new Vector3(-.58f, -.21f, .79f),
                            new Vector3(-.09f, -.97f, .23f), strike);
                        direction = Vector3.Slerp(direction, new Vector3(-.51f, -.22f, .83f), scoop);
                        Quaternion swing = Quaternion.LookRotation(rotation * direction, -forward);
                        orientation = Quaternion.Slerp(orientation, swing, weight);
                        shaft = orientation * Vector3.forward;
                        // Slide the supporting hand up the shaft to keep both arms in reach.
                        l.z -= .32f * lean * (1 - scoop);
                    }
                    Vector3 offset = orientation * (l - r);
                    grip = WeaponGrip.ReachableContact(left, grip + offset) - offset;
                    grip = WeaponGrip.ReachableContact(rightHand, grip);
                    loot.PlaceAt(grip - orientation * r, orientation);
                    WeaponGrip.Plant(left, grip + offset, Vector3.down, forward, -right, Vector3.down);
                    WeaponGrip.Plant(rightHand, grip, orientation * Vector3.up, shaft, right, Vector3.down);
                    return;
                }
                if (loot.IsWeapon)
                {
                    // Follow the avatar's facing. Anchor the hands, not the end of the box.
                    float span = l.z - r.z;
                    float behind = half.z + box.center.z * scale.z + r.z;
                    float longPose = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .19f, behind));
                    float lateral = Mathf.Lerp(.105f, .215f, longPose);
                    float distance = Mathf.Clamp(.52f - span, .20f, .38f);
                    if (singleHandWeapon && loot.CanFireOneHanded)
                    {
                        lateral = .19f;
                        distance = .44f;
                    }
                    float pitch = player.TryGetComponent(out PlayerController controller) ? controller.LookPitch : 0f;
                    float kick = loot.Kick * (singleHandWeapon ? loot.OneHandRecoilMultiplier : 1f);
                    // Only the rendered pose eases out. Camera and network look retain their full range.
                    float posePitch = PosePitch(pitch - 7f * kick);
                    // Use the low carry pose to position the wrist clear of the torso.
                    lowered = Mathf.SmoothStep(0f, 1f, lowered);
                    posePitch = Mathf.Lerp(posePitch, Mathf.Clamp(17f + pitch * .65f - 7f * kick, -22f, 66f), lowered);
                    rotation *= Quaternion.Euler(Mathf.Lerp(posePitch, 18f, reload),
                        Mathf.Lerp(-11f * longPose, -13f, lowered) - 14f * reload, 28f * reload + 10f * lowered);
                    Vector3 aim = rotation * Vector3.forward;
                    Vector3 down = rotation * Vector3.down;
                    Vector3 shoulder = axis + right * lateral;
                    shoulder.y = shoulders;
                    Vector3 anchor = shoulder + aim * (distance - .045f * kick) + down * (.035f * longPose);
                    // Pivot the wrist with the view independently of the downward barrel angle.
                    float view = Mathf.Clamp(pitch * .72f, -40f, 52f) * Mathf.Deg2Rad;
                    Vector3 lowReady = axis + right * .255f + forward * (.44f * Mathf.Cos(view));
                    lowReady.y = shoulders - .06f - .44f * Mathf.Sin(view);
                    anchor = Vector3.Lerp(anchor, lowReady - aim * (.045f * kick), lowered);
                    float steep = Mathf.SmoothStep(0, 1, Mathf.Abs(posePitch) / 55f);
                    float clearance = Mathf.Lerp(.14f, .23f, steep);
                    anchor += forward * Mathf.Max(0f, clearance - Vector3.Dot(anchor - shoulder, forward));
                    // Translate the entire pose so both contacts remain reachable without stretching bones.
                    Vector3 separation = rotation * (l - r);
                    anchor = WeaponGrip.ReachableContact(rightHand, anchor);
                    if (!singleHandWeapon)
                        anchor = WeaponGrip.ReachableContact(left, anchor + separation) - separation;
                    // Keep the rear of long props outside the chest even after the reach correction.
                    if (longPose > 0f && chest != null)
                    {
                        float chestSide = Vector3.Dot(anchor - chest.position, right);
                        float correction = Mathf.Max(0f, .235f - chestSide) * longPose;
                        anchor += right * correction;
                        if (!singleHandWeapon)
                            anchor = WeaponGrip.ReachableContact(left, anchor + separation, right) - separation;
                    }
                    // Bring the grip forward as the barrel tips down. A rearward elbow
                    // pole otherwise pulls the support forearm through the chest.
                    float downLook = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(25f, 70f, pitch)) * (1f - reload);
                    if (downLook > 0f)
                    {
                        Vector3 ready = axis + forward * .42f + right * (singleHandWeapon ? .24f : .13f);
                        ready.y = shoulders - .12f;
                        anchor = Vector3.Lerp(anchor, WeaponGrip.ReachableContact(rightHand, ready), downLook);
                    }
                    if (!loot.CanFireOneHanded && (!singleHandWeapon || loot.CanShootWithLeftOccupied) &&
                        player.TryGetComponent(out PickupSystem pickup))
                    {
                        Quaternion look = Quaternion.LookRotation(forward) * Quaternion.Euler(pitch, 0f, 0f);
                        Vector3 target = pickup.RifleTarget(loot, look * Vector3.forward);
                        Vector3 muzzle = local * Vector3.Scale(loot.flashPoint, scale) - r;
                        Quaternion recoil = Quaternion.Euler(-7f * kick, 0f, 0f);
                        Quaternion aligned = AlignBarrel(look, anchor, muzzle, target) * recoil;
                        if (!singleHandWeapon)
                        {
                            // Refit the support arm after aiming, then converge from the adjusted grip.
                            separation = aligned * (l - r);
                            Vector3 supported = WeaponGrip.ReachableContact(left, anchor + separation, right) - separation;
                            anchor = Vector3.Lerp(supported, anchor, reload);
                            aligned = AlignBarrel(look, anchor, muzzle, target) * recoil;
                        }
                        rotation = Quaternion.Slerp(aligned, rotation, reload);
                        aim = rotation * Vector3.forward;
                        down = rotation * Vector3.down;
                    }
                    Vector3 origin = anchor - rotation * r;
                    loot.PlaceAt(origin, rotation * local);
                    Vector3 bend = Vector3.Lerp(Vector3.down, -forward, Mathf.Clamp01(posePitch / 52f));
                    bend = Vector3.Lerp(bend, Vector3.down + forward * .32f, downLook);
                    if (!singleHandWeapon)
                    {
                        Vector3 support = origin + rotation * l;
                        // Draw the support hand down, seat the magazine, then return to the fore-end.
                        float pull = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.2f, .68f, reloadPhase));
                        Vector3 magazine = anchor + aim * .055f + down * (.105f + .18f * pull) - right * (.045f + .09f * pull);
                        WeaponGrip.Plant(left, Vector3.Lerp(support, magazine, reload), down, aim, -right, bend);
                    }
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

        // The palm surface on the four player meshes is 39 mm from the hand bone.
        internal static Vector3 CanWrist(Transform hand, Vector3 fingers, Vector3 normal) =>
            WeaponGrip.WristOffset(hand, fingers, normal) - normal * .009f;

        static Quaternion AlignBarrel(Quaternion look, Vector3 grip, Vector3 muzzle, Vector3 target)
        {
            // Rotate about the palm. The barrel line is offset from the grip in both X and Y.
            Vector3 delta = target - grip;
            if (Vector3.Dot(delta, look * Vector3.forward) <= muzzle.z)
                return look; // A surface inside the gun's length cannot be aimed at from the muzzle.

            muzzle.z = Mathf.Sqrt(Mathf.Max(0f, delta.sqrMagnitude - muzzle.x * muzzle.x - muzzle.y * muzzle.y));
            return Quaternion.FromToRotation(look * muzzle, delta) * look;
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

        static float Ease(float phase, float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, phase));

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

        internal static Transform Find(Transform root, string bone)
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
