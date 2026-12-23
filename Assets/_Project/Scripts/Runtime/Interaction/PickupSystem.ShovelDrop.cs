using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        // Run the pickup motion backwards. At .38 all types have reached the floor.
        const float ReleasePhase = .38f;
        const float PlacementTime = .95f;
        LootItem _placing;
        bool _placingLeft;
        double _placementStart;
        Pose _placement;
        float _placementSize, _noRoomUntil;
        readonly GroundPickupPose.PlacementContacts _contacts = new();
        readonly Collider[] _placementHits = new Collider[16];

        public bool IsPlacing => IsSpawned && _placing;
        float PlacementPhase => 1f - Mathf.Clamp01(
            (float)(NetworkManager.ServerTime.Time - _placementStart) / PlacementTime);

        void StartGroundDrop(LootItem item)
        {
            if (!FindPlacement(item, out Pose target))
            {
                NoRoomClientRpc();
                return;
            }
            double start = NetworkManager.ServerTime.Time;
            SetPlacement(item, start, target);
            BeginPlacementClientRpc(item.NetworkObject, start, target.position, target.rotation);
        }

        [ClientRpc]
        void NoRoomClientRpc()
        {
            if (IsOwner) _noRoomUntil = Time.unscaledTime + 1.25f;
        }

        [ClientRpc]
        void BeginPlacementClientRpc(NetworkObjectReference item, double start, Vector3 position, Quaternion rotation)
        {
            if (!IsServer && item.TryGet(out NetworkObject net) && net.TryGetComponent(out LootItem loot))
                SetPlacement(loot, start, new Pose(position, rotation));
        }

        // Retain the original shovel RPC signature for existing callers.
        [ClientRpc]
        void BeginShovelDropClientRpc(NetworkObjectReference item, double start)
        {
            if (!IsServer && item.TryGet(out NetworkObject net) && net.TryGetComponent(out LootItem shovel)
                && FindPlacement(shovel, out Pose target))
                SetPlacement(shovel, start, target);
        }

        void SetPlacement(LootItem item, double start, Pose target)
        {
            _loadingBed = false;
            _bedReach = default;
            _planting = null;
            _placing = item;
            _placingLeft = item == LeftHeldItem && item != RightHeldItem;
            _placement = target;
            _placementStart = start;
            _placementSize = item.CarryBox.size.y * item.transform.lossyScale.y;
            _contacts.Released = false;
            _contacts.Valid = false;
            _pickupStart = -1;
            _noRoomUntil = 0;
            _busyUntil = start + PlacementTime;
        }

        void PosePlacement(float phase, bool held)
        {
            var item = _placing;
            // Check before bending: the truck or another player can move into the path.
            if (held && (_loadingBed ? !UpdateBedPlacement(item) :
                IsServer && (!RoomToBend(item) || !ClearForPlacement(item, _placement))))
            {
                if (IsServer) AbortPlacement();
                else if (phase <= 0f) _placing = null;
                return;
            }
            var animator = GroundPickupPose.Prepare(transform, phase, _placement.position.y - transform.position.y, _bedReach);
            var arms = GroundPickupPose.CaptureArms(animator);
            if (held)
                CarryGrip.Apply(transform, item, -1f, 0f, _placingLeft);
            else
                _contacts.Released = true;

            if (held || _contacts.Valid)
                GroundPickupPose.Apply(animator, item, _placement.position, _placement.rotation, phase, arms,
                _contacts, _placingLeft, rightOnly: item == RightHeldItem && LeftHeldItem && LeftHeldItem != item, cargo: _bedReach);
            if (_bedReach.Active && animator && item.OneHanded && !_placingLeft && !LeftHeldItem)
                _bedReach.Brace(animator.GetBoneTransform(HumanBodyBones.LeftHand), transform, phase);

            if (IsServer && held && IsServerHolding(item))
            {
                // The animated grip also rotates long tools outside their final footprint.
                if (!_loadingBed && !ItemFits(item, new Pose(item.transform.position, item.transform.rotation), false))
                {
                    CarryGrip.Apply(transform, item, -1f, 0f, _placingLeft);
                    AbortPlacement();
                    return;
                }
                if (phase > ReleasePhase) return;
                if (_planting && !CanPlantAt(item,_placement))
                {
                    AbortPlacement();
                    return;
                }
                item.PlaceAt(_placement.position, _placement.rotation);
                ServerReleaseHeld(item);
                // Reapply the validated bed pose after the generic carrier clearance for long tools.
                if (_loadingBed)
                {
                    item.PlaceAt(_placement.position, _placement.rotation);
                    var body = item.GetComponent<Rigidbody>();
                    if (body && !body.isKinematic && PickupVehicle.Current)
                        body.linearVelocity = PickupVehicle.Current.BedVelocity(body.worldCenterOfMass);
                }
                if (_planting)
                {
                    _planting.Activate(OwnerClientId,_placement);
                    _planting = null;
                }
                if (item.TryGetComponent(out NetworkTransform sync) && sync.CanCommitToTransform)
                    sync.Teleport(item.transform.position, item.transform.rotation, item.transform.localScale);
            }
            if (phase <= 0f) _placing = null;
        }

        void AbortPlacement()
        {
            CancelPlacement();
            CancelPlacementClientRpc();
        }

        [ClientRpc]
        void CancelPlacementClientRpc()
        {
            if (!IsServer) CancelPlacement();
        }

        void CancelPlacement()
        {
            _planting = null;
            _placing = null;
            _busyUntil = 0;
            _noRoomUntil = Time.unscaledTime + 1.25f;
        }

        bool FindPlacement(LootItem item, out Pose pose)
        {
            pose = default;
            var box = item.CarryBox;
            if (!box || !RoomToBend(item)) return false;
            Vector3 scale = item.transform.lossyScale;
            Vector3 half = Vector3.Scale(box.size, scale) * .5f;
            // Keep cans upright and lay long tools across the player's feet.
            Quaternion local = item.IsShovel ? Quaternion.Euler(0, -90, 0)
                : item.IsWeapon ? Quaternion.Euler(0, 90, 90)
                : item.OneHanded ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
            if (item.IsMeleeTool) local = Quaternion.Euler(0,0,-90);
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float bias = item.OneHanded ? (item == LeftHeldItem ? -.12f : .12f) : 0f;
            // Search both sides and beyond a low prop. Try angled long tools in narrow gaps.
            int orientations = item.IsShovel || item.IsWeapon ? 3 : 1;
            for (int turn = 0; turn < orientations; turn++)
            {
                Quaternion facing = Quaternion.Euler(0f, turn == 0 ? 0f : turn == 1 ? 35f : -35f, 0f) * local;
                Vector3 axis = Quaternion.Inverse(facing) * Vector3.forward;
                float depth = Vector3.Dot(half, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)));
                float distance = Mathf.Max(.61f, .43f + depth);
                for (int i = 0; i < 15; i++)
                {
                    float side = (i % 5) switch { 0 => 0f, 1 => .28f, 2 => -.28f, 3 => .54f, _ => -.54f };
                    Vector3 offset = forward * (distance + (i / 5) * .21f) + right * (side + bias);
                    if (offset.sqrMagnitude > 1.10f * 1.10f) continue;
                    Vector3 point = transform.position + offset;
                    if (!FindFloor(item, point, out RaycastHit hit)) continue;
                    Quaternion rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, hit.normal), hit.normal) * facing;
                    float height = Mathf.Abs((local * half).y);
                    Vector3 center = hit.point + hit.normal * (height + .008f);
                    Vector3 pivot = center - rotation * Vector3.Scale(box.center, scale);
                    var candidate = new Pose(pivot, rotation);
                    if (!ClearForPlacement(item, candidate)) continue;
                    pose = candidate;
                    return true;
                }
            }
            return false;
        }

        bool FindFloor(LootItem item, Vector3 point, out RaycastHit floor)
        {
            floor = default;
            float nearest = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(point + Vector3.up * .65f, Vector3.down, 1.05f,
                ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= nearest || hit.collider.transform.IsChildOf(item.transform) ||
                    hit.collider.transform.IsChildOf(transform)) continue;
                nearest = hit.distance;
                floor = hit;
            }
            return floor.collider && !floor.rigidbody && floor.normal.y > .88f
                && !(floor.collider is CharacterController);
        }

        bool RoomToBend(LootItem item)
        {
            return RoomToBend(item, transform.position, transform.rotation);
        }

        bool RoomToBend(LootItem item, Vector3 stance, Quaternion facing)
        {
            // The standing controller doesn't cover the head and shoulders during pickup IK.
            // Keep the low area clear for the floor and small props at the player's feet.
            float halfDrop = playerController ? playerController.StanceDrop * .5f : 0f;
            Vector3 center = stance + facing * new Vector3(0f, 1.08f - halfDrop, .53f);
            return SpaceFree(item, center, new Vector3(.34f, .65f - halfDrop, .51f), facing);
        }

        bool ClearForPlacement(LootItem item, Pose target)
        {
            // Also test across the gap to offset targets, e.g. beyond a low divider.
            Vector3 origin = transform.position + Vector3.up * .75f;
            Vector3 delta = target.position + target.rotation * Vector3.Scale(item.CarryBox.center,
                item.transform.lossyScale) - origin;
            // The hand approaches from above. Low loot between the feet and the
            // landing spot must not block a clear descent onto the far side.
            delta.y = Mathf.Max(delta.y, -.25f);
            if (Physics.Linecast(origin, origin + delta, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(item.transform) && !hit.transform.IsChildOf(transform)) return false;
            // Reserve the approach from above, including the hand. A tiny object may
            // fit below a chassis or shelf even when it cannot be lowered into that gap.
            return ItemFits(item, target, true);
        }

        bool ItemFits(LootItem item, Pose target, bool reserveApproach)
        {
            var box = item.CarryBox;
            Vector3 scale = item.transform.lossyScale;
            Vector3 half = Vector3.Scale(box.size, scale) * .5f;
            Vector3 center = target.position + target.rotation * Vector3.Scale(box.center, scale);
            if (reserveApproach)
            {
                // The axis pointing up varies: cans stand upright, rifles rest on their side.
                Vector3 localUp = Quaternion.Inverse(target.rotation) * Vector3.up;
                Vector3 axis = Mathf.Abs(localUp.x) > .7f ? Vector3.right :
                    Mathf.Abs(localUp.y) > .7f ? Vector3.up : Vector3.forward;
                Vector3 normal = target.rotation * (axis * Mathf.Sign(Vector3.Dot(localUp, axis)));
                float extra = Mathf.Max(0f, .65f - Vector3.Dot(half, axis));
                center += normal * extra;
                half += axis * extra + (Vector3.one - axis) * .035f;
            }
            return SpaceFree(item, center, half, target.rotation);
        }

        bool SpaceFree(LootItem item, Vector3 center, Vector3 half, Quaternion rotation)
        {
            int count = Physics.OverlapBoxNonAlloc(center, half, _placementHits, rotation, ~0,
                QueryTriggerInteraction.Ignore);
            if (count == _placementHits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var obstacle = _placementHits[i].transform;
                if (!obstacle.IsChildOf(item.transform) && !obstacle.IsChildOf(transform)) return false;
            }
            return true;
        }
    }
}
