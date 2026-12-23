using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal static class EquipmentPose
    {
        internal static void OffHand(LootItem loot, Transform hand, Vector3 axis,float height,Quaternion facing)
        {
            if (!hand) return;
            Vector3 side = facing * Vector3.left;
            Vector3 grip = axis + facing * new Vector3(-.28f,0,.34f);
            grip.y = height-.33f;
            var fingers = facing * Vector3.forward;
            var palm = -side;
            var offset = WeaponGrip.WristOffset(hand,fingers,palm);
            grip += WeaponGrip.ReachCorrection(hand,grip+offset);
            WeaponGrip.FixedWrist(hand,grip+offset,fingers,palm,side);
            var rotation = facing * Quaternion.Euler(35,0,12);
            if (loot.IsWeapon)
            {
                rotation = facing * Quaternion.Euler(25,-8,0) * Quaternion.Euler(loot.carryEuler);
                grip -= rotation * Vector3.Scale(loot.rightPalm,loot.transform.lossyScale);
            }
            loot.PlaceAt(grip,rotation);
        }
    }
}
