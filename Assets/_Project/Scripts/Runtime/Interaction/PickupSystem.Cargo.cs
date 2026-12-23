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
            if (!vehicle || !rayOrigin || SeatedIndex >= 0 || _lookFiller || _lookDoor || _lookSeat || _lookTarget ||
                !(DropItem is LootItem loot) ||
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
                if (!cargo || cargo.IsHeld.Value || !bed.Contains(truck.InverseTransformPoint(cargo.transform.position)))
                    return;
            }

            // The first ray intersection is usually the rail. Aim beyond it so the
            // load stays visible and reachable from the side used to place it.
            Vector3 entry = origin + direction * distance;
            float depth = direction.y < -.01f
                ? Mathf.Clamp((CargoBed.Height(entry.z) - entry.y) / direction.y, 0, 1.2f) : .8f;
            _bedAim = entry + direction * depth;
            _bedAim.x = Mathf.Clamp(_bedAim.x, -.42f, .42f);
            _bedAim.z = Mathf.Clamp(_bedAim.z, BedBack + .65f, BedFront - .35f);
            _lookBed = true;
            _bedSpace = FindBedPose(truck, loot, _bedAim, out _);
        }

        bool FindBedPose(Transform truck, LootItem loot, Vector3 aim, out Pose pose)
        {
            pose = default;
            var box = loot.CarryBox;
            if (!box) return false;
            Vector3 scale = loot.transform.lossyScale;
            Vector3 half = Vector3.Scale(box.size, scale) * .5f;
            Vector3 feet = truck.InverseTransformPoint(transform.position);
            // Lay long tools along the truck. Keep the fuel can upright.
            Quaternion local = Quaternion.identity;
            if (!loot.fuelCan && half.y > Mathf.Max(half.x, half.z))
                local = Quaternion.Euler(90, 0, 0);
            else if (half.x > half.z)
                local = Quaternion.Euler(0, 90, 0);
            // Keep the shaft parallel to the edge the player is reaching over.
            if (loot.IsShovel && feet.z < -3.49f && Mathf.Abs(feet.x) < 1.16f)
                local = Quaternion.Euler(0, 90, 0) * local;
            Vector3 ext = local * half;
            float xLimit = BedSide - Mathf.Abs(ext.x) - .035f;
            float back = BedBack + Mathf.Abs(ext.z) + .035f;
            float front = BedFront - Mathf.Abs(ext.z) - .035f;
            if (xLimit < 0 || front < back) return false;
            Quaternion rotation = truck.rotation * CargoBed.Tilt * local;
            Vector3 pivot = rotation * Vector3.Scale(box.center, scale);
            float height = Mathf.Abs(ext.y) + .02f;
            float best = float.PositiveInfinity;
            feet.y = aim.y = 0;
            // Prefer the aimed point, then the nearest clear alternative. Actual
            // colliders exclude wheel arches, other players and previous loads.
            for (int i = -1; i < 49; i++)
            {
                Vector3 center = i < 0
                    ? new Vector3(Mathf.Clamp(aim.x, -xLimit, xLimit), 0, Mathf.Clamp(aim.z, back, front))
                    : new Vector3(Mathf.Lerp(-xLimit, xLimit, i % 7 / 6f), 0, Mathf.Lerp(back, front, i / 7 / 6f));
                float score = (aim - center).sqrMagnitude;
                if (score >= best || (feet - center).sqrMagnitude > CargoReach.MaxSpan * CargoReach.MaxSpan) continue;
                center.y = CargoBed.Height(center.z) + height;
                Vector3 world = truck.TransformPoint(center);
                var reach = new CargoReach(truck, transform.position, world);
                if ((reach.Active && !reach.Reachable) || !ClearBedDrop(truck, loot, world, rotation, half)) continue;
                pose = new Pose(world - pivot, rotation);
                best = score;
                if (i < 0) return true;
            }
            return best < float.PositiveInfinity;
        }

        [ServerRpc]
        void RequestLoadServerRpc(NetworkObjectReference expected, Vector3 aim)
        {
            var truck = PickupVehicle.Current;
            if (!expected.TryGet(out NetworkObject item) || !item.TryGetComponent(out LootItem loot) ||
                !truck || !IsServerHolding(loot) || !loot.IsHeld.Value || loot.HeldByClientId.Value != OwnerClientId ||
                InTransit || SeatedIndex >= 0 || IsPouring || DigPhase is >= 0 and < 1 ||
                NetworkManager.ServerTime.Time < _doorUntil || !NearBed(truck.transform, transform.position) ||
                !(Mathf.Abs(aim.x) <= 1.16f && aim.z >= -3.51f && aim.z <= -1.05f) ||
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
