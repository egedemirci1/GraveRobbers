using GraveRobbers.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Player
{
    /// <summary>
    /// Owner-only movement / look. Proxies are driven by ClientNetworkTransform.
    /// Body tint follows OwnerClientId (up to 4 distinct colors).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public partial class PlayerController : NetworkBehaviour
    {
        static readonly Color[] ClientColors =
        {
            new Color(0.35f, 0.65f, 1.00f), // 0 blue
            new Color(1.00f, 0.50f, 0.25f), // 1 orange
            new Color(0.40f, 0.85f, 0.45f), // 2 green
            new Color(0.85f, 0.40f, 0.90f), // 3 purple
        };

        [Header("References")]
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] Transform cameraTransform;
        [SerializeField] MeshRenderer bodyRenderer;
        [SerializeField] GameObject[] characterPrefabs;

        [Header("Movement")]
        [SerializeField] float walkSpeed = 4.5f;
        [SerializeField] float sprintSpeed = 7.5f;
        [SerializeField] float jumpHeight = 1.2f;
        [SerializeField] float gravity = -20f;
        [SerializeField] float groundedStickForce = -2f;

        [Header("Look")]
        [SerializeField] float lookSensitivity = 0.15f;
        float _lookScale = 1;
        [SerializeField] float minPitch = -85f;
        [SerializeField] float maxPitch = 85f;
        [SerializeField, Range(0, 120)] float seatYawLimit = 95f;
        [SerializeField, Range(0, 85)] float seatLookUp = 50f;
        [SerializeField, Range(0, 85)] float seatLookDown = 65f;
        [SerializeField] bool lockCursor = true;

        readonly NetworkVariable<int> _spawnIndex = new(
            -1,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        readonly NetworkVariable<float> _animSpeed = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        readonly NetworkVariable<bool> _animSprint = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        readonly NetworkVariable<bool> _animGrounded = new(
            true,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        CharacterController _controller;
        GraveRobbers.Interaction.PickupSystem _pickup;
        internal float WeaponPace => _animGrounded.Value
            ? Mathf.Clamp01(_animSpeed.Value / (_animSprint.Value ? 5f : 3f)) *
              (_animSprint.Value ? 1f : .38f) : 0f;
        PlayerStamina _stamina;
        PlayerWalkAnimation _walkAnimation;
        Camera _camera;
        AudioListener _audioListener;
        InputActionMap _playerMap;
        InputAction _moveAction;
        InputAction _lookAction;
        InputAction _jumpAction;
        InputAction _sprintAction;

        Vector3 _velocity;
        // The root transform carries yaw only. Replicate vertical look in tenths of a degree.
        readonly NetworkVariable<short> _lookPitch = new(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> _crouching = new(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        float _pitch;
        float _mapReturnPitch;
        bool _mapInspectionActive;
        public float LookPitch => _pitch;
        bool _jumpQueued;
        bool _localReady;
        bool _wantCursorLock = true;
        bool _sprinting;
        Transform _visual;
        FirstPersonView _firstPerson;
        Transform _headBone;
        Transform _pickupHead;
        float _restHeadForward;
        float _restHeadUp;
        CapsuleCollider _blocker;
        Collider _seatCollider;

        Transform _seatTruck;
        Vector3 _seatLocalPos;
        Quaternion _seatLocalRot;
        float _seatYaw;

        public float SpeedMultiplier { get; set; } = 1f;
        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _lookScale = Mathf.Clamp(PlayerPrefs.GetFloat("LookScale",1),.25f,2.5f);
            _pickup = GetComponent<GraveRobbers.Interaction.PickupSystem>();
            _stamina = GetComponent<PlayerStamina>();
            _walkAnimation = GetComponent<PlayerWalkAnimation>();
            _camera = GetComponentInChildren<Camera>(true);
            if (_camera) _camera.fieldOfView = Mathf.Min(179f, _camera.fieldOfView + 4f);
            _audioListener = GetComponentInChildren<AudioListener>(true);

            if (cameraTransform == null && _camera != null)
                cameraTransform = _camera.transform.parent != null
                    ? _camera.transform.parent
                    : _camera.transform;

            if (bodyRenderer == null)
            {
                var body = transform.Find("Body");
                if (body != null)
                    bodyRenderer = body.GetComponent<MeshRenderer>();
            }

            if (GetComponent<NetworkObject>() != null)
                SetLocalGearActive(false);

            EnsureBodyBlocker();
            _standingHeight = _controller.height;
            _standingCenter = _controller.center;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            _arrivalPlaced = false;
            _arrivalRequested = false;
            _pitch = Mathf.Clamp(_lookPitch.Value * .1f, minPitch, maxPitch);

            _spawnIndex.OnValueChanged += OnSpawnIndexChanged;
            _animSpeed.OnValueChanged += OnAnimStateChanged;
            _animSprint.OnValueChanged += OnAnimStateChanged;
            _animGrounded.OnValueChanged += OnAnimStateChanged;
            AttachCharacterVisual();
            SetCrouchAmount(_crouching.Value ? 1f : 0f);
            ApplyNetworkAnim();

            if (IsServer)
            {
                SpawnPoint point = SpawnPoint.ServerClaim(OwnerClientId);
                if (point != null)
                {
                    _spawnIndex.Value = point.Index;
                    ApplySpawnTransform(point.transform);
                }
            }
            else if (IsOwner && _spawnIndex.Value >= 0)
            {
                ApplySpawnByIndex(_spawnIndex.Value);
            }

            if (IsOwner)
            {
                SetLocalGearActive(true);
                EnableInput();
                _localReady = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameScenes.Gameplay;
                if (!_localReady) StartCoroutine(RequestArrival());

                _wantCursorLock = lockCursor;
                ApplyCursorState();
            }
            else
            {
                SetLocalGearActive(false);
                if (_controller != null)
                    _controller.enabled = false;
            }
        }

        public override void OnNetworkDespawn()
        {
            StopAllCoroutines();
            SetCrouchAmount(0f);
            _spawnIndex.OnValueChanged -= OnSpawnIndexChanged;
            _animSpeed.OnValueChanged -= OnAnimStateChanged;
            _animSprint.OnValueChanged -= OnAnimStateChanged;
            _animGrounded.OnValueChanged -= OnAnimStateChanged;

            if (IsServer)
                SpawnPoint.ServerRelease(OwnerClientId);

            DisableInput();
            _localReady = false;

            if (IsOwner && lockCursor)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            base.OnNetworkDespawn();
        }

        void OnSpawnIndexChanged(int previous, int current)
        {
            if (current >= 0 && !_arrivalPlaced)
                ApplySpawnByIndex(current);
        }

        void OnDisable()
        {
            DisableInput();
        }

        void LateUpdate()
        {
            if (IsSpawned && _pickup && _pickup.IsDead)
            {
                if (_visual)
                {
                    float fall = _pickup.DeathFall;
                    _visual.localRotation = Quaternion.Euler(-88f * fall, 0, 0);
                    _visual.localPosition = Vector3.up * (.16f * fall);
                }
                return;
            }
            if (IsSpawned && !IsOwner)
            {
                AdvanceCrouch(_crouching.Value && (!_pickup || _pickup.SeatedIndex < 0));
                float target = Mathf.Clamp(_lookPitch.Value * .1f, minPitch, maxPitch);
                _pitch = Mathf.Lerp(_pitch, target, 1f - Mathf.Exp(-24f * Time.deltaTime));
            }

            if (IsOwner && IsSeated && _seatTruck != null)
            {
                UpdateExitLook();
                Quaternion look = _seatTruck.rotation * _seatLocalRot * Quaternion.Euler(0f, _seatYaw, 0f);
                transform.SetPositionAndRotation(_seatTruck.TransformPoint(_seatLocalPos), look);
            }

            if (IsSpawned && !IsOwner && _animGrounded.Value && !IsSeated)
                GroundRemoteBody();
            KeepHeadBehindCamera();
            if (IsSpawned && _walkAnimation)
                _walkAnimation.ApplyStandingTurn(IsSeated || (_pickup && _pickup.SeatedIndex >= 0), CrouchAmount);
            if (IsSpawned && CrouchAmount > 0f)
                ApplyCrouchPose();
            if (IsOwner && _localReady && !IsSeated)
            {
                FollowEyes();
                if (_headBone) _headBeforePickup = _headBone.position;
                if (_pickupChest) _chestBeforePickup = _pickupChest.position;
            }
        }

        // SeatedPose runs after locomotion and moves the head with the pelvis.
        void OnAnimStateChanged(float previous, float current) => ApplyNetworkAnim();

        void OnAnimStateChanged(bool previous, bool current) => ApplyNetworkAnim();

        void ApplyNetworkAnim()
        {
            if (_walkAnimation == null)
                _walkAnimation = GetComponent<PlayerWalkAnimation>();
            _walkAnimation?.SetLocomotion(_animSpeed.Value, _animSprint.Value, _animGrounded.Value);
        }

        internal void SetDead(bool dead)
        {
            if (_blocker) _blocker.enabled = !dead;
            if (_controller) _controller.enabled = false;
            _velocity = Vector3.zero;
            _jumpQueued = _sprinting = false;
            if (IsOwner)
            {
                _crouching.Value = false;
                _animSpeed.Value = 0;
                _animSprint.Value = false;
                _animGrounded.Value = true;
                _walkAnimation?.SetLocomotion(0, false, true);
            }
            SetCrouchAmount(0);
            if (dead) return;

            if (_visual) _visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ApplySpawnByIndex(_spawnIndex.Value);
            if (!IsOwner) return;
            _controller.enabled = true;
            if (_blocker) Physics.IgnoreCollision(_controller, _blocker, true);
            if (TryGetComponent<Unity.Netcode.Components.NetworkTransform>(out var sync) && sync.CanCommitToTransform)
                sync.Teleport(transform.position, transform.rotation, transform.localScale);
            _pitch = 0;
            PublishLookPitch();
            if (cameraTransform) cameraTransform.localRotation = Quaternion.identity;
            _stamina?.RestoreAfterDeath();
        }

        void ApplySpawnByIndex(int index)
        {
            var points = FindObjectsByType<SpawnPoint>();
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i].Index == index)
                {
                    ApplySpawnTransform(points[i].transform);
                    return;
                }
            }
        }

        void ApplySpawnTransform(Transform point)
        {
            bool wasEnabled = _controller != null && _controller.enabled;
            if (_controller != null)
                _controller.enabled = false;

            transform.SetPositionAndRotation(point.position, point.rotation);

            if (_controller != null)
                _controller.enabled = wasEnabled || IsOwner;
        }

    }
}
