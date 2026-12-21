using GraveRobbers.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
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
        }

        void OnJumpPerformed(InputAction.CallbackContext _)
        {
            if (_localReady)
                _jumpQueued = true;
        }

        void Update()
        {
            if (!_localReady || !IsOwner)
                return;

            // Esc bakışı kapatmaz; cursor oyun sırasında kilitli kalır.
            _wantCursorLock = lockCursor;
            ApplyCursorState();
            MoveAxes = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            HandleLook();
            if (IsSeated)
            {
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
            if (cameraTransform == null)
                return;

            UpdateWeaponView();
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

            float yaw = look.x * lookSensitivity;
            float pitchDelta = look.y * lookSensitivity;
            ApplyLookDelta(yaw, pitchDelta);
        }

        void ApplyLookDelta(float yaw, float pitchDelta)
        {
            if (IsSeated)
                _seatYaw = Mathf.Clamp(_seatYaw + yaw, -seatYawLimit, seatYawLimit);
            else
                transform.Rotate(0f, yaw, 0f);

            _pitch = Mathf.Clamp(_pitch - pitchDelta,
                IsSeated ? -seatLookUp : minPitch, DownLimit);
            _lookPitch.Value = (short)Mathf.RoundToInt(_pitch * 10f);
            cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        void HandleMove()
        {
            bool grounded = _controller.isGrounded;
            if (grounded && _velocity.y < 0f)
                _velocity.y = groundedStickForce;

            bool pickingUp = _pickup != null && (_pickup.IsGroundPickingUp || _pickup.IsPlacing || _pickup.IsPouring);
            Vector2 moveInput = pickingUp ? Vector2.zero : _moveAction.ReadValue<Vector2>();
            Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;
            if (move.sqrMagnitude > 1f)
                move.Normalize();

            bool wantsSprint = _sprintAction.IsPressed() && move.sqrMagnitude > 0.01f;
            if (_stamina != null)
            {
                _stamina.TickSprint(wantsSprint && _stamina.CanSprint);
                wantsSprint = wantsSprint && _stamina.CanSprint;
            }

            float speed = (wantsSprint ? sprintSpeed : walkSpeed) * SpeedMultiplier;
            _controller.Move(move * (speed * Time.deltaTime));
            bool moving = move.sqrMagnitude > 0.01f;
            _sprinting = wantsSprint && moving;

            if (_jumpQueued && grounded && !pickingUp)
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

            _jumpQueued = false;
            _velocity.y += gravity * Time.deltaTime;
            _controller.Move(_velocity * Time.deltaTime);

            bool onGround = _controller.isGrounded && _velocity.y <= 0f;
            float planarSpeed = move.magnitude * speed;
            _animSpeed.Value = planarSpeed;
            _animSprint.Value = _sprinting;
            _animGrounded.Value = onGround;
            if (_walkAnimation == null)
                _walkAnimation = GetComponent<PlayerWalkAnimation>();
            _walkAnimation?.SetLocomotion(planarSpeed, _sprinting, onGround);
        }

    }
}
