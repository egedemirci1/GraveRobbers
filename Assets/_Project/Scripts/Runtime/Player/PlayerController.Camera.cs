using GraveRobbers.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        const float FreeLookDown = 80f;
        const float ArmedLookDown = 70f;

        // Blend the limit and the eye offset together, even with a stationary mouse.
        float DownLimit => IsSeated ? seatLookDown :
            Mathf.Min(maxPitch, Mathf.Lerp(FreeLookDown, ArmedLookDown, _weaponView));

        void UpdateWeaponView()
        {
            float target = _pickup && _pickup.IsHoldingWeapon ? 1f : 0f;
            // A slow pickup frame must not consume the entire view transition.
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            _weaponBlend = Mathf.MoveTowards(_weaponBlend, target, dt / .22f);
            _weaponView = Mathf.SmoothStep(0f, 1f, _weaponBlend);
        }

        Vector3 _entryEye;
        Quaternion _entryHeading;
        float _entryPitchOffset;
        float _rearViewBlend;

        internal void FollowSeatedEyes(Vector3 outside, Quaternion facing, float seatedWeight, bool exiting,
            float closing, Vector3 approach)
        {
            if (!IsOwner || !_localReady || !IsSeated || !cameraTransform) return;
            FollowEyes();
            BlendSeatCamera(outside, facing, seatedWeight, exiting, closing, approach);
            if (_seatTruck && _seatTruck.TryGetComponent<GraveRobbers.Interaction.PickupEngineAudio>(out var engine))
                cameraTransform.position += _seatTruck.TransformDirection(engine.SeatOffset) * seatedWeight;
            ApplyTruckRearView(exiting);
        }

        void ApplyTruckRearView(bool exiting)
        {
            if (exiting || !_seatTruck)
            {
                _rearViewBlend = 0f;
                return;
            }
            bool requested = _pickup && _pickup.RearViewRequested;
            _rearViewBlend = Mathf.MoveTowards(_rearViewBlend, requested ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            if (_rearViewBlend <= 0f) return;

            // Place the view just above the cab so the rear window and seats cannot obscure the load.
            Vector3 eye = _seatTruck.TransformPoint(new Vector3(-.42f, 2.45f, -.38f));
            Vector3 target = _seatTruck.TransformPoint(new Vector3(0f, 1.05f, -6f));
            Quaternion rear = Quaternion.LookRotation(target - eye, _seatTruck.up);
            float blend = Mathf.SmoothStep(0f, 1f, _rearViewBlend);
            cameraTransform.SetPositionAndRotation(Vector3.Lerp(cameraTransform.position, eye, blend),
                Quaternion.Slerp(cameraTransform.rotation, rear, blend));
        }

        void BlendSeatCamera(Vector3 outside, Quaternion facing, float seatedWeight, bool exiting,
            float closing, Vector3 approach)
        {
            Quaternion yaw = Quaternion.Euler(0f, _seatYaw, 0f);
            Quaternion seat = transform.rotation * Quaternion.Inverse(yaw);
            Quaternion heading = exiting ? facing : _seatTruck ? _seatTruck.rotation * _entryHeading : _entryHeading;
            // Let the gaze lead the torso slightly, with no offset at either endpoint.
            float turn = exiting ? seatedWeight : seatedWeight + .24f * seatedWeight * (1f - seatedWeight);
            float pitch = _pitch + (exiting ? 0f : _entryPitchOffset * (1f - turn));
            Quaternion viewHeading = Quaternion.Slerp(heading, seat, turn) * yaw;
            Quaternion look = viewHeading * Quaternion.Euler(pitch, 0f, 0f);
            Vector3 eye = exiting ? outside + heading * yaw * StandingEyeOffset()
                : _seatTruck ? _seatTruck.TransformPoint(_entryEye) + approach : _entryEye;
            // Keep the walking view stable during the approach, including the
            // interval before the first step when seatedWeight is still zero.
            float follow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, exiting ? .42f : .2f, seatedWeight));
            Vector3 forward = viewHeading * Vector3.forward;
            float entry = exiting ? 0f : 1f - follow;
            if (!exiting && _headBone)
            {
                cameraTransform.position += (forward - FlatForward()) * .16f;
                // BeginSeat has already stood the avatar up, even from crouch.
                // The captured eye may now be inside the animated torso.
                Vector3 up = viewHeading * Vector3.up;
                Vector3 delta = cameraTransform.position - eye;
                eye += forward * Mathf.Max(0f, Vector3.Dot(delta, forward));
                eye += up * Mathf.Max(0f, Vector3.Dot(delta, up) - .035f);
            }
            follow = Mathf.Max(follow, closing);
            cameraTransform.SetPositionAndRotation(Vector3.Lerp(eye, cameraTransform.position, follow), look);
            float clearance = Mathf.Max(entry, closing);
            if (clearance > 0f && _camera && _digNeck)
            {
                // The torso leans past the standing eye while pulling the door shut.
                // Keep the open collar below the bottom of the first-person view.
                Transform view = _camera.transform;
                Vector3 bottom = _camera.ViewportPointToRay(new Vector3(.5f, 0f)).direction;
                Vector3 inward = Vector3.Cross(bottom, view.right).normalized;
                float gain = Vector3.Dot(inward, forward);
                float overlap = Vector3.Dot(inward, _digNeck.position - view.position) + .13f;
                if (gain > .5f && overlap > 0f)
                    cameraTransform.position += forward * Mathf.Min(overlap / gain, clearance * .24f);
            }
        }

        bool _watchingBandage;

        internal void FrameBandageWrap(Vector3 target, float weight)
        {
            if (!IsOwner || !_localReady || IsSeated || !cameraTransform || weight <= 0f) return;

            Vector3 local = transform.InverseTransformDirection(target - cameraTransform.position);
            Vector2 assist = PickupViewAssist(local, _pitch, DownLimit, weight);
            cameraTransform.localRotation = Quaternion.Euler(_pitch + assist.x, assist.y, 0f);
            _watchingBandage = true;
        }

        void FollowEyes()
        {
            if (cameraTransform == null)
                return;

            if (_firstPerson != null)
                _firstPerson.SetLookPitch(_pitch);

            if (IsSeated && _headBone != null)
            {
                Transform crown = FindNamed(_headBone, "spine.006_end");
                Vector3 eyes = crown != null ? Vector3.Lerp(_headBone.position, crown.position, .28f) : _headBone.position;
                cameraTransform.position = eyes + FlatForward() * .16f;
                return;
            }

            cameraTransform.localPosition = StandingEyeOffset();
            float focus = _pickup && _pickup.IsSpawned ? _pickup.BandageFocus : 0;
            if (focus > 0 || _watchingBandage)
            {
                _watchingBandage = focus > 0;
                cameraTransform.localRotation = Quaternion.Euler(Mathf.Lerp(_pitch, 43f, focus), 0, 0);
            }
        }

        Vector3 StandingEyeOffset()
        {
            return StandingEyeOffset(_pitch);
        }

        // The host needs the remote player's aim without camera bob or the local dig offset.
        internal Ray DigSight()
        {
            float pitch = IsOwner ? _pitch : Mathf.Clamp(_lookPitch.Value * .1f, minPitch, maxPitch);
            return new Ray(transform.TransformPoint(StandingEyeOffset(pitch)),
                transform.rotation * Quaternion.Euler(pitch, 0f, 0f) * Vector3.forward);
        }

        Vector3 StandingEyeOffset(float pitch)
        {
            float down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(35f, FreeLookDown, pitch));
            float height = _controller != null ? _controller.height * .93f : 1.67f;
            // Clear the animated collar at the armed pitch limit without following gait sway.
            float armedDown = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(35f, ArmedLookDown, pitch));
            return new Vector3(0f, height, .10f + Mathf.Lerp(.18f * down, .18f * armedDown, _weaponView));
        }

        float _weaponBlend, _weaponView;
        Vector3 _digEyeOffset, _digEyeVelocity;
        Transform _digNeck;
        bool _pickupCameraActive;
        Vector3 _headBeforePickup;
        Transform _pickupChest;
        Vector3 _chestBeforePickup;
        float _pickupSide;

        // FollowEyes establishes the neutral eye position before this late-frame offset.
        internal void ApplyGroundPickupCamera(float phase, Vector3 target, float size, bool dropping = false)
        {
            if (!IsOwner || !_localReady || IsSeated || cameraTransform == null) return;
            bool active = phase >= 0f && phase < 1f;
            if (!active && !_pickupCameraActive) return;
            if (active && !_pickupCameraActive)
            {
                _pickupSide = Mathf.Clamp(transform.InverseTransformPoint(target).x / .35f, -1f, 1f);
                if (Mathf.Abs(_pickupSide) < .15f) _pickupSide = .7f;
            }
            _pickupCameraActive = active;

            float bend = active
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .42f, phase)) *
                  (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, 1f, phase)))
                : 0f;
            float side = _pickupSide;
            float bulk = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, .85f, size));
            // Follow only the displacement added by pickup IK, without locomotion bob.
            Vector3 offset = new Vector3(.035f * side, -.12f, .055f) * bend;
            if (active && !dropping && _headBone && _pickupChest && _pickup &&
                _pickup.TryGetPickupGrip(out Vector3 grip))
            {
                target = grip;
                // Measure only the bend added after locomotion. The chest moves less
                // than the head, so it provides a stable base for the eye trajectory.
                Vector3 chestDelta = _pickupChest.position - _chestBeforePickup;
                Vector3 headDelta = _headBone.position - _headBeforePickup;
                Vector3 travel = transform.InverseTransformDirection(Vector3.Lerp(chestDelta, headDelta, .72f));
                float follow = Mathf.SmoothStep(0f, 1f, Mathf.Min(phase, 1f - phase) / .20f);
                Vector3 chest = transform.InverseTransformPoint(_pickupChest.position);
                Vector3 head = transform.InverseTransformPoint(_pickupHead ? _pickupHead.position : _headBone.position);
                Vector3 eye = transform.InverseTransformPoint(cameraTransform.position);
                Vector3 posed = eye + travel;
                posed.y = Mathf.Max(posed.y, Mathf.Max(chest.y + .22f, head.y + .065f));
                posed.z = Mathf.Max(posed.z, Mathf.Max(chest.z + .24f, head.z + .14f));
                offset = (posed - eye) * follow;
            }
            else if (active && _headBone)
            {
                Vector3 lean = transform.InverseTransformDirection(_headBone.position - _headBeforePickup);
                // Leave room above bulky loot, and keep the neck behind the view.
                float height = Vector3.Dot(_headBone.position - cameraTransform.position, transform.up);
                offset.y = Mathf.Lerp(Mathf.Clamp(height + .08f, -1.1f, 0f), -.20f, bulk) * bend;
                offset.z += Mathf.Clamp(lean.z, 0f, Mathf.Lerp(.54f, .41f, bulk));
                // A lengthwise shovel can pull the shoulders past the normal eye offset.
                // Keep the view in front of the posed head, easing back to free look.
                if (_pickupHead)
                {
                    float clearance = Vector3.Dot(_pickupHead.position - cameraTransform.position,
                        transform.forward) + .12f;
                    float follow = Mathf.SmoothStep(0f, 1f, Mathf.Min(phase, 1f - phase) / .16f);
                    offset.z += Mathf.Max(0f, clearance - offset.z) * follow;
                }
            }
            cameraTransform.position += transform.TransformDirection(offset);

            Vector3 localTarget = transform.InverseTransformDirection(target - cameraTransform.position);
            Vector2 assist = PickupViewAssist(localTarget, _pitch, DownLimit, bend);
            float roll = -2f * side * bend * (1f - _weaponView);
            if (_camera != null && _camera.transform != cameraTransform)
                _camera.transform.rotation = transform.rotation * Quaternion.Euler(_pitch + assist.x, assist.y, roll);
            else
                cameraTransform.localRotation = Quaternion.Euler(_pitch + assist.x, assist.y, roll);
        }

        static Vector2 PickupViewAssist(Vector3 target, float pitch, float downLimit, float weight)
        {
            if (weight <= 0f || target.sqrMagnitude < .0025f) return Vector2.zero;
            float horizontal = Mathf.Sqrt(target.x * target.x + target.z * target.z);
            float desiredPitch = Mathf.Atan2(-target.y, horizontal) * Mathf.Rad2Deg - 5f;
            float desiredYaw = Mathf.Atan2(target.x, Mathf.Max(.12f, target.z)) * Mathf.Rad2Deg;
            float pitchDelta = Mathf.Clamp(Mathf.Min(desiredPitch, downLimit) - pitch, -20f, 30f);
            return new Vector2(pitchDelta, Mathf.Clamp(desiredYaw, -40f, 40f)) * weight;
        }

        // Called after shovel IK every frame, including recovery after the stroke.
        internal void KeepDigViewClear(float phase)
        {
            if (!IsOwner || !_localReady || IsSeated || !_headBone || !cameraTransform)
                return;
            float blend = phase >= 0 && phase < 1
                ? Mathf.SmoothStep(0, 1, Mathf.Min(phase / .31f, (1f - phase) / .16f)) : 0;
            if (blend == 0f && _digEyeOffset.sqrMagnitude < .0000001f) return;
            // The animated head already follows the eased stroke. Easing it a second
            // time leaves the eyes behind the collar on the way down.
            Vector3 target = transform.InverseTransformDirection(_headBone.position - _headBeforePickup);
            target = blend > 0f
                ? new Vector3(0f, Mathf.Clamp(target.y * .58f, -.26f, 0f), Mathf.Max(0f, target.z * .74f))
                : Vector3.zero;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (dt <= 0) return;
            _digEyeOffset = Vector3.SmoothDamp(_digEyeOffset, target, ref _digEyeVelocity, .055f, 5f, dt);
            // A fast stroke can outrun the damped camera. Enforce clearance after IK.
            if (_pickupChest && blend > 0f)
            {
                Vector3 chest = transform.InverseTransformDirection(_pickupChest.position - cameraTransform.position);
                _digEyeOffset.z = Mathf.Max(_digEyeOffset.z, (chest.z + .24f) * blend);
                _digEyeOffset.y = Mathf.Max(_digEyeOffset.y, (chest.y + .22f) * blend);
            }
            if (blend > 0f && _camera && _digNeck)
            {
                // Keep the open collar below the lower frustum plane, including at wide FOV.
                Transform eye = _camera.transform;
                Vector3 bottom = _camera.ViewportPointToRay(new Vector3(.5f, 0f)).direction;
                Vector3 inward = Vector3.Cross(bottom, eye.right).normalized;
                float forwardGain = Vector3.Dot(inward, transform.forward);
                Vector3 neck = _digNeck.position - eye.position - transform.TransformDirection(_digEyeOffset);
                float overlap = Vector3.Dot(inward, neck) + .13f;
                if (forwardGain > .5f && overlap > 0f)
                    _digEyeOffset.z += overlap / forwardGain;
            }
            cameraTransform.position += transform.TransformDirection(_digEyeOffset);
        }


    }
}
