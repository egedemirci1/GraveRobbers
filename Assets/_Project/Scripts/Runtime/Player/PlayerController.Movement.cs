using GraveRobbers.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        const float GroundJumpGrace = .10f;
        float _groundJumpUntil = float.NegativeInfinity;
        readonly RaycastHit[] _slopeHits = new RaycastHit[8];

        void EnableInput()
        {
            if (inputActions == null)
            {
                Debug.LogError("PlayerController: InputActionAsset is missing.", this);
                return;
            }

            if (_playerMap != null)
                return;

            _playerMap = inputActions.FindActionMap("Player", throwIfNotFound: true);
            _moveAction = _playerMap.FindAction("Move", throwIfNotFound: true);
            _lookAction = _playerMap.FindAction("Look", throwIfNotFound: true);
            _jumpAction = _playerMap.FindAction("Jump", throwIfNotFound: true);
            _sprintAction = _playerMap.FindAction("Sprint", throwIfNotFound: true);
            _crouchAction = _playerMap.FindAction("Crouch");

            _jumpAction.performed += OnJumpPerformed;
            _playerMap.Enable();
        }

        void DisableInput()
        {
            if (_jumpAction != null)
                _jumpAction.performed -= OnJumpPerformed;

            _playerMap?.Disable();
            _playerMap = null;
            _moveAction = null;
            _lookAction = null;
            _jumpAction = null;
            _sprintAction = null;
            _crouchAction = null;
        }

        void OnJumpPerformed(InputAction.CallbackContext _)
        {
            if (_localReady)
                _jumpQueued = true;
        }

        bool CanPublishMovement => IsSpawned && IsOwner && NetworkManager &&
            NetworkManager.IsListening && !NetworkManager.ShutdownInProgress &&
            _lookPitch.GetBehaviour() == this;

        void Update()
        {
            if (!_localReady || !CanPublishMovement || (_pickup && _pickup.IsDead))
                return;

            // Esc bakışı kapatmaz; cursor oyun sırasında kilitli kalır.
            _wantCursorLock = lockCursor;
            ApplyCursorState();
            HandleLook();
            if (IsSeated)
            {
                _groundJumpUntil = float.NegativeInfinity;
                _stamina?.TickSprint(false, false, false, true, 0f);
                _velocity = Vector3.zero;
                _jumpQueued = false;
                if (_animSpeed.Value != 0f || _animSprint.Value)
                {
                    _animSpeed.Value = 0f;
                    _animSprint.Value = false;
                    _animGrounded.Value = true;
                    _walkAnimation?.SetLocomotion(0f, false, true);
                }

                return;
            }

            HandleMove();
        }

        void ApplyCursorState()
        {
            if (!lockCursor)
                return;

            if (_wantCursorLock)
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                    Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void HandleLook()
        {
            if (_mapInspectionActive || cameraTransform == null || (_pickup && _pickup.ChoosingDrop))
                return;

            UpdateWeaponView();
            if (_exitLookLocked || (IsSeated && _pickup && _pickup.BoardingCameraActive)) return;
            if (_pickup != null && (_pickup.IsPlacing || _pickup.IsGroundPickingUp))
            {
                if (_pitch > DownLimit)
                    ApplyLookDelta(0f, 0f);
                return;
            }

            // Esc ile bilinçli açıldıysa bakışı durdur; kilit başarısız olsa bile bakış çalışsın.
            if (lockCursor && !_wantCursorLock)
                return;

            Vector2 look = Vector2.zero;

            // Editor / MPPM'de Input Action bazen 0 gelir — mouse delta daha güvenilir.
            if (Mouse.current != null)
                look = Mouse.current.delta.ReadValue();

            if (look.sqrMagnitude < 0.0001f && _lookAction != null)
                look = _lookAction.ReadValue<Vector2>();

            if (look.sqrMagnitude < 0.0001f && _pitch <= DownLimit)
                return;

            float sensitivity = lookSensitivity * _lookScale * (_pickup ? _pickup.SightSensitivity : 1f);
            float yaw = look.x * sensitivity;
            float pitchDelta = look.y * sensitivity;
            ApplyLookDelta(yaw, pitchDelta);
        }

        void ApplyLookDelta(float yaw, float pitchDelta)
        {
            if (IsSeated)
            {
                float yawLimit = _pickup && _pickup.CanTurnBackWhileDriving ? 178f : seatYawLimit;
                _seatYaw = Mathf.Clamp(_seatYaw + yaw, -yawLimit, yawLimit);
            }
            else
                transform.Rotate(0f, yaw, 0f);

            _pitch = Mathf.Clamp(_pitch - pitchDelta,
                IsSeated ? -seatLookUp : minPitch, DownLimit);
            PublishLookPitch();
            cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        void PublishLookPitch()
        {
            if (CanPublishMovement)
                _lookPitch.Value = (short)Mathf.RoundToInt(_pitch * 10f);
        }

        internal void SetMapInspection(bool inspecting)
        {
            if (!IsOwner || (inspecting && _pickup && _pickup.SeatedIndex >= 0)) return;
            if (_mapInspectionActive == inspecting) return;
            _mapInspectionActive = inspecting;
            if (inspecting) _mapReturnPitch = _pitch;
            _pitch = inspecting ? Mathf.Clamp(32f, minPitch, DownLimit) : _mapReturnPitch;
            if (cameraTransform) cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            PublishLookPitch();
        }

        void HandleMove()
        {
            bool grounded = _controller.isGrounded;
            UpdateCrouch(grounded);
            if (grounded && _velocity.y <= 0f)
            {
                _groundJumpUntil = Time.time + GroundJumpGrace;
                _velocity.y = groundedStickForce;
            }

            bool pickingUp = _pickup != null && (_pickup.IsGroundPickingUp || _pickup.IsPlacing ||
                _pickup.IsPouring || _pickup.InspectingMap);
            Vector2 moveInput = pickingUp ? Vector2.zero : _moveAction.ReadValue<Vector2>();
            Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;
            if (move.sqrMagnitude > 1f)
                move.Normalize();

            bool moving = move.sqrMagnitude > 0.01f;
            bool wantsSprint = moving && !IsCrouching && !(_pickup && _pickup.SightRaised) && _sprintAction.IsPressed()
                && (!_stamina || _stamina.CanSprint);

            float speed = (wantsSprint ? sprintSpeed : walkSpeed) * SpeedMultiplier;
            speed *= Mathf.Lerp(1f, .48f, CrouchAmount);
            float dt = Time.deltaTime;
            Vector3 step = move * (speed * dt);
            bool jumped = _jumpQueued && _velocity.y <= 0f && Time.time <= _groundJumpUntil &&
                !pickingUp && !IsCrouching;
            if (jumped)
            {
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _groundJumpUntil = float.NegativeInfinity;
            }
            _jumpQueued = false;
            _velocity.y += gravity * dt;
            step.y = _velocity.y * dt;
            if (!jumped && grounded && moving && step.y < 0f)
                step.y = Mathf.Min(step.y, DownhillStep(step));

            Vector3 before = transform.position;
            if (moving && !jumped) PushLootAhead(step);
            CollisionFlags collision = _controller.Move(step);
            if ((collision & CollisionFlags.Above) != 0 && _velocity.y > 0f)
                _velocity.y = 0f;
            Vector3 travel = transform.position - before;
            travel.y = 0f;
            float planarSpeed = moving && dt > 0f
                ? Mathf.Min(travel.magnitude / dt, move.magnitude * speed)
                : 0f;
            // Ignore the small position corrections made by the capsule at rest.
            if (planarSpeed < .05f) planarSpeed = 0f;
            bool advanced = planarSpeed > 0f;
            if (_stamina)
            {
                // RefreshCarrySpeed maps 5 to 10 weight units onto 0.80 to 0.55 speed.
                float load = Mathf.InverseLerp(.80f, .55f, SpeedMultiplier);
                _stamina.TickSprint(wantsSprint, advanced, IsCrouching, false, load);
            }
            _sprinting = wantsSprint && advanced;

            bool onGround = (collision & CollisionFlags.Below) != 0 && _velocity.y <= 0f;
            _animSpeed.Value = planarSpeed;
            _animSprint.Value = _sprinting;
            _animGrounded.Value = onGround;
            if (_walkAnimation == null)
                _walkAnimation = GetComponent<PlayerWalkAnimation>();
            _walkAnimation?.SetLocomotion(planarSpeed, _sprinting, onGround);
        }

        float DownhillStep(Vector3 step)
        {
            Vector3 planar = new Vector3(step.x, 0f, step.z);
            float tolerance = _controller.skinWidth + .02f;
            float reach = planar.magnitude * Mathf.Tan(Mathf.Min(55f, _controller.slopeLimit) * Mathf.Deg2Rad)
                + tolerance;
            Vector3 feet = transform.TransformPoint(_controller.center - Vector3.up * (_controller.height * .5f));
            Vector3 origin = feet + planar + Vector3.up * tolerance;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, _slopeHits, reach + tolerance,
                ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _slopeHits[i];
                if (hit.distance >= nearest || hit.transform.IsChildOf(transform) ||
                    Physics.GetIgnoreLayerCollision(gameObject.layer, hit.collider.gameObject.layer) ||
                    Physics.GetIgnoreCollision(_controller, hit.collider)) continue;
                nearest = hit.distance;
                normal = hit.normal;
            }
            if (normal.y <= 0f || Vector3.Angle(normal, Vector3.up) > _controller.slopeLimit) return 0f;
            float descent = -Vector3.Dot(normal, planar) / normal.y;
            return descent < 0f ? -Mathf.Min(reach, Mathf.Max(-descent, nearest - tolerance) + tolerance) : 0f;
        }

    }
}
