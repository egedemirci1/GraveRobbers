using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        // Inner faces of PickupVehicle.BuildChassis in truck coordinates.
        const float BedBack = -3.33f, BedFront = -1.08f, BedSide = 1f;
        readonly Collider[] _cargoHits = new Collider[16];
        bool _lookBed, _bedSpace;
        Vector3 _bedAim;
        Pose _bedPreviewPose;
        Pose _bedLocalPose;
        CargoReach _bedReach;
        bool _loadingBed;

        static bool NearBed(Transform truck, Vector3 feet)
        {
            Vector3 p = truck.InverseTransformPoint(feet);
            float z = Mathf.Clamp(p.z, BedBack, BedFront);
            Vector3 edge = new Vector3(Mathf.Clamp(p.x, -BedSide, BedSide), CargoBed.Height(z), z);
            return p.z <= BedFront + .12f && (p + Vector3.up - edge).sqrMagnitude <= 1.7f * 1.7f;
        }

        void UpdateBedTarget(RaycastHit hit)
        {
            _lookBed = false;
            var vehicle = PickupVehicle.Current;
            if (!vehicle || !rayOrigin || SeatedIndex >= 0 || _lookFiller || _lookDoor || _lookSeat ||
                !(BedPreviewItem is LootItem loot) ||
                !loot.IsHeld.Value || !NearBed(vehicle.transform, transform.position)) return;

            var truck = vehicle.transform;
            Vector3 origin = truck.InverseTransformPoint(rayOrigin.position);
            Vector3 direction = truck.InverseTransformDirection(rayOrigin.forward);
            var bed = new Bounds(new Vector3(0, 1.07f, -2.28f), new Vector3(2.30f, .56f, 2.42f));
            if (!bed.IntersectRay(new Ray(origin, direction), out float distance) || distance > PickupRayRange)
                return;
            if (hit.collider && hit.distance < distance - .025f)
            {
                // A box or can already standing in the bed may extend above the rails.
                var cargo = hit.collider.GetComponentInParent<LootItem>();
                if (!cargo || cargo.IsHeld.Value || !CargoBed.Contains(cargo.CarryBox ? cargo.CarryBox.bounds.center : cargo.transform.position))
                    return;
            }

            // The first ray intersection is usually the rail. Aim beyond it so the
            // load stays visible and reachable from the side used to place it.
            Vector3 entry = origin + direction * distance;
            float depth = direction.y < -.01f
                ? Mathf.Clamp((CargoBed.Height(entry.z) - entry.y) / direction.y, 0, 1.2f) : .8f;
            _bedAim = entry + direction * depth;
            _bedAim.x = Mathf.Clamp(_bedAim.x, -BedSide, BedSide);
            _bedAim.z = Mathf.Clamp(_bedAim.z, BedBack, BedFront);
            _lookBed = true;
            // Preserve the load RPC signature by using the aim vector height for yaw.
            Vector3 facing = Vector3.ProjectOnPlane(truck.InverseTransformDirection(transform.forward), Vector3.up);
            _bedAim.y = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
            _bedSpace = FindBedPose(truck, loot, _bedAim, out _bedPreviewPose);
        }

        bool FindBedPose(Transform truck, LootItem loot, Vector3 aim, out Pose pose)
        {
            pose = default;
            var box = loot.CarryBox;
            if (!box) return false;
            Vector3 scale = loot.transform.lossyScale;
            Vector3 half = Vector3.Scale(box.size, scale) * .5f;
            // Long upright props lie flat. All props follow the player's yaw.
            Quaternion lay = !loot.fuelCan && half.y > Mathf.Max(half.x, half.z)
                ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;
            Quaternion local = Quaternion.Euler(0, aim.y, 0) * lay;
            Vector3 x = local * new Vector3(half.x, 0, 0);
            Vector3 y = local * new Vector3(0, half.y, 0);
            Vector3 z = local * new Vector3(0, 0, half.z);
            float width = Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x);
            float length = Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z);
            float height = Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y);
            Quaternion rotation = truck.rotation * CargoBed.Tilt * local;
            Vector3 center = new Vector3(aim.x, CargoBed.Height(aim.z) + height + .025f, aim.z);
            Vector3 world = truck.TransformPoint(center);
            pose = new Pose(world - rotation * Vector3.Scale(box.center, scale), rotation);
            if (Mathf.Abs(center.x) + width > BedSide - .02f ||
                center.z - length < BedBack + .02f || center.z + length > BedFront - .02f) return false;

            Vector3 span = Vector3.ProjectOnPlane(world - transform.position, truck.up);
            if (span.sqrMagnitude > CargoReach.MaxSpan * CargoReach.MaxSpan) return false;
            var reach = new CargoReach(truck, transform.position, world);
            return (!reach.Active || reach.Reachable) && ClearBedDrop(truck, loot, world, rotation, half);
        }

        [ServerRpc]
        void RequestLoadServerRpc(NetworkObjectReference expected, Vector3 aim)
        {
            var truck = PickupVehicle.Current;
            if (!expected.TryGet(out NetworkObject item) || !item.TryGetComponent(out LootItem loot) ||
                !truck || !IsServerHolding(loot) || !loot.IsHeld.Value || loot.HeldByClientId.Value != OwnerClientId ||
                HandsBusy || DigPhase is >= 0 and < 1 ||
                NetworkManager.ServerTime.Time < _doorUntil || !NearBed(truck.transform, transform.position) ||
                !(Mathf.Abs(aim.x) <= 1.16f && Mathf.Abs(aim.y) <= 180f && aim.z >= -3.51f && aim.z <= -1.05f) ||
                !FindBedPose(truck.transform, loot, aim, out Pose pose)) return;

            double start = NetworkManager.ServerTime.Time;
            var local = new Pose(truck.transform.InverseTransformPoint(pose.position),
                Quaternion.Inverse(truck.transform.rotation) * pose.rotation);
            SetBedPlacement(loot, start, local);
            BeginBedPlacementClientRpc(expected, start, local.position, local.rotation);
        }

        [ClientRpc]
        void BeginBedPlacementClientRpc(NetworkObjectReference item, double start, Vector3 position, Quaternion rotation)
        {
            if (!IsServer && item.TryGet(out NetworkObject net) && net.TryGetComponent(out LootItem loot))
                SetBedPlacement(loot, start, new Pose(position, rotation));
        }

        void SetBedPlacement(LootItem item, double start, Pose local)
        {
            SetPlacement(item, start, new Pose(item.transform.position, item.transform.rotation));
            _bedLocalPose = local;
            _loadingBed = true;
            _bedReach = default;
        }

        bool UpdateBedPlacement(LootItem item)
        {
            if (!PickupVehicle.Current || !item.CarryBox) return false;
            Transform truck = PickupVehicle.Current.transform;
            _placement = new Pose(truck.TransformPoint(_bedLocalPose.position), truck.rotation * _bedLocalPose.rotation);
            Vector3 scale = item.transform.lossyScale;
            Vector3 center = _placement.position + _placement.rotation * Vector3.Scale(item.CarryBox.center, scale);
            _bedReach = new CargoReach(truck, transform.position, center);
            if (!IsServer) return true;
            Vector3 span = Vector3.ProjectOnPlane(center - transform.position, truck.up);
            if (!NearBed(truck, transform.position) || span.sqrMagnitude > CargoReach.MaxSpan * CargoReach.MaxSpan ||
                (_bedReach.Active && !_bedReach.Reachable)) return false;
            return ClearBedDrop(truck, item, center, _placement.rotation, Vector3.Scale(item.CarryBox.size, scale) * .5f);
        }

        bool ClearBedDrop(Transform truck, LootItem loot, Vector3 center, Quaternion rotation, Vector3 half)
        {
            // Keep the vertical descent clear as well as the final footprint.
            var up = Quaternion.Inverse(rotation) * truck.up;
            Vector3 axis = Mathf.Abs(up.x) > .7f ? Vector3.right :
                Mathf.Abs(up.y) > .7f ? Vector3.up : Vector3.forward;
            center += rotation * axis * (.26f * Mathf.Sign(Vector3.Dot(axis, up)));
            int count = Physics.OverlapBoxNonAlloc(center, half + axis * .26f + Vector3.one * .008f,
                _cargoHits, rotation, ~0, QueryTriggerInteraction.Ignore);
            if (count == _cargoHits.Length) return false;
            for (int j = 0; j < count; j++)
                if (!_cargoHits[j].transform.IsChildOf(loot.transform)) return false;
            return true;
        }
    }
}
