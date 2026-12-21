using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Applies a seat pose after locomotion animation on every client.
    [DefaultExecutionOrder(1200)]
    public sealed class SeatedPose : MonoBehaviour
    {
        PickupSystem _pickup;
        Animator _animator;
        GraveRobbers.Player.PlayerController _player;
        public const float EnterTime = .8f, ExitTime = .68f;
        internal const float ExitDoorTime = .86f, ExitOverlap = .26f, CloseTime = .88f;
        internal const float EntryDoorTime = .84f, EntryOverlap = .24f, InsideCloseTime = .78f;
        [System.Serializable]
        sealed class Tracks
        {
            public float[] body, duck, turn, inside, outside, stepIn, stepOut, hands;
        }
        static Tracks _tracks;
        VehicleSeat _transition;
        bool _exiting, _openingForExit;
        double _start;
        Vector3 _outside;
        Quaternion _facing;
        VehicleDoor _door;
        bool _inside, _left;
        bool ClosingOutside => _transition && _exiting && _door && !_inside && !_door.IsOpen && _door.Moving;

        public void ReachForDoor(VehicleDoor door, bool inside)
        {
            _door = door;
            _inside = inside;
            _left = ClosingOutside ? !door.Left :
                inside ? door.Left : Vector3.Dot(door.Contact(false) - transform.position, transform.right) < 0;
        }

        public void BeginTransition(VehicleSeat seat, bool exiting, double start, Vector3 outside, Quaternion facing,
            bool openingForExit = false)
        {
            if (_tracks == null)
                _tracks = JsonUtility.FromJson<Tracks>(Resources.Load<TextAsset>("PickupBoarding").text);
            _transition = seat;
            _exiting = exiting;
            _openingForExit = openingForExit;
            _start = start;
            _outside = seat.Truck.InverseTransformPoint(outside);
            _facing = Quaternion.Inverse(seat.Truck.rotation) * facing;
        }

        static float Sample(float[] track, float frame)
        {
            int i = Mathf.FloorToInt(frame);
            return Mathf.Lerp(track[i], track[Mathf.Min(i + 1, track.Length - 1)], frame - i);
        }

        static float Ease(float from, float to, float elapsed) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, elapsed));

        void Awake()
        {
            _pickup = GetComponent<PickupSystem>();
            _player = GetComponent<GraveRobbers.Player.PlayerController>();
        }

        void LateUpdate()
        {
            if (_pickup == null || !_pickup.IsSpawned)
                return;

            ApplySeat();
            if (_pickup.HolsteredWeapon is LootItem back && back.IsHeld.Value &&
                back.HeldByClientId.Value == _pickup.OwnerClientId && (_pickup.SeatedIndex >= 0 || _door))
                CarryGrip.ApplyHolstered(transform, back);
            if (_door == null) return;
            if (!_door.Moving)
            {
                _door = null;
                return;
            }
            if (_animator == null)
            {
                var character = transform.Find("Character");
                if (character != null) _animator = character.GetComponentInChildren<Animator>(true);
            }
            if (_animator == null || !_animator.isHuman || !_animator.isActiveAndEnabled) return;
            if (!_pickup.HasFreeHand) return;
            if (_pickup.IsHolding) _left = _pickup.RightHeldItem != null;
            Transform hand = _animator.GetBoneTransform(_left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            if (hand == null) return;
            Transform elbow = hand.parent;
            Transform shoulder = elbow.parent;
            Quaternion a = shoulder.localRotation, b = elbow.localRotation, c = hand.localRotation;
            Vector3 normal = _inside ? -_door.Normal : _door.Normal;
            Vector3 side = (_inside ? _door.transform.up : transform.up);
            Vector3 fingers = Vector3.Cross(normal, side) * (_left ? -1f : 1f);
            Vector3 guide = (_inside ? _door.transform.root.right : transform.right) * (_left ? -1f : 1f);
            float weight = _door.Reach;
            if (ClosingOutside)
            {
                // Catch the trailing edge, pull it inward and let go before the latch.
                var truck = _transition.Truck;
                float phase = _door.SwingPhase;
                Vector3 outward = truck.right * (_door.Left ? -1f : 1f);
                Quaternion turn = Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(truck.forward, -outward), Ease(.28f, .78f, phase));
                Vector3 curl = turn * truck.forward;
                Vector3 palm = turn * -outward;
                Vector3 wrist = _door.FreeEdge + WeaponGrip.WristOffset(hand, curl, palm);
                WeaponGrip.FixedWrist(hand, wrist, curl, palm, -outward);
                weight = Ease(0f, .23f, phase) * (1f - Ease(.55f, .85f, phase));
            }
            else WeaponGrip.Plant(hand, _door.Contact(_inside), normal, fingers, guide, -side);
            shoulder.localRotation = Quaternion.Slerp(a, shoulder.localRotation, weight);
            elbow.localRotation = Quaternion.Slerp(b, elbow.localRotation, weight);
            hand.localRotation = Quaternion.Slerp(c, hand.localRotation, weight);
        }

        void ApplySeat()
        {
            int index = _pickup.SeatedIndex;
            if (_transition != null && !_exiting) index = _transition.Index;
            if (index < 0)
            {
                _transition = null;
                return;
            }
            VehicleSeatRig.Ensure();
            VehicleSeat[] seats = VehicleSeatRig.Seats;
            if (seats == null || index >= seats.Length || seats[index] == null)
                return;

            VehicleSeat seat = seats[index];
            if (_animator == null || !_animator.isHuman)
            {
                Transform character = transform.Find("Character");
                if (character == null)
                    return;
                _animator = character.GetComponentInChildren<Animator>(true);
            }
            if (_animator == null || !_animator.isHuman || !_animator.isActiveAndEnabled)
                return;

            Quaternion rotation = seat.SitRotation;
            Vector3 up = rotation * Vector3.up;
            Vector3 forward = rotation * Vector3.forward;
            Vector3 right = rotation * Vector3.right;
            Transform hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null)
                return;

            float body = 1, hands = 1, inner = 1, outer = 1, liftIn = 0, liftOut = 0;
            Vector3 outside = seat.SitFeet;
            Quaternion facing = rotation;
            float sign = Mathf.Sign(Vector3.Dot(seat.InteractionPoint - seat.Truck.position, right));
            Quaternion torso = rotation;
            float push = 0f, release = 0f, clearDoor = 0f, tuck = 0f;
            if (_transition == seat)
            {
                float elapsed = (float)(_pickup.NetworkManager.ServerTime.Time - _start);
                float frame = _exiting ? 25 + Mathf.Clamp01(elapsed / ExitTime) * 18 :
                    Mathf.Clamp01(elapsed / EnterTime) * 24;
                body = Sample(_tracks.body, frame);
                hands = Sample(_tracks.hands, frame);
                inner = Sample(_tracks.inside, frame);
                outer = Sample(_tracks.outside, frame);
                liftIn = Sample(_tracks.stepIn, frame);
                liftOut = Sample(_tracks.stepOut, frame);
                outside = seat.Truck.TransformPoint(_outside);
                facing = seat.Truck.rotation * _facing;
                if (_exiting)
                {
                    // Pull knees back into the footwell before the outside foot swings out.
                    float progress = Mathf.Clamp01(elapsed / ExitTime);
                    clearDoor = Ease(0f, .32f, progress) * (1f - Ease(.68f, 1f, progress));
                    tuck = Ease(_openingForExit ? ExitOverlap - ExitDoorTime : 0f,
                        _openingForExit ? -.04f : .055f, elapsed) * (1f - Ease(.08f, .21f, elapsed));
                }
                // Slide through the doorway, duck under the roof and turn towards the opening.
                torso = Quaternion.Slerp(facing, rotation, Mathf.Clamp01(body * 3f)) *
                    Quaternion.Euler(Sample(_tracks.duck, frame), sign * Sample(_tracks.turn, frame), 0);
                if (_exiting && _openingForExit)
                {
                    // Negative time is the reach and push, before the first step.
                    float reach = Ease(ExitOverlap - ExitDoorTime, .02f, elapsed);
                    push = reach * (1f - Ease(.02f, .24f, elapsed));
                    torso *= Quaternion.Euler(5f * push, 16f * sign * push, -7f * sign * push);
                    // Release the wheel while the door hand is still on the handle.
                    hands *= 1f - Ease(-.12f, .23f, elapsed);
                    release = reach * (1f - Ease(ExitOverlap, .49f, elapsed));
                }
                if (!_exiting && elapsed >= EnterTime) _transition = null;
            }
            float close = 0, pull = 0;
            if (ClosingOutside)
            {
                float phase = _door.SwingPhase;
                // Lean in only while the panel is still open. Shift weight back
                // ahead of the trailing edge, keeping the head outside its arc.
                close = Ease(0, .23f, phase) * (1 - Ease(.29f, .61f, phase));
                pull = Ease(.29f, .58f, phase) * (1 - Ease(.74f, .99f, phase));
                torso *= Quaternion.Euler(16f * close - 8f * pull,
                    -sign * (12f * close + 24f * pull), 0);
            }
            hips.rotation = torso * Quaternion.Inverse(transform.rotation) * hips.rotation;
            // Front cushion ends 0.62 m ahead of the seat origin. Keep the
            // ankles in the footwell independently of the pelvic offset.
            bool front = seat.IsFrontSeat;
            Vector3 hip = seat.SitFeet + (front ? up * .69f + forward * .163f : up * .72f);
            Vector3 standing = outside + up * .99f;
            Vector3 doorway = seat.SitFeet + right * (sign * .59f) + up * .72f
                + forward * (front ? -.12f : -.22f);
            hip = Vector3.Lerp(Vector3.Lerp(standing, doorway, body), Vector3.Lerp(doorway, hip, body), body);
            hip += right * (sign * (front ? .05f : .025f) * push);
            hip -= forward * ((front ? .05f : .14f) * tuck);
            hip -= forward * (clearDoor * (front ? .16f : .22f));
            hip += (forward * .075f - up * .035f) * close;
            hip += (right * (sign * .075f) - forward * .075f) * pull;
            hips.position = hip;

            Vector3 ankles = seat.SitFeet + (front ? forward * .696f + up * .262f : forward * .48f + up * .40f);
            Vector3 stance = right * (front ? .155f : .13f);
            Vector3 kneeOut = right * (front ? .34f : 0f);
            Vector3 footBase = outside + up * .10f;
            Vector3 spread = facing * Vector3.right * .13f;
            float left = sign < 0 ? outer : inner;
            float rightStep = sign < 0 ? inner : outer;
            Vector3 leftTarget = Vector3.Lerp(footBase - spread, ankles - stance, left) + up * (sign < 0 ? liftOut : liftIn);
            Vector3 rightTarget = Vector3.Lerp(footBase + spread, ankles + stance, rightStep) + up * (sign < 0 ? liftIn : liftOut);
            // Route both feet behind the hinge throughout the doorway crossing.
            leftTarget -= forward * (.34f * Mathf.Sin(Mathf.PI * left));
            rightTarget -= forward * (.34f * Mathf.Sin(Mathf.PI * rightStep));
            // Keep the outside knee inboard until the ankle has passed behind the hinge.
            Vector3 retract = (forward * (front ? .16f : .23f) + right * (sign * .09f)) * tuck;
            if (sign < 0) leftTarget -= retract;
            else rightTarget -= retract;
            Vector3 kneeGuide = Vector3.Lerp(torso * Vector3.forward, forward, tuck);
            kneeOut = Vector3.Lerp(kneeOut, -.25f * right, tuck);
            Bend(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
                leftTarget, kneeGuide - kneeOut);
            Bend(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot,
                rightTarget, kneeGuide + kneeOut);
            Vector3 toeDirection = front ? Quaternion.AngleAxis(-56f, right) * forward : forward;
            PointFoot(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, Vector3.Slerp(facing * Vector3.forward, toeDirection, left));
            PointFoot(HumanBodyBones.RightFoot, HumanBodyBones.RightToes, Vector3.Slerp(facing * Vector3.forward, toeDirection, rightStep));

            Vector3 leftHand = hip - right * 0.15f + forward * 0.31f + up * 0.08f;
            Vector3 rightHand = hip + right * 0.15f + forward * 0.31f + up * 0.08f;
            var vehicle = PickupVehicle.Current;
            Transform l = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform r = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            Vector3 startL = l.position, startR = r.position;
            Quaternion rotL = l.rotation, rotR = r.rotation;
            if (seat.IsDriverSeat && vehicle != null && vehicle.SteeringWheel != null)
            {
                Transform wheel = vehicle.SteeringWheel;
                GripWheel(wheel, HumanBodyBones.LeftHand, -right, -1f);
                GripWheel(wheel, HumanBodyBones.RightHand, right, 1f);
            }
            else
            {
                Bend(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                    leftHand, -right - up);
                Bend(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                    rightHand, right - up);
            }
            if (hands < 1)
            {
                Vector3 reach = up * (.18f * Mathf.Sin(hands * Mathf.PI));
                Bend(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                    Vector3.Lerp(startL, l.position, hands) + reach, -right - up);
                Bend(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                    Vector3.Lerp(startR, r.position, hands) + reach, right - up);
                l.rotation = Quaternion.Slerp(rotL, l.rotation, hands);
                r.rotation = Quaternion.Slerp(rotR, r.rotation, hands);
            }
            var item = _pickup.HeldItem;
            if (item && item.IsHeld.Value && item.HeldByClientId.Value == _pickup.OwnerClientId)
            {
                bool useLeft = !_pickup.RightHeldItem;
                if (item.OneHanded)
                    HeirloomGrip.CarryRight(item, useLeft ? l : r, hip, torso, body, useLeft);
                else if (item.CanFireOneHanded)
                {
                    var grip = hip + torso * new Vector3(.21f, .16f, .31f);
                    var lowered = torso * Quaternion.Euler(36f, 0, 0);
                    var gun = lowered * Quaternion.Euler(item.carryEuler);
                    item.PlaceAt(grip - gun * Vector3.Scale(item.rightPalm, item.transform.lossyScale), gun);
                    WeaponGrip.Plant(r, grip, right, lowered * Vector3.forward, right, -up);
                }
            }
            if (release > 0 && !_pickup.IsHolding)
            {
                // The door IK fades onto this bent arm instead of snapping back to the wheel.
                bool nearLeft = sign < 0;
                Transform hand = nearLeft ? l : r;
                Vector3 follow = hip + right * (sign * .36f) + forward * .33f + up * .21f;
                Quaternion rest = hand.rotation;
                Bend(nearLeft ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm,
                    nearLeft ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm,
                    nearLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand,
                    Vector3.Lerp(hand.position, follow, release), right * sign - up);
                WeaponGrip.PoseHand(hand, forward, right * sign);
                hand.rotation = Quaternion.Slerp(rest, hand.rotation, release);
            }
            if (_player != null && _player.IsOwner)
                _player.FollowSeatedEyes(outside,
                    _exiting ? seat.ExitRotation : facing, body, _exiting);
        }

        void GripWheel(Transform wheel, HumanBodyBones bone, Vector3 side, float sign)
        {
            // Pickup FBX rim centreline, metres from the hub in its rotating frame.
            Vector3 radial = wheel.rotation * new Vector3(sign * .966f, .259f, 0f);
            Vector3 contact = wheel.position - wheel.forward * .068f + radial * .158f;
            WeaponGrip.Plant(_animator.GetBoneTransform(bone), contact, radial,
                wheel.forward, side, -wheel.up * .25f - transform.up * .75f);
        }

        void PointFoot(HumanBodyBones footBone, HumanBodyBones toeBone, Vector3 forward)
        {
            Transform foot = _animator.GetBoneTransform(footBone);
            Transform toes = _animator.GetBoneTransform(toeBone);
            if (foot == null || toes == null)
                return;

            Vector3 toeDirection = toes.position - foot.position;
            if (toeDirection.sqrMagnitude > 0.0001f)
                foot.rotation = Quaternion.FromToRotation(toeDirection, forward) * foot.rotation;
        }

        void Bend(HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones endBone,
            Vector3 target, Vector3 pole)
        {
            Transform upper = _animator.GetBoneTransform(upperBone);
            Transform lower = _animator.GetBoneTransform(lowerBone);
            Transform end = _animator.GetBoneTransform(endBone);
            if (upper == null || lower == null || end == null)
                return;
            Vector3 direction = target - upper.position;
            float distance = direction.magnitude;
            float a = Vector3.Distance(upper.position, lower.position);
            float b = Vector3.Distance(lower.position, end.position);
            if (distance < 0.001f || a < 0.001f || b < 0.001f)
                return;
            direction /= distance;
            distance = Mathf.Clamp(distance, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
            Vector3 bend = Vector3.ProjectOnPlane(pole, direction).normalized;
            if (bend.sqrMagnitude < 0.001f)
                return;
            float along = (a * a + distance * distance - b * b) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 joint = upper.position + direction * along + bend * height;
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, joint - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position,
                upper.position + direction * distance - lower.position) * lower.rotation;
        }
    }
}
