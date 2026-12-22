using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        SkinnedMeshRenderer _hands;
        int _curlL, _curlR, _triggerIndex, _shovelGrip;
#if UNITY_EDITOR
        int _hiltGrip = -1;
#endif
        Transform _leftFoot, _rightFoot;
        float _stride, _gait, _lowered, _stepVelocity;

        public bool HasSharedLoad => RightHeldItem && RightHeldItem == LeftHeldItem && !RightHeldItem.IsWeapon;

        void UpdateCarryMotion(LootItem right, LootItem left)
        {
            bool rifle = right && right.IsWeapon && !right.CanFireOneHanded;
            bool occupied = left && left != right || (IsPlacing && _placing != right);
            _lowered = rifle ? Mathf.MoveTowards(_lowered, occupied ? 1f : 0f, Time.deltaTime * 5f) : 0f;

            bool pair = right && left && right != left && right.OneHanded && left.OneHanded &&
                !right.IsWeapon && !left.IsWeapon && !IsGroundPickingUp && !IsPlacing && SeatedIndex < 0;
            if (pair && (!_leftFoot || !_rightFoot))
            {
                var character = transform.Find("Character");
                var animator = character ? character.GetComponentInChildren<Animator>(true) : null;
                if (animator && animator.isHuman)
                {
                    _leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                    _rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                }
            }
            // Opposite arm follows the leading foot, including changes in playback speed.
            float step = pair && _leftFoot && _rightFoot
                ? Mathf.Clamp(Vector3.Dot(_leftFoot.position - _rightFoot.position, transform.forward) / .65f, -1f, 1f)
                : 0f;
            float damping = 1f - Mathf.Exp(-15f * Time.deltaTime);
            // Keep hand velocity continuous through heel strikes and changes of direction.
            _stride = Mathf.SmoothDamp(_stride, step, ref _stepVelocity, .085f);
            _gait = Mathf.Lerp(_gait, pair ? 1f : 0f, damping);
        }

        void PoseFingers(LootItem right, LootItem left, LootItem moving, float phase, float drop, float pass = -1f)
        {
            if (!_hands)
            {
                var character = transform.Find("Character");
                if (!character) return;
                foreach (var skin in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh = skin.sharedMesh;
                    if (!mesh) continue;
                    _curlL = mesh.GetBlendShapeIndex("CarryCurlL");
                    _curlR = mesh.GetBlendShapeIndex("CarryCurlR");
                    if (_curlL < 0 || _curlR < 0) continue;
                    _triggerIndex = mesh.GetBlendShapeIndex("TriggerIndexR");
                    _shovelGrip = mesh.GetBlendShapeIndex("ShovelGripL");
#if UNITY_EDITOR
                    _hiltGrip = mesh.GetBlendShapeIndex("HiltGripR");
#endif
                    _hands = skin;
                    break;
                }
                if (!_hands) return;
            }
            var seats = VehicleSeatRig.Seats;
            int index = SeatedIndex;
            bool driving = index >= 0 && seats != null && index < seats.Length &&
                seats[index] && seats[index].IsDriverSeat;
            float r = Curl(right, right == moving ? phase : 1f, right == moving ? drop : -1f);
            float l = Curl(left, left == moving ? phase : 1f, left == moving ? drop : -1f);
            if (left && left == right && (left.IsWeapon || left.IsShovel))
                l *= 100f / 90f;
            if (!left && right && right.CanFireOneHanded && !IsPlacing) l = r;
            if (IsReloading) l *= 1f - .72f * ReloadWeight;
            if (pass >= 0f)
            {
                r = l * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .68f, pass)));
                l *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.32f, .5f, pass));
            }
            bool onShaft = !driving && left && left.IsShovel && _shovelGrip >= 0;
            float tight = onShaft ? 1f : 0f;
            if (!driving && left && left == right && left.IsWeapon && _shovelGrip >= 0)
                tight = CarryGrip.GripTightness(left) * (1f - ReloadWeight);
            if (_shovelGrip >= 0)
                _hands.SetBlendShapeWeight(_shovelGrip, l * tight);
            _hands.SetBlendShapeWeight(_curlL, driving ? 100f : l * (1f - tight));
#if UNITY_EDITOR
            if (_hiltGrip>=0)
            {
                bool hilt = !driving && right && right.HasHilt;
                _hands.SetBlendShapeWeight(_hiltGrip,hilt ? r : 0);
                if (hilt) r = 0;
            }
#endif
            _hands.SetBlendShapeWeight(_curlR, driving ? 100f : r);
            if (_triggerIndex >= 0)
            {
                float triggerWeight = pass < 0f && !driving && right && right.IsWeapon
                    ? r * (1f - ReloadWeight) * (1f - .28f * right.Kick) : 0f;
                _hands.SetBlendShapeWeight(_triggerIndex, triggerWeight);
            }
        }

        static float Curl(LootItem item, float phase, float drop)
        {
            if (!item) return 0;
#if UNITY_EDITOR
            if (item.IsMeleeTool)
                return 100f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.44f,phase));
#endif
            float curl = item.leftPalm != item.rightPalm ? 90f : 0f;
            if (item.TryGetComponent<Heirloom>(out _)) curl = HeirloomGrip.Curl(item, phase);
            if (drop >= 0)
                curl *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ReleasePhase, .52f, drop));
            else if (item.fuelCan || item.IsWeapon || item.IsGrenade)
                curl *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, .48f, phase));
            return curl;
        }

        float ReloadPhase => IsReloading ?
            Mathf.Clamp01((float)((NetworkManager.ServerTime.Time - _reloadStart.Value) / ReloadDuration)) : 0f;

        float ReloadWeight => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0f, .22f, ReloadPhase)) *
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1f, .74f, ReloadPhase));

        LootItem _lastGun;
        bool _onBack, _supported;
        Pose _previousGun, _fromGun;
        float _gunTime, _supportTime;
        Transform _supportHand;
        Quaternion _lastUpper, _lastLower, _lastPalm;
        Quaternion _fromUpper, _fromLower, _fromPalm;
        double _rollPickup = -1;
        float _rollPhase;
        Quaternion _forearmRoll;

        void SettleTriggerArm()
        {
            var hand = CarryGrip.Find(transform.Find("Character"), "hand.R");
            if (!hand || !hand.parent) return;
            var forearm = hand.parent;
            float phase = (float)(NetworkManager.ServerTime.Time - _pickupStart) / GroundPickupTime;
            if (_rollPickup == _pickupStart && phase >= _rollPhase)
            {
                // Transport the preceding pose onto the new elbow-wrist axis. Only limit
                // axial spin, preserving the solved elbow, wrist and trigger contact.
                Vector3 axis = hand.position - forearm.position;
                Quaternion previous = transform.rotation * _forearmRoll;
                Vector3 previousAxis = previous * (Quaternion.Inverse(forearm.rotation) * axis);
                Quaternion aligned = Quaternion.FromToRotation(previousAxis, axis) * previous;
                Quaternion palm = hand.rotation;
                float limit = 800f * (phase - _rollPhase);
                Quaternion limited = Quaternion.RotateTowards(aligned, forearm.rotation, limit);
                // Ease out the limit before the carry solver takes over.
                float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.85f, .99f, phase));
                forearm.rotation = Quaternion.Slerp(limited, forearm.rotation, settle);
                hand.rotation = palm;
            }
            _rollPickup = _pickupStart;
            _rollPhase = phase;
            _forearmRoll = Quaternion.Inverse(transform.rotation) * forearm.rotation;
        }

        // Sample the solved pose in player space so the transition follows a moving player.
        void FinishWeaponPose(LootItem right, LootItem left, LootItem back)
        {
            var gun = back ? back : right && right.IsWeapon ? right : null;
            if (!gun || !gun.IsHeld.Value || gun.HeldByClientId.Value != OwnerClientId)
            {
                _lastGun = null;
                return;
            }
            bool stowed = back != null;
            if (!stowed && IsGroundPickingUp && (CarryGrip.IsM107(gun) || gun.IsLauncher))
                SettleTriggerArm();
            bool support = !stowed && !IsPlacing && (!left || left == gun);
            if (stowed) CarryGrip.ApplyHolstered(transform, gun);
            bool same = gun == _lastGun;
            if (!same)
            {
                _gunTime = _supportTime = float.NegativeInfinity;
                _supportHand = CarryGrip.Find(transform.Find("Character"), "hand.L");
            }
            else if (stowed != _onBack)
            {
                _fromGun = _previousGun;
                _gunTime = Time.time;
            }

            float t = Mathf.SmoothStep(0, 1, (Time.time - _gunTime) / .36f);
            if (t < 1f)
            {
                var start = transform.TransformPoint(_fromGun.position);
                var rotation = Quaternion.Slerp(transform.rotation * _fromGun.rotation, gun.transform.rotation, t);
                var arc = (transform.right * .38f + transform.up * .24f) * Mathf.Sin(t * Mathf.PI);
                gun.PlaceAt(Vector3.Lerp(start, gun.transform.position, t) + arc, rotation);
                var hand = CarryGrip.Find(transform.Find("Character"), "hand.R");
                if (hand && (!right || right == gun))
                {
                    float follow = stowed ? 1f - t : t;
                    var contact = gun.transform.TransformPoint(gun.rightPalm);
                    var wrist = contact + WeaponGrip.WristOffset(hand, -gun.transform.forward, -transform.right);
                    WeaponGrip.FixedWrist(hand, Vector3.Lerp(hand.position, wrist, follow),
                        Vector3.Slerp(hand.up, -gun.transform.forward, follow), -transform.right, transform.right);
                }
            }
            if (_supportHand && !_supportHand.IsChildOf(transform)) _supportHand = null;
            if (_supportHand && same && support != _supported)
            {
                _fromUpper = _lastUpper;
                _fromLower = _lastLower;
                _fromPalm = _lastPalm;
                _supportTime = Time.time;
            }
            if (_supportHand)
            {
                var lower = _supportHand.parent;
                var upper = lower.parent;
                float blend = Mathf.SmoothStep(0, 1, (Time.time - _supportTime) / .16f);
                if (support && t < 1f) blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1f, t));
                if (blend < 1f && (!left || left == gun || IsGroundPickingUp))
                {
                    upper.localRotation = Quaternion.Slerp(_fromUpper, upper.localRotation, blend);
                    lower.localRotation = Quaternion.Slerp(_fromLower, lower.localRotation, blend);
                    _supportHand.localRotation = Quaternion.Slerp(_fromPalm, _supportHand.localRotation, blend);
                }
                _lastUpper = upper.localRotation;
                _lastLower = lower.localRotation;
                _lastPalm = _supportHand.localRotation;
            }
            _previousGun = new Pose(transform.InverseTransformPoint(gun.transform.position),
                Quaternion.Inverse(transform.rotation) * gun.transform.rotation);
            _lastGun = gun;
            _onBack = stowed;
            _supported = support;
        }
    }
}
