using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        void UpdateLookTarget()
        {
            VehicleDoorRig.Ensure();
            VehicleSeatRig.Ensure();
            PickupVehicle.Ensure();
            LootItem nextLoot = null;
            VehicleDoor nextDoor = null;
            VehicleSeat nextSeat = null;
            RaycastHit hit = default;
            bool didHit = false;

            if (rayOrigin != null)
            {
                float range = Mathf.Max(PickupRayRange, Mathf.Max(doorRange, seatRange));
                RaycastHit[] hits = Physics.RaycastAll(rayOrigin.position, rayOrigin.forward, range, ~0, QueryTriggerInteraction.Ignore);
                float nearest = float.MaxValue;
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].collider.transform.IsChildOf(transform))
                        continue;
                    if (hits[i].collider.name == "Chassis")
                        continue;
                    if (hits[i].distance >= nearest)
                        continue;

                    nearest = hits[i].distance;
                    hit = hits[i];
                    didHit = true;
                }
            }

            if (didHit)
            {
                VehicleDoor door = hit.collider.GetComponentInParent<VehicleDoor>();
                if (door != null && hit.distance <= doorRange)
                    nextDoor = door;

                if (nextDoor == null)
                {
                    VehicleSeat seat = hit.collider.GetComponentInParent<VehicleSeat>();
                    if (seat != null && hit.distance <= seatRange &&
                        seat.CanSitFrom(transform.position, playerController != null && playerController.IsSeated))
                        nextSeat = seat;
                    if (nextSeat != null && playerController != null && playerController.IsSeated &&
                        Vector3.Distance(transform.position, nextSeat.SitFeet) < 0.75f)
                        nextSeat = null;
                }

                if (nextDoor == null && nextSeat == null && !IsHolding && hit.distance <= PickupRayRange && ((lootMask.value & (1 << hit.collider.gameObject.layer)) != 0))
                {
                    nextLoot = hit.collider.GetComponentInParent<LootItem>();
                    if (nextLoot != null && (nextLoot.IsHeld.Value || !IsWithinReach(nextLoot)))
                        nextLoot = null;
                }
            }

            if (_lookTarget != nextLoot)
            {
                if (_lookTarget != null)
                    _lookTarget.SetHighlight(false);

                _lookTarget = nextLoot;
                if (_lookTarget != null)
                    _lookTarget.SetHighlight(true);
            }

            bool reachable = nextDoor != null && nextDoor.CanReach(transform.position, transform.rotation,
                playerController != null && playerController.IsSeated);
            bool aimed = reachable || nextSeat != null || nextLoot != null;
            if (_lookDoor != nextDoor || _doorReachable != reachable || _lookSeat != nextSeat || _crosshairOnLoot != aimed)
            {
                _lookDoor = nextDoor;
                _doorReachable = reachable;
                _lookSeat = nextSeat;
                if (_hudRoot == null)
                    EnsureHud();
                SetCrosshairLoot(aimed);
            }
            else
            {
                _lookDoor = nextDoor;
                _lookSeat = nextSeat;
            }
        }

    }
}
