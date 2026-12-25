using GraveRobbers.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        public bool IsSeated { get; private set; }
        // Read at the point of use, independent of the two components' Update order.
        public Vector2 MoveAxes => _localReady && CanPublishMovement && IsSeated &&
            isActiveAndEnabled && !(_pickup && _pickup.IsDead) && _moveAction is { enabled: true }
                ? _moveAction.ReadValue<Vector2>() : Vector2.zero;

        double _exitLookStart, _exitLookEnd;
        float _exitLookYaw;
        bool _exitLookLocked;

        internal void BeginExitLook(double start, double end)
        {
            _exitLookStart = start;
            _exitLookEnd = end;
            _exitLookYaw = _seatYaw;
            _exitLookLocked = true;
        }

        void UpdateExitLook()
        {
            if (!_exitLookLocked) return;
            float t = (float)((NetworkManager.ServerTime.Time - _exitLookStart) / (_exitLookEnd - _exitLookStart));
            // Hold centre through the exterior door close, even after the turn ends.
            _seatYaw = Mathf.SmoothStep(_exitLookYaw, 0f, t);
        }

        // Remote players use the replicated seat index to disable their
        // physical blocker while inside the vehicle. Their controller stays off.
        public void SetRemoteSeatCollision(bool seated)
        {
            if (IsOwner)
                return;
            if (_controller != null)
                _controller.enabled = false;
            if (_blocker != null)
                _blocker.enabled = !seated;
        }

        public void BeginSeat(Vector3 feetPosition, Quaternion rotation, Collider seat, Transform truck)
        {
            Vector3 eye = cameraTransform ? cameraTransform.position : transform.TransformPoint(StandingEyeOffset());
            _entryEye = truck ? truck.InverseTransformPoint(eye) : eye;
            _entryHeading = truck ? Quaternion.Inverse(truck.rotation) * transform.rotation : transform.rotation;
            // Blend the approach pitch to the horizon on entry. Seat swaps keep their pitch.
            float seatPitch = IsSeated ? Mathf.Clamp(_pitch, -seatLookUp, seatLookDown) : 0f;
            _entryPitchOffset = _pitch - seatPitch;
            IsSeated = true;
            if (IsOwner) _crouching.Value = false;
            SetCrouchAmount(0f);
            _digEyeOffset = _digEyeVelocity = Vector3.zero;
            if (_camera != null && _camera.transform != cameraTransform)
                _camera.transform.localRotation = Quaternion.identity;
            _velocity = Vector3.zero;
            _jumpQueued = false;
            _sprinting = false;
            IgnoreSeat(seat);

            if (_controller != null)
                _controller.enabled = false;
            if (_blocker != null)
                _blocker.enabled = false;

            _seatTruck = truck;
            _rearViewBlend = 0f;
            _exitLookLocked = false;
            _seatYaw = 0f;
            if (truck != null)
            {
                _seatLocalPos = truck.InverseTransformPoint(feetPosition);
                _seatLocalRot = Quaternion.Inverse(truck.rotation) * rotation;
            }

            transform.SetPositionAndRotation(feetPosition, rotation);
            _pitch = seatPitch;
            PublishLookPitch();
            if (cameraTransform != null)
                cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            _animSpeed.Value = 0f;
            _animSprint.Value = false;
            _animGrounded.Value = true;
            if (_walkAnimation == null)
                _walkAnimation = GetComponent<PlayerWalkAnimation>();
            _walkAnimation?.SetLocomotion(0f, false, true);
        }

        public void EndSeat(Vector3 feetPosition, Quaternion rotation)
        {
            if (_exitLookLocked) _seatYaw = 0f;
            _exitLookLocked = false;
            IsSeated = false;
            _seatTruck = null;
            _velocity = Vector3.zero;
            _jumpQueued = false;
            Vector3 flatForward = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
            if (flatForward.sqrMagnitude < 0.0001f)
                flatForward = Vector3.forward;
            rotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up) * Quaternion.Euler(0f, _seatYaw, 0f);
            _seatYaw = 0f;
            transform.SetPositionAndRotation(feetPosition, rotation);
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = StandingEyeOffset();
                cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
            IgnoreSeat(null);

            if (_blocker != null)
                _blocker.enabled = true;
            if (_controller != null && IsOwner)
                _controller.enabled = true;
        }

        void IgnoreSeat(Collider seat)
        {
            if (_seatCollider != null)
            {
                if (_controller != null)
                    Physics.IgnoreCollision(_controller, _seatCollider, false);
                if (_blocker != null)
                    Physics.IgnoreCollision(_blocker, _seatCollider, false);
            }

            _seatCollider = seat;
            if (seat == null)
                return;

            if (_controller != null)
                Physics.IgnoreCollision(_controller, seat, true);
            if (_blocker != null)
                Physics.IgnoreCollision(_blocker, seat, true);
        }


    }
}
