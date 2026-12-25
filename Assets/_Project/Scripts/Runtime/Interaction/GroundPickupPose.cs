using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Procedural pickup presentation. The server owns the pickup and its timing.
    public static class GroundPickupPose
    {
        public struct ArmFrame
        {
            public Quaternion Upper, Lower, Hand;
            public bool Valid;
        }

        public struct Arms
        {
            public ArmFrame Left, Right;
        }

        public static Arms CaptureArms(Animator animator)
        {
            if (animator == null) return default;
            return new Arms
            {
                Left = CaptureArm(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand),
                Right = CaptureArm(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand)
            };
        }

        static ArmFrame CaptureArm(Animator animator, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand)
        {
            Transform u = animator.GetBoneTransform(upper), l = animator.GetBoneTransform(lower),
                h = animator.GetBoneTransform(hand);
            if (u == null || l == null || h == null) return default;
            return new ArmFrame { Upper = u.localRotation, Lower = l.localRotation, Hand = h.localRotation, Valid = true };
        }

        static float Ease(float a, float b, float t)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        }

        public static Animator Prepare(Transform player, float phase, float pickupHeight) =>
            Prepare(player, phase, pickupHeight, default);

        internal static Animator Prepare(Transform player, float phase, float pickupHeight, CargoReach cargo)
        {
            Transform character = player.Find("Character");
            if (character == null) return null;
            Animator animator = character.GetComponentInChildren<Animator>(true);
            if (animator == null || !animator.isHuman || !animator.isActiveAndEnabled)
                return null;

            float bend = Ease(0f, .42f, phase) * (1f - Ease(.48f, 1f, phase));
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (hips == null || spine == null || leftFoot == null || rightFoot == null)
                return null;

            Vector3 left = leftFoot.position, right = rightFoot.position;
            Quaternion leftRot = leftFoot.rotation, rightRot = rightFoot.rotation;
            float crouch = player.TryGetComponent<GraveRobbers.Player.PlayerController>(out var mover)
                ? mover.CrouchAmount : 0f;
            if (cargo.Active) cargo.Lean(hips, spine, player.position, phase);
            else
            {
                hips.position += (-Vector3.up * .22f * (1f - crouch) + player.forward * .06f) * bend;
                float low = Mathf.InverseLerp(.65f, .03f, pickupHeight);
                float ground = Mathf.InverseLerp(.22f, .04f, pickupHeight);
                hips.rotation = Quaternion.AngleAxis((42f * low + 21f * ground) * (1f - .7f * crouch) * bend, player.right) * hips.rotation;
                spine.rotation = Quaternion.AngleAxis((38f - 5f * low) * bend, player.right) * spine.rotation;
            }
            Solve(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftFoot, left, player.forward);
            Solve(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
                HumanBodyBones.RightFoot, right, player.forward);
            leftFoot.rotation = leftRot;
            rightFoot.rotation = rightRot;
            return animator;
        }

        internal sealed class PlacementContacts
        {
            public Pose Left, Right;
            public bool Released, Valid;
        }

        public static void Apply(Animator animator, LootItem loot, Vector3 start,
            Quaternion startRotation, float phase, Arms arms) =>
            Apply(animator, loot, start, startRotation, phase, arms, null);

        internal static void Apply(Animator animator, LootItem loot, Vector3 start,
            Quaternion startRotation, float phase, Arms arms, PlacementContacts contacts,
            bool leftOnly = false, bool rightOnly = false, CargoReach cargo = default)
        {
            bool released = contacts != null && contacts.Released;
            Vector3 carryPosition = loot.transform.position;
            Quaternion carryRotation = loot.transform.rotation;
            bool can = loot.fuelCan;
            bool heirloom = loot.TryGetComponent<Heirloom>(out _);
            float lift = Ease(can ? .48f : heirloom ? .46f : .38f, 1f, phase);
            float reach = Ease(0f, can ? .32f : .38f, phase);
            Vector3 position = Vector3.Lerp(start, carryPosition, lift)
                + Vector3.up * (.06f * Mathf.Sin(lift * Mathf.PI));
            Quaternion rotation = Quaternion.Slerp(startRotation, carryRotation, lift);
            bool axe = loot.IsMeleeTool;
            bool plantedStake = axe && loot.TryGetComponent<MeleeStake>(out _) &&
                (startRotation*Vector3.up).y<-.88f;
            if (axe)
            {
                // Make room underneath the grip, lifting the heel before the head.
                float scoop = Ease(.26f,.4f,phase)*(1-Ease(.42f,.72f,phase));
                rotation = Quaternion.Slerp(startRotation,carryRotation,Ease(.04f,.92f,lift));
                Vector3 shaft = startRotation*Vector3.up;
                Vector3 tilt = Vector3.Cross(shaft,Vector3.down);
                if (tilt.sqrMagnitude>.5f)
                {
                    var tip = Quaternion.AngleAxis(6f*scoop,tilt);
                    position += (shaft-tip*shaft)*.46f;
                    rotation = tip*rotation;
                }
            }
            if (cargo.Active)
            {
                cargo.OverRail(loot, start, startRotation, carryPosition, carryRotation, lift, out position, out rotation);
            }
            else if (contacts == null && CargoBed.Contains(start))
            {
                // Lift vertically above the sides before drawing the load toward the chest.
                float across = Ease(.25f, .8f, lift);
                position = Vector3.Lerp(start, carryPosition, across);
                float high = Mathf.Max(start.y + .52f, carryPosition.y);
                position.y = Mathf.Lerp(Mathf.Lerp(start.y, high, Ease(0f, .25f, lift)),
                    carryPosition.y, Ease(.8f, 1f, lift));
                rotation = Quaternion.Slerp(startRotation, carryRotation, across);
            }
            if (can && !cargo.Active)
            {
                // Raise the weight before drawing it in, then settle into the carry pose.
                float arc = Mathf.Sin(lift * Mathf.PI);
                position.y += .045f * arc;
                rotation *= Quaternion.AngleAxis(-5f * arc, Vector3.right);
            }
            // The local X axis points up for guns and down for tools laid on their side.
            Vector3 floorAxis = loot.IsWeapon ? Vector3.right : Vector3.zero;
            if (axe && !plantedStake) floorAxis = Vector3.left;
            if (contacts != null && !released && !cargo.Active && floorAxis != Vector3.zero)
            {
                // Keep the lowest corner of the rotating box above its landing plane.
                var box = loot.CarryBox;
                Vector3 scale = loot.transform.lossyScale;
                Vector3 half = Vector3.Scale(box.size, scale) * .5f;
                Vector3 center = Vector3.Scale(box.center, scale);
                Vector3 normal = startRotation * floorAxis;
                Vector3 up = Quaternion.Inverse(rotation) * normal;
                float radius = Vector3.Dot(half, new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)));
                Vector3 travel = position + rotation * center - (start + startRotation * center);
                position += normal * Mathf.Max(0f, radius - half.x - Vector3.Dot(travel, normal));
            }
            if (animator != null)
            {
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                Transform right = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (left && right && arms.Left.Valid && arms.Right.Valid)
                {
                    Quaternion delta = rotation * Quaternion.Inverse(carryRotation);
                    bool single = loot.OneHanded || rightOnly;
                    var l = released ? contacts.Left : leftOnly ?
                        PalmPickup(left, loot, animator.transform, position, rotation, carryPosition, delta, lift, -1f) :
                        single ? default(Pose) : can ? CanContact(left, false, loot, position, rotation, phase) :
                        heirloom ? HeirloomGrip.Pickup(left, -1, loot, animator.transform,
                            position, rotation, lift, phase) :
                        Contact(left, -1, loot, animator.transform, startRotation, position,
                        rotation, carryPosition, delta, lift);
                    var r = released ? contacts.Right : leftOnly ? default(Pose) :
                        plantedStake ? MeleeStake.RingGrip(right,animator.transform,position,rotation,lift,phase) :
                        axe ? AxeGrip.Scoop(right,animator.transform,position,startRotation,lift,phase) :
                        loot.OneHanded ? PalmPickup(right, loot, animator.transform, position,
                        rotation, carryPosition, delta, lift) : can ? CanContact(right, true, loot, position, rotation, phase) :
                        heirloom ? HeirloomGrip.Pickup(right, 1, loot, animator.transform,
                            position, rotation, lift, phase) :
                        Contact(right, 1, loot, animator.transform, startRotation, position,
                        rotation, carryPosition, delta, lift);
                    // Keep the last hand targets while recovering, even if someone else picks up the prop.
                    if (contacts != null && !released)
                    {
                        contacts.Valid = true;
                        contacts.Left = l;
                        contacts.Right = r;
                    }
                    // Move both shoulders together before solving the arms. A clamped
                    // wrist alone leaves the object floating below the fingertips.
                    Vector3 shift = Vector3.zero;
                    for (int i = 0; i < 4; i++)
                    {
                        if (leftOnly || !single) shift += MissingReach(left, l.position, shift);
                        if (!leftOnly) shift += MissingReach(right, r.position, shift);
                    }
                    if (shift.sqrMagnitude > .000001f)
                        LowerBody(animator, Vector3.ClampMagnitude(shift, .65f) * reach * (1f - Ease(.75f, 1f, lift)));
                    Vector3 side = animator.transform.right * (can || heirloom ? .24f / .42f : .3f);
                    float settle = !released && loot.IsWeapon && CarryGrip.GripTightness(loot) > 0f
                        ? Ease(.32f, 1f, lift) : 0f;
                    if (leftOnly || !single)
                        MoveHand(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
                            HumanBodyBones.LeftHand, arms.Left, l, can ? Ease(.06f, .43f, phase) : reach,
                            leftOnly ? animator.transform.rotation * new Vector3(-.16f, -.42f, -.14f) : -Vector3.up - side,
                            settle, cargo);
                    Vector3 pole = single ? animator.transform.rotation * new Vector3(.16f, -.42f, -.14f)
                        : -Vector3.up + side;
                    if (axe)
                    {
                        pole = animator.transform.rotation * Vector3.Lerp(
                            new Vector3(.12f,-.35f,-.45f),new Vector3(.31f,-.48f,-.14f),lift);
                        settle = Ease(.5f,1f,lift);
                    }
                    if (!leftOnly)
                        MoveHand(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
                            HumanBodyBones.RightHand, arms.Right, r, reach, pole, settle, cargo);
                    if (axe) AxeGrip.Settle(right,r,pole,reach,lift);
                    else
                    if (loot.OneHanded)
                    {
                        Transform palm = leftOnly ? left : right;
                        Quaternion grip = palm.rotation;
                        HeirloomGrip.AlignArm(palm, leftOnly ? -palm.right : palm.right, Ease(.04f, .84f, lift));
                        palm.rotation = grip;
                    }
                }
            }
            if (!released) loot.PlaceAt(position, rotation);
        }

        static Pose PalmPickup(Transform hand, LootItem loot, Transform player, Vector3 position,
            Quaternion rotation, Vector3 carryPosition, Quaternion delta, float lift, float sign = 1f)
        {
            // Approach from above, then roll the palm under the rising item.
            var box = loot.CarryBox;
            Vector3 scale = loot.transform.lossyScale;
            Vector3 centre = position + rotation * Vector3.Scale(box.center, scale);
            Vector3 half = Vector3.Scale(box.size, scale) * .5f;
            Vector3 up = Quaternion.Inverse(rotation) * Vector3.up;
            float height = Vector3.Dot(half, new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)));
            Vector3 fingers = player.forward;
            Vector3 start = centre + Vector3.up * height + WeaponGrip.WristOffset(hand, fingers, Vector3.down);
            Vector3 end = position + delta * (hand.position - carryPosition);
            Quaternion endRotation = delta * hand.rotation;
            WeaponGrip.PoseHand(hand, fingers, Vector3.down);
            float t = Ease(.04f, .84f, lift);
            Vector3 arc = player.right * sign * ((half.x + .035f) * Mathf.Sin(t * Mathf.PI));
            return new Pose(Vector3.Lerp(start, end, t) + arc, Quaternion.Slerp(hand.rotation, endRotation, t));
        }

        static Pose CanContact(Transform hand, bool handle, LootItem loot,
            Vector3 position, Quaternion rotation, float phase)
        {
            Vector3 point = handle ? loot.rightPalm : loot.leftPalm;
            Quaternion basis = rotation * Quaternion.Inverse(Quaternion.Euler(loot.carryEuler));
            Vector3 fingers = basis * Vector3.forward;
            Vector3 normal = basis * (handle ? Vector3.up : Vector3.right);
            Vector3 wrist = position + rotation * Vector3.Scale(point, loot.transform.lossyScale)
                + CarryGrip.CanWrist(hand, fingers, normal);
            // Enter the opening from behind, then press up against the bar.
            if (handle)
            {
                wrist -= fingers * (.14f * (1f - Ease(.29f, .42f, phase)));
                wrist -= normal * (.006f * (1f - Ease(.40f, .46f, phase)));
            }
            else
                wrist -= normal * (.055f * (1f - Ease(.31f, .45f, phase)));
            WeaponGrip.PoseHand(hand, fingers, normal);
            return new Pose(wrist, hand.rotation);
        }

        static Pose Contact(Transform hand, int sign, LootItem loot, Transform player,
            Quaternion startRotation, Vector3 position, Quaternion rotation,
            Vector3 carryPosition, Quaternion delta, float lift)
        {
            Pose carry = new Pose(position + delta * (hand.position - carryPosition), delta * hand.rotation);
            if (!loot.IsShovel && loot.leftPalm != loot.rightPalm) return carry;

            Vector3 touch, fingers, normal;
            if (loot.IsShovel)
            {
                // Start with an overhand grip on the shaft, then slide to the carry grips.
                Vector3 axis = rotation * Vector3.forward;
                Vector3 startAxis = startRotation * Vector3.forward;
                float across = Vector3.Dot(startAxis, player.right);
                float order = Mathf.Abs(across) > .12f ? Mathf.Sign(across) :
                    Mathf.Sign(Vector3.Dot(startAxis, player.forward));
                touch = position + axis * (-.13f + sign * order * .14f);
                normal = ShovelPalmNormal(axis, rotation * Vector3.down);
                fingers = Vector3.Cross(axis, normal).normalized;
                if (Vector3.Dot(fingers, player.forward + player.right * (.35f * sign)) < 0f)
                    fingers = -fingers;
                touch -= normal * .028f;

                WeaponGrip.PoseHand(hand, fingers, normal);
                float blend = Ease(.18f, .90f, lift);
                Vector3 overhand = touch + WeaponGrip.WristOffset(hand, fingers, normal);
                Vector3 wrist = BlendShovelWrist(position, axis, overhand, carry.position, -normal, blend);
                return new Pose(wrist, Quaternion.Slerp(hand.rotation, carry.rotation, blend));
            }
            else
            {
                // Pick the accessible edge on the two side faces of an upright box.
                Vector3 half = Vector3.Scale(loot.CarryBox.size, loot.transform.lossyScale) * .5f;
                Vector3 local = Quaternion.Inverse(startRotation) * player.right;
                Vector3 side = Mathf.Abs(local.x) > Mathf.Abs(local.z)
                    ? Vector3.right * Mathf.Sign(local.x) : Vector3.forward * Mathf.Sign(local.z);
                Vector3 front = Vector3.Cross(side, Vector3.up);
                Vector3 point = Vector3.Scale(loot.CarryBox.center, loot.transform.lossyScale)
                    + Vector3.Scale(half, side * sign - front) + front * .08f
                    + Vector3.up * Mathf.Min(.10f, half.y * .5f);
                touch = position + rotation * point;
                normal = rotation * (-side * sign);
                fingers = rotation * (front + Vector3.down * .6f).normalized;
            }
            Transform end = hand.Find(hand.name + "_end");
            float palm = end ? Vector3.Distance(hand.position, end.position) * .5f : .08f;
            WeaponGrip.PoseHand(hand, fingers, normal);
            float transition = Ease(.08f, .88f, lift);
            return new Pose(Vector3.Lerp(touch - fingers * palm - normal * .03f, carry.position, transition),
                Quaternion.Slerp(hand.rotation, carry.rotation, transition));
        }

        static Vector3 ShovelPalmNormal(Vector3 axis, Vector3 fallback)
        {
            Vector3 down = Vector3.ProjectOnPlane(Vector3.down, axis);
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.02f, .30f, down.magnitude));
            if (Vector3.Dot(fallback, down) < 0f) fallback = -fallback;
            return Vector3.Lerp(fallback, down.normalized, weight).normalized;
        }

        static Vector3 BlendShovelWrist(Vector3 origin, Vector3 axis, Vector3 start, Vector3 end,
            Vector3 outward, float blend)
        {
            const float clearance = .041f;
            Vector3 from = start - origin, to = end - origin;
            Vector3 a = Vector3.ProjectOnPlane(from, axis), b = Vector3.ProjectOnPlane(to, axis);
            Vector3 direction = a.sqrMagnitude > .000001f ? a.normalized : outward;
            float angle = b.sqrMagnitude > .000001f ? Vector3.SignedAngle(direction, b, axis) : 0f;
            if (angle < -160f) angle += 360f;
            float distance = Mathf.Lerp(Mathf.Max(a.magnitude, clearance), Mathf.Max(b.magnitude, clearance), blend);
            float along = Mathf.Lerp(Vector3.Dot(from, axis), Vector3.Dot(to, axis), blend);
            return origin + along * axis + Quaternion.AngleAxis(angle * blend, axis) * direction * distance;
        }

        static Vector3 MissingReach(Transform hand, Vector3 target, Vector3 shift)
        {
            Transform elbow = hand.parent, shoulder = elbow.parent;
            float reach = Vector3.Distance(shoulder.position, elbow.position)
                + Vector3.Distance(elbow.position, hand.position) - .01f;
            Vector3 delta = target - shoulder.position - shift;
            return delta - Vector3.ClampMagnitude(delta, reach);
        }

        static void LowerBody(Animator animator, Vector3 shift)
        {
            Transform l = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform r = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Pose left = new Pose(l.position, l.rotation), right = new Pose(r.position, r.rotation);
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            shift.y = Mathf.Max(shift.y, Mathf.Min(left.position.y, right.position.y) + .34f - hips.position.y);
            hips.position += shift;
            Solve(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftFoot, left.position, animator.transform.forward - animator.transform.right * .3f);
            Solve(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
                HumanBodyBones.RightFoot, right.position, animator.transform.forward + animator.transform.right * .3f);
            l.rotation = left.rotation;
            r.rotation = right.rotation;
        }

        static void MoveHand(Animator animator, HumanBodyBones upper, HumanBodyBones lower,
            HumanBodyBones end, ArmFrame frame, Pose contact, float weight, Vector3 pole, float settle, CargoReach cargo)
        {
            Transform hand = animator.GetBoneTransform(end);
            Transform shoulder = animator.GetBoneTransform(upper);
            Transform elbow = animator.GetBoneTransform(lower);
            // CarryGrip already solved the final elbow and arm roll. Preserve that reference
            // before restoring the animated pose to calculate the reach.
            Quaternion upperCarry = shoulder.rotation, lowerCarry = elbow.rotation;
            Vector3 arm = elbow.position - shoulder.position;
            Vector3 forearm = hand.position - elbow.position;
            if (settle > 0f)
            {
                Vector3 bend = Vector3.ProjectOnPlane(arm, arm + forearm);
                if (bend.sqrMagnitude > .000001f)
                    pole = Vector3.Slerp(pole.normalized, bend.normalized, settle);
            }
            shoulder.localRotation = frame.Upper;
            elbow.localRotation = frame.Lower;
            hand.localRotation = frame.Hand;
            Vector3 target = Vector3.Lerp(hand.position, contact.position, weight);
            if (cargo.Reachable)
            {
                // Raise the wrist before extending beyond the side of the truck.
                float arc = Ease(0f, .47f, weight) * (1f - Ease(.65f, 1f, weight));
                target.y = Mathf.Lerp(target.y, Mathf.Max(target.y, cargo.RailHeight + .12f), arc);
            }
            Quaternion handRot = Quaternion.Slerp(hand.rotation, contact.rotation, weight);
            Solve(animator, upper, lower, end, target, pole);
            if (settle > 0f)
            {
                // Match only the twist around each solved bone so the palm stays on the gun.
                Quaternion upperTarget = Quaternion.FromToRotation(arm, elbow.position - shoulder.position) * upperCarry;
                Quaternion lowerTarget = Quaternion.FromToRotation(forearm, hand.position - elbow.position) * lowerCarry;
                Quaternion lowerRotation = Quaternion.Slerp(elbow.rotation, lowerTarget, settle);
                shoulder.rotation = Quaternion.Slerp(shoulder.rotation, upperTarget, settle);
                elbow.rotation = lowerRotation;
            }
            hand.rotation = handRot;
        }
        internal static void DigCrouch(Transform character, Vector3 forward, float weight)
        {
            var animator = character ? character.GetComponentInChildren<Animator>() : null;
            if (!animator || !animator.isHuman || weight <= 0f) return;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (!hips || !left || !right) return;
            Pose a = new(left.position, left.rotation), b = new(right.position, right.rotation);
            float crouch = character.parent.TryGetComponent<GraveRobbers.Player.PlayerController>(out var mover)
                ? mover.CrouchAmount : 0f;
            hips.position += (Vector3.down * .25f * (1f - crouch) + forward * .045f) * weight;
            Solve(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftFoot, a.position, forward);
            Solve(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
                HumanBodyBones.RightFoot, b.position, forward);
            left.rotation = a.rotation;
            right.rotation = b.rotation;
        }

        static void Solve(Animator animator, HumanBodyBones upperBone, HumanBodyBones lowerBone,
            HumanBodyBones endBone, Vector3 target, Vector3 pole)
        {
            Transform upper = animator.GetBoneTransform(upperBone);
            Transform lower = animator.GetBoneTransform(lowerBone);
            Transform end = animator.GetBoneTransform(endBone);
            if (upper == null || lower == null || end == null) return;
            Vector3 direction = target - upper.position;
            float distance = direction.magnitude;
            float a = Vector3.Distance(upper.position, lower.position);
            float b = Vector3.Distance(lower.position, end.position);
            if (distance < .001f || a < .001f || b < .001f) return;
            direction /= distance;
            distance = Mathf.Clamp(distance, Mathf.Abs(a - b) + .001f, a + b - .001f);
            Vector3 bend = Vector3.ProjectOnPlane(pole, direction).normalized;
            if (bend.sqrMagnitude < .001f) return;
            float along = (a * a + distance * distance - b * b) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 joint = upper.position + direction * along + bend * height;
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, joint - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position,
                upper.position + direction * distance - lower.position) * lower.rotation;
        }
    }
}

