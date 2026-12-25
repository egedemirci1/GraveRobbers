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
        const float HandoffDuration = .46f;
        double _pickupStart = -1;
        Vector3 _pickupPosition;
        Quaternion _pickupRotation;
        Vector3 _stepDirection;
        float _stepDistance, _stepApplied;
        public bool IsGroundPickingUp => IsSpawned && _pickupStart >= 0 &&
            NetworkManager.ServerTime.Time < _pickupStart + GroundPickupTime;
        internal bool TryGetPickupGrip(out Vector3 grip)
        {
            if (IsPlacing && _bedReach.Active)
            {
                grip = _bedReach.Contact;
                return true;
            }
            if (IsGroundPickingUp && !IsPlacing && _cargoReach.Active)
            {
                grip = _cargoReach.Contact;
                return true;
            }
            var can = IsPlacing ? _placing : IsGroundPickingUp ? _pickupAnimationItem : null;
            grip = default;
            if (!can || !can.fuelCan) return false;
            // Keep looking at the original contact, even after the server releases the can.
            var pose = IsPlacing ? _placement : new Pose(_pickupPosition, _pickupRotation);
            grip = pose.position + pose.rotation * Vector3.Scale(can.rightPalm, can.transform.lossyScale);
            return true;
        }
        bool IsReloading => IsSpawned && _reloadStart.Value >= 0 &&
            NetworkManager.ServerTime.Time < _reloadStart.Value + ReloadDuration;
        bool InTransit => IsDead || Treating || NetworkManager.ServerTime.Time < _busyUntil || IsReloading;

        LootItem _lookTarget;
        LootItem _pickupAnimationItem;
        VehicleDoor _lookDoor;
        bool _doorReachable;
        VehicleSeat _lookSeat;
        LootItem _serverHeld;
        LootItem _serverLeftHeld;
        LootItem _serverHolsteredWeapon;
        double _nextShot;
        const double DigDuration = .92;
        const double ReloadDuration = 1.25;
        LootItem _reloadItem;
        readonly NetworkVariable<double> _digStart = new(-1d);
        readonly NetworkVariable<double> _pourStart = new(-1d);
        internal float DigPhase => IsSpawned && _digStart.Value >= 0 && SeatedIndex < 0
            ? (float)((NetworkManager.ServerTime.Time - _digStart.Value) / DigDuration)
            : -1f;
        GameObject _hudRoot;
        InteractionPrompt _prompt;
        bool _driving;
        float _driveSend;
        bool _mapInspection;
        internal bool InspectingMap => _mapInspection;
        internal Transform MapView => rayOrigin;

        internal void SetMapInspection(bool inspecting)
        {
            if (!IsOwner) return;
            _mapInspection = inspecting;
            if (playerController) playerController.SetMapInspection(inspecting);
        }

        // Animation can still tick after the session has released its spawn manager.
        bool CanResolveItems => IsSpawned && NetworkManager && NetworkManager.IsListening &&
            !NetworkManager.ShutdownInProgress && NetworkManager.SpawnManager != null;

        bool TryResolveItem(NetworkObjectReference reference, out NetworkObject obj)
        {
            obj = null;
            return CanResolveItems && reference.TryGet(out obj, NetworkManager);
        }

        public bool IsHolding => TryResolveItem(_heldLootRef.Value, out _) ||
            TryResolveItem(_leftHeldLootRef.Value, out _);

        internal LootItem RightHeldItem => TryResolveItem(_heldLootRef.Value, out NetworkObject obj)
            && obj.TryGetComponent(out LootItem item) ? item : null;

        internal LootItem HeldItem => RightHeldItem ? RightHeldItem : LeftHeldItem;

        internal LootItem LeftHeldItem => TryResolveItem(_leftHeldLootRef.Value, out NetworkObject obj)
            && obj.TryGetComponent(out LootItem item) ? item : null;

        internal LootItem DropItem => HeldItem;

        internal bool IsSingleHandWeapon(LootItem item) => item && item.IsWeapon &&
            HeldItem == item && LeftHeldItem && LeftHeldItem != item;

        internal LootItem HolsteredWeapon => TryResolveItem(_holsteredWeaponRef.Value, out NetworkObject obj)
            && obj.TryGetComponent(out LootItem item) ? item : null;

        public bool HasFreeHand => !RightHeldItem || !LeftHeldItem ||
            (RightHeldItem == LeftHeldItem && RightHeldItem.CanFireOneHanded);

        public bool IsHoldingWeapon =>
            (RightHeldItem is LootItem right && right.IsWeapon) ||
            (LeftHeldItem is LootItem left && left.IsWeapon);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            BeginIdentity();
            if (GetComponent<SeatedPose>() == null)
                gameObject.AddComponent<SeatedPose>();
            _pose = GetComponent<SeatedPose>();
            _leaving = -1;
            _closeAfterEntry = _exitQueued = false;
            _busyUntil = 0;
            _reloadItem = null;
            if (IsServer)
            {
                _reloadStart.Value = -1;
                _engineOn.Value = false;
            }
            _doorUntil = 0;
            _pickupStart = -1;
            _handoffItem = null;
            _placing = null;
            _noRoomUntil = 0;
            _heldLootRef.OnValueChanged += OnHeldChanged;
            _leftHeldLootRef.OnValueChanged += OnHeldChanged;
            _holsteredWeaponRef.OnValueChanged += OnHeldChanged;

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
            BeginLife();
            if (IsOwner && !IsServer)
                RequestVehicleSnapshotServerRpc();

            if (IsServer) VehicleDoorRig.Ensure();

            RefreshCarrySpeed();
        }

        public override void OnNetworkDespawn()
        {
            DestroyCargoPreview();
            ClearCargoLossTracking();
            ResetSight();
            PickupEngineAudio.SetDriver(this, false);
            EndLife();
            ClearDigStroke();
            EndPour();
            _heldLootRef.OnValueChanged -= OnHeldChanged;
            _leftHeldLootRef.OnValueChanged -= OnHeldChanged;
            _holsteredWeaponRef.OnValueChanged -= OnHeldChanged;
            _seatIndex.OnValueChanged -= OnSeatChanged;

            if (IsServer)
            {
                ReleaseOnDespawn();
                PickupVehicle.Current?.ReleaseSender(this);
                VehicleSeatRig.Release(OwnerClientId);
            }

            if (IsOwner)
            {
                SetMapInspection(false);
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
            _ignitionPending = false;
            _ignitionStart = -1;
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

            LootItem right = HeldItem;
            LootItem left = LeftHeldItem;
            LootItem holstered = HolsteredWeapon;
            if (right || left || holstered)
            {
                float weight = (right ? right.Weight : 0f) + (left && left != right ? left.Weight : 0f) +
                    (holstered && holstered != right && holstered != left ? holstered.Weight : 0f);
                float t = Mathf.InverseLerp(1f, 10f, weight);
                playerController.SpeedMultiplier = Mathf.Lerp(1f, 0.55f, t);
            }
            else
            {
                playerController.SpeedMultiplier = 1f;
            }
        }

        void LateUpdate()
        {
            if (!CanResolveItems || IsDead) return;
            LootItem rightItem = RightHeldItem;
            LootItem leftItem = LeftHeldItem;
            LootItem holstered = HolsteredWeapon;
            LootItem loot = IsPlacing && (_placing == rightItem || _placing == leftItem) ? _placing :
                IsGroundPickingUp && _pickupAnimationItem ? _pickupAnimationItem : rightItem ?? leftItem;
            bool carrying = loot && loot.IsHeld.Value && loot.HeldByClientId.Value == OwnerClientId;
            float pickupPhase = !carrying || _pickupStart < 0 ? 1f : Mathf.Clamp01(
                (float)(NetworkManager.ServerTime.Time - _pickupStart) / GroundPickupTime);
            float dropPhase = IsPlacing ? PlacementPhase : -1f;
            if (dropPhase >= 0) pickupPhase = dropPhase;
            UpdateCarryMotion(rightItem, leftItem);
            // The RPC can precede the replicated slot change. Use the explicitly transferred item.
            if (_handoffItem && _pickupAnimationItem && _pickupStart > NetworkManager.ServerTime.Time &&
                _handoffItem.IsHeld.Value && _handoffItem.HeldByClientId.Value == OwnerClientId)
            {
                float pass = Mathf.Clamp01(1f - (float)(_pickupStart - NetworkManager.ServerTime.Time) / HandoffDuration);
                _pickupAnimationItem.PlaceAt(_pickupPosition, _pickupRotation);
                HeirloomGrip.PassToLeft(transform, _handoffItem, pass);
                PoseFingers(_pickupAnimationItem, _handoffItem, _pickupAnimationItem, 0f, -1f, pass);
                return;
            }
            _handoffItem = null;
            PoseFingers(rightItem, leftItem, IsPlacing ? _placing : loot, pickupPhase, dropPhase);
            if (dropPhase >= 0)
            {
                var moving = _placing;
                PosePlacement(dropPhase, carrying && loot == moving);
                PoseOtherHand(moving, rightItem, leftItem);
            }
            else if (carrying)
            {
                float phase = loot.IsShovel ? DigPhase : -1f;
                var pose = pickupPhase < 1f ? GroundPickupPose.Prepare(transform, pickupPhase,
                    _pickupPosition.y - transform.position.y, _cargoReach) : null;
                var arms = GroundPickupPose.CaptureArms(pose);
                bool singleHandWeapon = IsSingleHandWeapon(rightItem);
                if (pickupPhase < 1f)
                    CarryGrip.Apply(transform, loot, phase, 0f, loot == leftItem && loot != rightItem, singleHandWeapon && loot == rightItem);
                else if (rightItem && rightItem == leftItem)
                    CarryGrip.Apply(transform, rightItem, phase, reload: ReloadWeight, reloadPhase: ReloadPhase, lowered: _lowered);
                else
                {
                    if (rightItem)
                        CarryGrip.Apply(transform, rightItem, rightItem == loot ? phase : -1f, 0f, false,
                            singleHandWeapon, ReloadWeight, ReloadPhase, _lowered, _stride, _gait);
                    if (leftItem)
                        CarryGrip.Apply(transform, leftItem, leftItem == loot ? phase : -1f, 0f, true, stride: -_stride, gait: _gait);
                }
                if (loot.fuelCan && IsPouring)
                    PresentPour(loot);
                if (pickupPhase < 1f)
                {
                    GroundPickupPose.Apply(pose, loot, _pickupPosition, _pickupRotation, pickupPhase, arms, null,
                        loot == leftItem && loot != rightItem, singleHandWeapon && loot == rightItem, _cargoReach);
                    if (_cargoReach.Active && pose && loot.OneHanded && loot == rightItem && !leftItem)
                        _cargoReach.Brace(pose.GetBoneTransform(HumanBodyBones.LeftHand), transform, pickupPhase);
                    PoseOtherHand(loot, rightItem, leftItem);
                }
                else if (_pickupStart >= 0)
                {
                    _pickupStart = -1;
                    _pickupAnimationItem = null;
                }
            }
            if (carrying && playerController && pickupPhase >= 1f && !HandsBusy && !IsReloading &&
                !InspectingMap && BandageFocus <= 0f)
            {
                FollowCarriedItem(rightItem, true, rightItem == leftItem);
                if (leftItem != rightItem) FollowCarriedItem(leftItem, false, true);
            }
            FinishWeaponPose(rightItem, leftItem, holstered);
            AnimateThrow();
            PoseAxeRelease();
            PoseRecall();
            PoseBandage(rightItem);
            if (IsOwner && playerController != null)
            {
                playerController.KeepDigViewClear(carrying && loot.IsShovel ? DigPhase : -1f);
                float cameraPhase = IsGroundPickingUp
                    ? (float)(NetworkManager.ServerTime.Time - _pickupStart) / GroundPickupTime : -1f;
                float size = carrying && loot.CarryBox != null
                    ? loot.CarryBox.size.y * loot.transform.lossyScale.y : 0f;
                if (dropPhase >= 0)
                {
                    Vector3 center = _placing && _placing.CarryBox
                        ? _placement.position + _placement.rotation *
                            Vector3.Scale(_placing.CarryBox.center, _placing.transform.lossyScale)
                        : _placement.position;
                    playerController.ApplyGroundPickupCamera(dropPhase, center, _placementSize, dropping: true);
                }
                else
                    playerController.ApplyGroundPickupCamera(cameraPhase, _pickupPosition, size);
            }
        }

        void PoseOtherHand(LootItem moving, LootItem right, LootItem left)
        {
            if (right && right != moving)
                CarryGrip.Apply(transform, right, singleHandWeapon: right.IsWeapon, lowered: _lowered, stride: _stride, gait: _gait);
            if (left && left != right && left != moving)
                CarryGrip.Apply(transform, left, leftHand: true, stride: -_stride, gait: _gait);
        }

        void Update()
        {
            if (!CanResolveItems || TickLife())
            {
                HideCargoPreview();
                ResetSight();
                return;
            }
            if (IsSpawned) UpdateSight();
            if (IsSpawned) TickPour();
            if (IsSpawned && IsServer)
            {
                TickDigStroke();
                TickReload();
                TickIgnition();
            }
            if (IsSpawned && IsServer) CompleteBoarding();
            if (IsSpawned && IsServer && _leaving >= 0 && !InTransit)
                CompleteExit();
            if (!IsOwner || !IsSpawned)
                return;

            AdvancePickupStep();
            if (InspectingMap)
            {
                HideCargoPreview();
                UpdatePrompt();
                var heldMap = RightHeldItem;
                if (!heldMap || !heldMap.TryGetComponent(out RouteMapProp map))
                    SetMapInspection(false);
                else if (Keyboard.current?.eKey.wasPressedThisFrame == true)
                    map.ToggleInspection(this);
                return;
            }
            UpdateLookTarget();
            TickDrive();
            bool exiting = HandleSeatExit();
            UpdatePrompt();

            if (!EquipmentInput() && !exiting && !InTransit && !IsPouring && _leaving < 0 && NetworkManager.ServerTime.Time >= _doorUntil)
                HandleInput();
        }

        // Appended after the existing NetworkVariables to preserve their registration order.
        readonly NetworkVariable<NetworkObjectReference> _leftHeldLootRef = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        readonly NetworkVariable<NetworkObjectReference> _holsteredWeaponRef = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        readonly NetworkVariable<double> _reloadStart = new(-1d);
        readonly NetworkVariable<bool> _engineOn = new(false);
        readonly NetworkVariable<byte> _health = new(MaxHealth);
        readonly NetworkVariable<double> _respawnAt = new(-1);
        readonly NetworkVariable<double> _bandageStart = new(-1);
        readonly NetworkVariable<bool> _sighting = new(false,NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<Unity.Collections.FixedString64Bytes> _crewName = new();

    }
}
