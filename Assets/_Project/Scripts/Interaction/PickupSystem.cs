using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GraveRobbers.Interaction
{
    /// <summary>
    /// Per-player carry. Server validates; only this player's held loot drops on disconnect.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public partial class PickupSystem : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] Transform holdPoint;
        [SerializeField] Transform rayOrigin;
        [SerializeField] PlayerController playerController;

        [Header("Tuning")]
        const float PickupReach = 1.75f;
        const float PickupRayRange = 3.2f;
        [SerializeField] float doorRange = 3.5f;
        [SerializeField] float seatRange = 3.5f;
        [SerializeField] LayerMask lootMask;

        readonly NetworkVariable<NetworkObjectReference> _heldLootRef = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        readonly NetworkVariable<int> _seatIndex = new(
            -1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public int SeatedIndex => _seatIndex.Value;
        double _busyUntil;
        int _leaving = -1;
        SeatedPose _pose;
        double _doorUntil;
        const float GroundPickupTime = .85f;
        double _pickupStart = -1;
        Vector3 _pickupPosition;
        Quaternion _pickupRotation;
        Vector3 _stepDirection;
        float _stepDistance, _stepApplied;
        public bool IsGroundPickingUp => IsSpawned && _pickupStart >= 0 &&
            NetworkManager.ServerTime.Time < _pickupStart + GroundPickupTime;
        bool InTransit => NetworkManager.ServerTime.Time < _busyUntil;


        LootItem _lookTarget;
        VehicleDoor _lookDoor;
        bool _doorReachable;
        VehicleSeat _lookSeat;
        LootItem _serverHeld;
        double _nextShot;
        const double DigDuration = .92;
        readonly NetworkVariable<double> _digStart = new(-1d);
        readonly NetworkVariable<double> _pourStart = new(-1d);
        internal float DigPhase => IsSpawned && _digStart.Value >= 0 && SeatedIndex < 0
            ? (float)((NetworkManager.ServerTime.Time - _digStart.Value) / DigDuration)
            : -1f;
        GameObject _hudRoot;
        InteractionPrompt _prompt;
        bool _driving;
        float _driveSend;

        public bool IsHolding => _heldLootRef.Value.TryGet(out NetworkObject _);

        internal LootItem HeldItem => _heldLootRef.Value.TryGet(out NetworkObject obj)
            && obj.TryGetComponent(out LootItem item) ? item : null;

        public bool HasFreeHand => !IsHolding || (HeldItem is LootItem item && item.OneHanded);

        public bool IsHoldingWeapon =>
            _heldLootRef.Value.TryGet(out NetworkObject held)
            && held.TryGetComponent(out LootItem loot)
            && loot.IsWeapon;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (GetComponent<SeatedPose>() == null)
                gameObject.AddComponent<SeatedPose>();
            _pose = GetComponent<SeatedPose>();
            _leaving = -1;
            _closeAfterEntry = _exitQueued = false;
            _busyUntil = 0;
            _doorUntil = 0;
            _pickupStart = -1;
            _placing = null;
            _noRoomUntil = 0;
            _heldLootRef.OnValueChanged += OnHeldChanged;

            if (playerController == null)
                playerController = GetComponent<PlayerController>();

            _seatIndex.OnValueChanged += OnSeatChanged;
            OnSeatChanged(-1, _seatIndex.Value);

            if (rayOrigin == null)
            {
                var cam = GetComponentInChildren<Camera>(true);
                if (cam != null)
                    rayOrigin = cam.transform;
            }

            if (lootMask.value == 0)
                lootMask = LayerMask.GetMask("Loot");

            if (IsOwner)
                EnsureHud();

            if (IsServer)
            {
                VehicleDoorRig.Ensure();
                SendDoorSnapshot(OwnerClientId);
                SendFillerSnapshot(OwnerClientId);
            }

            RefreshCarrySpeed();
        }

        public override void OnNetworkDespawn()
        {
            PickupEngineAudio.SetDriver(this, false);
            EndPour();
            _heldLootRef.OnValueChanged -= OnHeldChanged;
            _seatIndex.OnValueChanged -= OnSeatChanged;

            // Only this player's loot — other players' holds are untouched.
            if (IsServer && _serverHeld != null)
                ServerReleaseHeld();

            if (IsServer)
                VehicleSeatRig.Release(OwnerClientId);

            if (IsOwner)
            {
                ClearHighlight();
                if (_fuelChime && _fuelChime.clip) Destroy(_fuelChime.clip);
                _lastFuelAlert = 0;
                if (_hudRoot != null)
                    Destroy(_hudRoot);
            }

            base.OnNetworkDespawn();
        }

        void OnHeldChanged(NetworkObjectReference previous, NetworkObjectReference current)
        {
            RefreshCarrySpeed();
            _heldHintUntil = Time.unscaledTime + 3f;
        }

        void OnSeatChanged(int previous, int current)
        {
            _trackingFuel = false;
            if (current >= 0)
            {
                PickupVehicle.Ensure();
                VehicleSeatRig.Ensure();
            }
            var seats = VehicleSeatRig.Seats;
            PickupEngineAudio.SetDriver(this, current >= 0 && seats != null &&
                current < seats.Length && seats[current].IsDriverSeat);
            if (playerController != null && !IsOwner)
                playerController.SetRemoteSeatCollision(current >= 0);
        }

        void RefreshCarrySpeed()
        {
            if (playerController == null)
                return;

            if (_heldLootRef.Value.TryGet(out NetworkObject netObj) &&
                netObj.TryGetComponent(out LootItem loot))
            {
                float t = Mathf.InverseLerp(1f, 10f, loot.Weight);
                playerController.SpeedMultiplier = Mathf.Lerp(1f, 0.55f, t);
            }
            else
            {
                playerController.SpeedMultiplier = 1f;
            }
        }

        SkinnedMeshRenderer _hands;
        int _curlIndex = -1;

        void LateUpdate()
        {
            if (_hands == null && IsSpawned)
            {
                var visual = transform.Find("Character");
                if (visual != null)
                    _hands = visual.GetComponentInChildren<SkinnedMeshRenderer>();
                if (_hands != null)
                    _curlIndex = _hands.sharedMesh.GetBlendShapeIndex("CarryCurl");
            }
            LootItem loot = null;
            bool carrying = IsSpawned && _heldLootRef.Value.TryGet(out NetworkObject held)
                && held.TryGetComponent(out loot) && loot.IsHeld.Value && loot.HeldByClientId.Value == OwnerClientId;
            float pickupPhase = !carrying || _pickupStart < 0 ? 1f : Mathf.Clamp01(
                (float)(NetworkManager.ServerTime.Time - _pickupStart) / GroundPickupTime);
            float dropPhase = IsPlacing ? PlacementPhase : -1f;
            if (dropPhase >= 0) pickupPhase = dropPhase;
            if (_hands != null && _curlIndex >= 0)
            {
                var seats = VehicleSeatRig.Seats;
                int index = SeatedIndex;
                bool gripping = index >= 0 && seats != null && index < seats.Length &&
                    seats[index] != null && seats[index].IsDriverSeat;
                float curl = carrying && loot.leftPalm != loot.rightPalm ? 90f : 0f;
                if (carrying && loot.TryGetComponent<Heirloom>(out _))
                    curl = HeirloomGrip.Curl(loot, pickupPhase);
                if (dropPhase >= 0)
                    curl *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ReleasePhase, .52f, dropPhase));
                if (carrying && loot.fuelCan)
                    curl *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.40f, .48f, pickupPhase));
                _hands.SetBlendShapeWeight(_curlIndex, gripping ? 100f : curl);
            }
            if (dropPhase >= 0)
                PosePlacement(dropPhase, carrying && loot == _placing);
            else if (carrying)
            {
                float phase = loot.IsShovel ? DigPhase : -1f;
                var pose = pickupPhase < 1f ? GroundPickupPose.Prepare(transform, pickupPhase,
                    _pickupPosition.y - transform.position.y) : null;
                var arms = GroundPickupPose.CaptureArms(pose);
                CarryGrip.Apply(transform, loot, phase);
                if (loot.fuelCan && IsPouring)
                    PresentPour(loot);
                if (pickupPhase < 1f)
                    GroundPickupPose.Apply(pose, loot, _pickupPosition, _pickupRotation, pickupPhase, arms);
                else if (_pickupStart >= 0)
                    _pickupStart = -1;
            }
            if (IsOwner && playerController != null)
            {
                playerController.KeepDigViewClear(carrying && loot.IsShovel ? DigPhase : -1f);
                float cameraPhase = IsGroundPickingUp
                    ? (float)(NetworkManager.ServerTime.Time - _pickupStart) / GroundPickupTime : -1f;
                float size = carrying && loot.CarryBox != null
                    ? loot.CarryBox.size.y * loot.transform.lossyScale.y : 0f;
                if (dropPhase >= 0)
                    playerController.ApplyGroundPickupCamera(dropPhase, _placement.position, _placementSize);
                else
                    playerController.ApplyGroundPickupCamera(cameraPhase, _pickupPosition, size);
            }
        }

        void Update()
        {
            if (IsSpawned) TickPour();
            if (IsSpawned && IsServer) CompleteBoarding();
            if (IsSpawned && IsServer && _leaving >= 0 && !InTransit)
                CompleteExit();
            if (!IsOwner || !IsSpawned)
                return;

            AdvancePickupStep();
            UpdateLookTarget();
            TickDrive();
            bool exiting = HandleSeatExit();
            UpdatePrompt();

            if (!exiting && !InTransit && !IsPouring && _leaving < 0 && NetworkManager.ServerTime.Time >= _doorUntil)
                HandleInput();
        }

    }
}
