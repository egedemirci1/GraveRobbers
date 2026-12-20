using GraveRobbers.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        internal void FollowSeatedEyes(Quaternion outsideFacing, float seatedWeight)
        {
            if (IsOwner && _localReady && IsSeated)
            {
                FollowEyes();
                if (cameraTransform != null && seatedWeight < 1f)
                {
                    cameraTransform.rotation = Quaternion.Slerp(outsideFacing,
                        transform.rotation * Quaternion.Euler(_pitch, 0, 0), seatedWeight);
                    cameraTransform.position -= FlatForward() * (.16f * (1f - seatedWeight));
                }
            }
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

            // Use the controller as the stable eye frame. Lean forward only when looking at the feet.
            // Keep the eye ahead of the chest but behind the grip. This offset
            // follows view pitch only, never the changing shoulder positions.
            float down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(35f, 85f, _pitch));
            _weaponView = Mathf.MoveTowards(_weaponView, _pickup && _pickup.IsHoldingWeapon ? 1f : 0f, Time.deltaTime * 6f);
            float height = _controller != null ? _controller.height * .93f : 1.67f;
            cameraTransform.localPosition = new Vector3(0f, height, .10f + down * Mathf.Lerp(.18f, .135f, _weaponView));
        }

        float _weaponView;
        Vector3 _digEyeOffset, _digEyeVelocity;
        float _digTilt, _digTiltVelocity;
        bool _pickupCameraActive;
        Vector3 _headBeforePickup;
        Transform _pickupChest;
        Vector3 _chestBeforePickup;
        float _pickupSide;

        // FollowEyes establishes the neutral eye position before this late-frame offset.
        internal void ApplyGroundPickupCamera(float phase, Vector3 target, float size)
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
            float focusPitch = Mathf.Lerp(72f, 54f, Mathf.Sqrt(bulk));
            if (active && _headBone && _pickupChest && _pickup && _pickup.TryGetCanGrip(out Vector3 grip))
            {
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
                Vector3 toGrip = transform.InverseTransformPoint(grip) - (eye + offset);
                float horizontal = new Vector2(toGrip.x, toGrip.z).magnitude;
                focusPitch = Mathf.Clamp(Mathf.Atan2(-toGrip.y, horizontal) * Mathf.Rad2Deg - 7f, 0f, 81f);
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

            float tilt = Mathf.Clamp(focusPitch - _pitch, 0f, 26f) * bend;
            float roll = -2f * side * bend * (1f - _weaponView);
            if (_camera != null && _camera.transform != cameraTransform)
                _camera.transform.localRotation = Quaternion.Euler(_digTilt + tilt, 0f, roll);
            else
                cameraTransform.localRotation = Quaternion.Euler(_pitch + tilt, 0f, roll);
        }

        // Called after shovel IK every frame, including recovery after the stroke.
        internal void KeepDigViewClear(float phase)
        {
            if (!IsOwner || !_localReady || IsSeated || !_headBone || !cameraTransform)
                return;
            Vector3 forward = FlatForward();
            float blend = phase >= 0 && phase < 1
                ? Mathf.SmoothStep(0, 1, Mathf.Min(phase / .30f, (1f - phase) / .28f)) : 0;
            // The rig's upper head bone is above the eyes. Follow the posed
            // head in player space so locomotion never adds camera lag.
            Vector3 eye = _headBone.position + forward * .16f - transform.up * .055f;
            Vector3 target = transform.InverseTransformDirection(eye - cameraTransform.position) * blend;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (dt <= 0) return;
            _digEyeOffset = Vector3.SmoothDamp(_digEyeOffset, target, ref _digEyeVelocity, .055f, 5f, dt);
            _digTilt = Mathf.SmoothDamp(_digTilt, blend * 2f, ref _digTiltVelocity, .16f, 18f, dt);
            cameraTransform.position += transform.TransformDirection(_digEyeOffset);
            if (_camera != null && _camera.transform != cameraTransform)
                _camera.transform.localRotation = Quaternion.Euler(_digTilt, 0, 0);
        }


    }
}
