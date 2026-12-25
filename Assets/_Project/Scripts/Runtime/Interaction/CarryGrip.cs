using GraveRobbers.Player;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public static class CarryGrip
    {
        internal static Pose SwordMount(Transform player)
        {
            var character = player.Find("Character");
            var chest = Find(character, "spine.003");
            var hips = Find(character, "spine");
            Vector3 up = chest && hips ? (chest.position - hips.position).normalized : player.up;
            if (up.sqrMagnitude < .5f) up = player.up;
            Vector3 forward = Vector3.Cross(player.right, up).normalized;
            Vector3 blade = (-player.right*.48f-up*.62f-forward*.62f).normalized;
            Quaternion rotation = Quaternion.LookRotation(Vector3.Cross(player.right,blade),blade);
            Vector3 belt = hips ? hips.position : player.position+up*.96f;
            Vector3 position = belt-player.right*.19f+forward*.08f+up*.12f;
            return new Pose(position,rotation);
        }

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
            Vector3 belt = hips ? hips.position : player.position+up*.96f;
            if (loot.TryGetComponent<MeleeSword>(out _))
            {
                var mount = SwordMount(player);
                loot.PlaceAt(mount.position,mount.rotation);
                return;
            }
            if (loot.IsMeleeTool)
            {
                rotation = Quaternion.LookRotation(Vector3.Cross(forward,up+player.right*.48f),up+player.right*.48f);
                if (!loot.TryGetComponent<MeleeAxe>(out _))
                {
                    center = belt-forward*.19f+player.right*.135f;
                    rotation = Quaternion.LookRotation(forward,player.right-up*.32f);
                }
            }
            if (loot.IsWeapon && loot.name.StartsWith("Weapon_M1911"))
            {
                center = belt+player.right*.24f-up*.11f;
                rotation = Quaternion.LookRotation(-up-forward*.12f,forward)*Quaternion.Euler(loot.carryEuler);
            }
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
            if (loot.TryGetComponent<RouteMapProp>(out var routeMap))
            {
                routeMap.Carry(player, left, rightHand, body, shoulders);
                return;
            }
            Vector3 rear = axis + forward * near;

            if (leftHand && (loot.IsMeleeTool || loot.CanFireOneHanded))
            {
                float before = axis.y;
                PickupSystem.SwingWeapon(player,ref axis,ref rotation,.45f,1,loot.IsWeapon,true);
                shoulders += axis.y-before;
                EquipmentPose.OffHand(loot,left,axis,shoulders,rotation);
                return;
            }

            if (loot.TryGetComponent(out MeleeSickle sickle))
            {
                sickle.Pose(player,rightHand,axis,shoulders);
                return;
            }
            if (loot.TryGetComponent(out MeleeStake stake))
            {
                stake.Pose(player,rightHand,axis,shoulders);
                return;
            }
            if (loot.TryGetComponent(out MeleeSword sword))
            {
                sword.Pose(player,rightHand,axis,shoulders);
                return;
            }
            if (loot.TryGetComponent(out MeleeHammer hammer))
            {
                hammer.Pose(player,rightHand,axis,shoulders);
                return;
            }
            if (loot.TryGetComponent(out MeleeAxe axe))
            {
                axe.Pose(player, rightHand, axis, shoulders);
                return;
            }
            if (loot.IsGrenade)
            {
                GrenadePose.Carry(loot, rightHand, left, axis, shoulders, rotation);
                return;
            }
            if (loot.TryGetComponent(out AntisepticBottle antiseptic))
            {
                antiseptic.Carry(player, leftHand ? left : rightHand, shoulders, leftHand);
                return;
            }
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
                    if (player.TryGetComponent<PlayerController>(out var carrier))
                        grip += (forward * .105f + Vector3.up * .125f) * carrier.CrouchAmount;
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
                        float reach = Ease(digPhase, 0f, .31f);
                        float push = Ease(digPhase, .30f, .54f);
                        float lift = Ease(digPhase, .54f, .76f);
                        float tip = Ease(digPhase, .66f, .84f);
                        float recover = Ease(digPhase, .81f, 1f);
                        float weight = reach * (1f - recover);
                        float lean = weight * (1f - .76f * lift);
                        GroundPickupPose.DigCrouch(character, forward, lean);
                        Transform spine = Find(character, "spine.001");
                        if (spine)
                            spine.rotation = rotation * Quaternion.Euler(lean * (36f + 6f * push),
                                weight * (5f - 14f * lift), 0f) * Quaternion.Inverse(rotation) * spine.rotation;

                        // Slide along the surface before levering the blade up and rolling it out.
                        Vector3 handle = new(.16f, .87f - .065f * push, .23f + .13f * push);
                        handle = Vector3.Lerp(handle, new Vector3(.24f, .98f, .39f), lift);
                        Vector3 stroke = player.position + rotation * handle;
                        float length = (box.center.z + box.size.z * .5f) * scale.z - r.z;
                        Vector3 travel = rotation * Quaternion.Euler(0f, -8f - 24f * lift, 0f) * Vector3.forward;
                        // Sample the contact point throughout the stroke so a raised grave edge
                        // cannot flip the blade pitch when the shovel sweeps sideways.
                        float ground = GroundHeight(player, player.position + forward * 1.18f + right * .035f);
                        l.z -= .33f * lean;
                        Quaternion swing = Quaternion.identity;
                        // Refit the angle after the arm limits move the handle.
                        for (int pass = 0; pass < 3; pass++)
                        {
                            float slope = Mathf.Clamp((stroke.y - ground + .025f) / length, .25f, .94f);
                            float angle = Mathf.Lerp(Mathf.Asin(slope) * Mathf.Rad2Deg, 9f, lift);
                            swing = Quaternion.LookRotation(travel) * Quaternion.Euler(angle, 0f, 32f * tip);
                            Vector3 span = swing * (l - r);
                            stroke = WeaponGrip.ReachableContact(left, stroke + span) - span;
                            stroke = WeaponGrip.ReachableContact(rightHand, stroke);
                        }
                        grip = Vector3.Lerp(grip, stroke, weight);
                        orientation = Quaternion.Slerp(orientation, swing, weight);
                        shaft = orientation * Vector3.forward;
                    }
                    Vector3 offset = orientation * (l - r);
                    grip = WeaponGrip.ReachableContact(left, grip + offset) - offset;
                    grip = WeaponGrip.ReachableContact(rightHand, grip);
                    loot.PlaceAt(grip - orientation * r, orientation);
                    WeaponGrip.GripShaft(left, grip + offset, shaft, right, l.z - r.z);
                    // Keep the elbow behind the D grip even when the wrist passes under the shoulder.
                    Vector3 guide = right * .3f + Vector3.down * .4f - forward * .8f;
                    WeaponGrip.Plant(rightHand, grip, orientation * Vector3.up, shaft, right, guide);
                    WeaponGrip.ShovelArmRoll(left, -1f, 1f - release);
                    WeaponGrip.ShovelArmRoll(rightHand, 1f, 1f - release);
                    return;
                }
                if (loot.IsWeapon)
                {
                    if (loot.IsLauncher)
                    {
                        LauncherPose.Apply(player, loot, rightHand, singleHandWeapon ? null : left, axis,
                            shoulders, rotation, reload, reloadPhase, lowered);
                        return;
                    }
                    // The Benelli fore-end is centred under the tube. Its grip is 28 mm wide.
                    bool wrapGrip = GripTightness(loot) > 0f;
                    bool benelli = loot.name.StartsWith("Weapon_Bennelli_M4", System.StringComparison.OrdinalIgnoreCase);
                    if (benelli)
                    {
                        l = local * Vector3.Scale(new Vector3(0f, -.052f, -.078f), scale);
                        r = local * Vector3.Scale(new Vector3(-.014f, -.103f, .205f), scale);
                    }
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
                    PickupSystem.SwingWeapon(player,ref anchor,ref rotation,longPose,
                        (1-reload)*(1-Mathf.Clamp01(kick)),true);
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
                        ready.y = shoulders - .20f;
                        anchor = Vector3.Lerp(anchor, WeaponGrip.ReachableContact(rightHand, ready), downLook);
                    }
                    if ((!singleHandWeapon || loot.CanShootWithLeftOccupied) &&
                        player.TryGetComponent(out PickupSystem pickup))
                    {
                        Quaternion look = Quaternion.LookRotation(forward) * Quaternion.Euler(pitch, 0f, 0f);
                        Vector3 target = pickup.RifleTarget(loot, look * Vector3.forward);
                        Vector3 muzzle = local * Vector3.Scale(loot.flashPoint, scale) - r;
                        Quaternion recoil = Quaternion.Euler(-7f * kick, 0f, 0f);
                        // Keep the support forearm in front of the eyes as the barrel goes vertical.
                        // Move the grip before convergence so the muzzle still tracks the sight ray.
                        float overhead = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-35f, -78f, pitch))
                            * (1f - reload) * longPose;
                        if (!singleHandWeapon && overhead > 0f)
                        {
                            Vector3 raised = shoulder - right * .09f + forward * .39f - Vector3.up * .085f;
                            anchor = Vector3.Lerp(anchor, raised, overhead);
                        }
                        Vector3 readyOffset = new Vector3(Mathf.Lerp(lateral, .235f, longPose),
                            -.16f - .035f * longPose, Mathf.Max(.18f, distance - .075f) - .045f * kick);
                        anchor = pickup.ReadyGrip(anchor, look, readyOffset, (1f - reload) * (1f - lowered));
                        anchor = WeaponGrip.ReachableContact(rightHand, anchor);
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
                        pickup.AlignSight(loot,look,muzzle,kick,ref anchor,ref rotation);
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
                        // Seat the palm against the narrower handguards without shifting the muzzle.
                        if (wrapGrip && !IsM107(loot)) support -= down * (benelli ? .018f : .014f);
                        // Draw the support hand down, seat the magazine, then return to the fore-end.
                        float pull = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.2f, .68f, reloadPhase));
                        Vector3 magazine = anchor + aim * .055f + down * (.105f + .18f * pull) - right * (.045f + .09f * pull);
                        // Wrap across the fore-end instead of laying the fingers along the barrel.
                        Vector3 wrap = Vector3.Slerp(aim, rotation * Vector3.right, (wrapGrip ? .88f : .72f) * (1f - reload));
                        WeaponGrip.Plant(left, Vector3.Lerp(support, magazine, reload), down, wrap, -right, bend,
                            wrapGrip ? 1f - reload : 0f);
                    }
                    // Let the firing elbow swing out as the muzzle drops. Keeping both
                    // elbows down here points the fingers back up through the trigger guard.
                    Vector3 firingGuide = Vector3.Lerp(bend, right * .42f + Vector3.up * .24f, downLook);
                    bool hasTrigger = benelli || IsM107(loot);
                    WeaponGrip.Plant(rightHand, anchor, rotation * Vector3.right, aim, right, firingGuide);
                    if (hasTrigger && reload < 1f)
                    {
                        var trigger = new Vector3(0f, -.055f, benelli ? .137f : .128f);
                        WeaponGrip.TriggerHand(rightHand, loot.transform.TransformPoint(trigger),
                            rotation, right, firingGuide, 1f - reload,
                            benelli ? 26f : 30f, benelli ? .035f : .045f);
                    }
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

        internal static bool IsM107(LootItem loot) =>
            loot.name.StartsWith("Weapon_M107", System.StringComparison.OrdinalIgnoreCase);

        // Blend toward the smaller curl radius for narrow fore-ends.
        internal static float GripTightness(LootItem loot)
        {
            string model = loot.name;
            if (loot.IsLauncher) return .34f;
            if (model.StartsWith("Weapon_Bennelli_M4", System.StringComparison.OrdinalIgnoreCase)) return .78f;
            if (model.StartsWith("Weapon_M4_8", System.StringComparison.OrdinalIgnoreCase)) return .48f;
            if (model.StartsWith("Weapon_AK74", System.StringComparison.OrdinalIgnoreCase)) return .56f;
            return IsM107(loot) ? .45f : 0f;
        }

        internal static Quaternion AlignBarrel(Quaternion look, Vector3 grip, Vector3 muzzle, Vector3 target)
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

        static readonly RaycastHit[] SoilHits = new RaycastHit[12];

        static float GroundHeight(Transform player, Vector3 point)
        {
            Vector3 origin = new(point.x, player.position.y + .75f, point.z);
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, SoilHits, 1.5f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = SoilHits[i];
                if (!hit.rigidbody && hit.normal.y >= .7f && !hit.transform.IsChildOf(player))
                    nearest = Mathf.Min(nearest, hit.distance);
            }
            return float.IsInfinity(nearest) ? player.position.y : origin.y - nearest;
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
