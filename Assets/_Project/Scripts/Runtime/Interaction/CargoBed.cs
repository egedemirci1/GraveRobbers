using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal static class CargoBed
    {
        // pickup.fbx deck rises from 0.937 m at the cab to 0.961 m at the tail.
        // Allow 5 mm for the stamped ridges and resting contact penetration.
        const float MidZ = -2.28f;
        const float Slope = .0105f;
        internal static float Height(float z) => .955f - Slope * (z - MidZ);
        internal static readonly Quaternion Tilt = Quaternion.Euler(Mathf.Atan(Slope) * Mathf.Rad2Deg, 0, 0);

        internal static bool Contains(Vector3 point)
        {
            var vehicle = PickupVehicle.Current;
            if (!vehicle) return false;
            Vector3 local = vehicle.transform.InverseTransformPoint(point);
            float height = local.y - Height(local.z);
            return Mathf.Abs(local.x) <= 1.02f && local.z >= -3.35f && local.z <= -1.06f
                && height >= -.03f && height <= 1.05f;
        }

        internal static bool IsRail(Collider obstacle)
        {
            var truck = PickupVehicle.Current;
            return truck && (obstacle.name == "BedRail" || obstacle.name == "Tailgate")
                && obstacle.transform.IsChildOf(truck.transform);
        }

        internal static PhysicsMaterial ConfigureSurface(Transform truck)
        {
            Transform root = truck.Find("VehicleCollision");
            if (!root) return null;
            var surface = new PhysicsMaterial("Pickup bed")
            {
                staticFriction = .44f,
                dynamicFriction = .32f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounciness = 0f,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            foreach (var box in root.GetComponentsInChildren<BoxCollider>(true))
                if (box.name is "BedFloor" or "WheelArch" or "BedRail" or "Tailgate")
                    box.sharedMaterial = surface;
            return surface;
        }

        internal static void AlignFloor(Transform truck)
        {
            var floor = truck.Find("VehicleCollision/BedFloor");
            if (!floor || !floor.TryGetComponent(out BoxCollider box)) return;
            // Both Gameplay's authored collider and the generated chassis use this surface.
            float thickness = Height(MidZ) - .33f;
            box.size = new Vector3(box.size.x, thickness, box.size.z);
            floor.localRotation = Tilt;
            floor.localPosition = new Vector3(0, Height(MidZ), MidZ)
                - Tilt * (box.center + Vector3.up * (thickness * .5f));
        }
    }
}
