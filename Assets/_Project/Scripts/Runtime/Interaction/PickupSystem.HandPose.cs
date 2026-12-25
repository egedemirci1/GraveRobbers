using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        SkinnedMeshRenderer _hands;
        int _curlL, _curlR, _triggerIndex, _shovelGrip;
        int _hiltGrip = -1;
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
            bool armed = (right && (right.IsWeapon || right.IsMeleeTool)) ||
                (left && (left.IsWeapon || left.IsMeleeTool));
            if ((pair || armed) && (!_leftFoot || !_rightFoot))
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
            float step = (pair || armed) && _leftFoot && _rightFoot
                ? Mathf.Clamp(Vector3.Dot(_leftFoot.position - _rightFoot.position, transform.forward) / .65f, -1f, 1f)
                : 0f;
            float damping = 1f - Mathf.Exp(-15f * Time.deltaTime);
            // Keep hand velocity continuous through heel strikes and changes of direction.
            _stride = Mathf.SmoothDamp(_stride, pair ? step : 0, ref _stepVelocity, .085f);
            UpdateWeaponMotion(armed,step);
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
                    _hiltGrip = mesh.GetBlendShapeIndex("HiltGripR");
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
            LootItem fingerRight = right;
            if (left && left == right && (left.IsWeapon || left.IsShovel))
                l *= 100f / 90f;
            if (!left && right && right.CanFireOneHanded && !IsPlacing) l = r;
            if (IsReloading) l *= 1f - .72f * ReloadWeight;
            if (pass >= 0f)
            {
                r = l * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .68f, pass)));
                l *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.32f, .5f, pass));
            }
            double now = NetworkManager && NetworkManager.IsListening ? NetworkManager.ServerTime.Time : 0;
            if (_transfer.Active(now))
            {
                float transition = _transfer.Progress(now);
                _transfer.FingerItems(0,out var oldRight,out var newRight,out float rightBlend,transition);
                _transfer.FingerItems(1,out var oldLeft,out var newLeft,out float leftBlend,transition);
                if (oldRight != newRight && ((oldRight && oldRight.IsMeleeTool) || (newRight && newRight.IsMeleeTool)))
                {
                    r = Mathf.Max(oldRight ? Curl(oldRight,1f,-1f)*(1f-rightBlend) : 0f,
                        newRight ? Curl(newRight,1f,-1f)*rightBlend : 0f);
                    fingerRight = rightBlend < .5f ? oldRight : newRight;
                }
                if (oldLeft != newLeft && ((oldLeft && oldLeft.IsMeleeTool) || (newLeft && newLeft.IsMeleeTool)))
                    l = Mathf.Max(oldLeft ? Curl(oldLeft,1f,-1f)*(1f-leftBlend) : 0f,
                        newLeft ? Curl(newLeft,1f,-1f)*leftBlend : 0f);
            }
            bool onShaft = !driving && left && left.IsShovel && _shovelGrip >= 0;
            float tight = onShaft ? 1f : 0f;
            if (!driving && left && left == right && left.IsWeapon && _shovelGrip >= 0)
                tight = CarryGrip.GripTightness(left) * (1f - ReloadWeight);
            if (_shovelGrip >= 0)
                _hands.SetBlendShapeWeight(_shovelGrip, l * tight);
            _hands.SetBlendShapeWeight(_curlL, driving ? 100f : l * (1f - tight));
            if (_hiltGrip>=0)
            {
                bool hilt = !driving && fingerRight && fingerRight.HasHilt;
                _hands.SetBlendShapeWeight(_hiltGrip,hilt ? r : 0);
                if (hilt) r = 0;
            }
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
            if (item.TryGetComponent<BandageRoll>(out _) || item.TryGetComponent<AntisepticBottle>(out _) || item.TryGetComponent<SutureKit>(out _) || item.TryGetComponent<Injector>(out _) || item.TryGetComponent<Painkiller>(out _))
            {
                float grip = drop >= 0 ? Mathf.InverseLerp(ReleasePhase,.52f,drop) : Mathf.InverseLerp(.3f,.48f,phase);
                return Mathf.SmoothStep(0,58,grip);
            }
            if (item.IsMeleeTool)
                return 100f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.44f,phase));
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
        bool _supported;
        float _supportTime;
        readonly HandTransfer _transfer = new();
        readonly SwordSheath _sheath = new();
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
            if (back && back.IsHeld.Value && back.HeldByClientId.Value == OwnerClientId)
                CarryGrip.ApplyHolstered(transform, back);
            else back = null;
            _sheath.Update(transform, back, right, left);
            FinishSupport(right, left);
            _transfer.Apply(transform, right, left, back, NetworkManager.ServerTime.Time);
        }

        void FinishSupport(LootItem right, LootItem left)
        {
            var gun = right && right.IsWeapon ? right : null;
            if (!gun || !gun.IsHeld.Value || gun.HeldByClientId.Value != OwnerClientId)
            {
                _lastGun = null;
                return;
            }
            if (IsGroundPickingUp && (CarryGrip.IsM107(gun) || gun.IsLauncher))
                SettleTriggerArm();
            bool support = !IsPlacing && (!left || left == gun);
            bool same = gun == _lastGun;
            if (!same)
            {
                _supportTime = float.NegativeInfinity;
                _supportHand = CarryGrip.Find(transform.Find("Character"), "hand.L");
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
            _lastGun = gun;
            _supported = support;
        }
    }
}
