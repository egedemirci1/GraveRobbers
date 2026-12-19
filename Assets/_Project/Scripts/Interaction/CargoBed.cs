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

        internal static void AlignFloor(Transform truck)
        {
            var floor = truck.Find("VehicleCollision/BedFloor");
            if (!floor || !floor.TryGetComponent(out BoxCollider box)) return;
            // Both Prototype's authored collider and the generated chassis use this surface.
            float thickness = Height(MidZ) - .33f;
            box.size = new Vector3(box.size.x, thickness, box.size.z);
            floor.localRotation = Tilt;
            floor.localPosition = new Vector3(0, Height(MidZ), MidZ)
                - Tilt * (box.center + Vector3.up * (thickness * .5f));
        }
    }
}
