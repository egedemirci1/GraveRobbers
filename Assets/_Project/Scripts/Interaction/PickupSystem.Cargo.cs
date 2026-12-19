using Unity.Netcode;
using Unity.Netcode.Components;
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
                !_heldLootRef.Value.TryGet(out NetworkObject held) || !held.TryGetComponent(out LootItem loot) ||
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
            // Lay long tools along the truck. Keep the fuel can upright.
            Quaternion local = Quaternion.identity;
            if (!loot.fuelCan && half.y > Mathf.Max(half.x, half.z))
                local = Quaternion.Euler(90, 0, 0);
            else if (half.x > half.z)
                local = Quaternion.Euler(0, 90, 0);
            Vector3 ext = local * half;
            float xLimit = BedSide - Mathf.Abs(ext.x) - .035f;
            float back = BedBack + Mathf.Abs(ext.z) + .035f;
            float front = BedFront - Mathf.Abs(ext.z) - .035f;
            if (xLimit < 0 || front < back) return false;
            Quaternion rotation = truck.rotation * CargoBed.Tilt * local;
            Vector3 pivot = rotation * Vector3.Scale(box.center, scale);
            float height = Mathf.Abs(ext.y) + .02f;
            float best = float.PositiveInfinity;
            Vector3 feet = truck.InverseTransformPoint(transform.position);
            feet.y = aim.y = 0;
            // Prefer the aimed point, then the nearest clear alternative. Actual
            // colliders exclude wheel arches, other players and previous loads.
            for (int i = -1; i < 49; i++)
            {
                Vector3 center = i < 0
                    ? new Vector3(Mathf.Clamp(aim.x, -xLimit, xLimit), 0, Mathf.Clamp(aim.z, back, front))
                    : new Vector3(Mathf.Lerp(-xLimit, xLimit, i % 7 / 6f), 0, Mathf.Lerp(back, front, i / 7 / 6f));
                float score = (aim - center).sqrMagnitude;
                if (score >= best || (feet - center).sqrMagnitude > PickupReach * PickupReach) continue;
                center.y = CargoBed.Height(center.z) + height;
                Vector3 world = truck.TransformPoint(center);
                int count = Physics.OverlapBoxNonAlloc(world, half + Vector3.one * .008f,
                    _cargoHits, rotation, ~0, QueryTriggerInteraction.Ignore);
                bool clear = count < _cargoHits.Length;
                for (int j = 0; j < count && clear; j++)
                    clear = _cargoHits[j].transform.IsChildOf(loot.transform);
                if (!clear) continue;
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
            var loot = _serverHeld;
            if (!truck || !loot || !loot.IsHeld.Value || loot.HeldByClientId.Value != OwnerClientId ||
                !expected.TryGet(out NetworkObject item) || item != loot.NetworkObject ||
                InTransit || SeatedIndex >= 0 || IsPouring || DigPhase is >= 0 and < 1 ||
                NetworkManager.ServerTime.Time < _doorUntil || !NearBed(truck.transform, transform.position) ||
                !(Mathf.Abs(aim.x) <= 1.16f && aim.z >= -3.51f && aim.z <= -1.05f) ||
                !FindBedPose(truck.transform, loot, aim, out Pose pose)) return;

            if (!loot.ServerTryEndHold(OwnerClientId)) return;
            _serverHeld = null;
            _heldLootRef.Value = default;
            _digStart.Value = -1d;
            loot.PlaceAt(pose.position, pose.rotation);
            if (loot.TryGetComponent(out NetworkTransform sync) && sync.CanCommitToTransform)
                sync.Teleport(pose.position, pose.rotation, loot.transform.localScale);
        }
    }
}
