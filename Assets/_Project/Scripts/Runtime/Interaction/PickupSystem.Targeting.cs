using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        bool _nearGround;
        bool _lookingAtExit;
        bool _lookingAtIgnition;
        bool _cargoBlocked;

        void UpdateLookTarget()
        {
            VehicleDoorRig.Ensure();
            VehicleSeatRig.Ensure();
            PickupVehicle.Ensure();
            LootItem nextLoot = null;
            _cargoBlocked = false;
            VehicleDoor nextDoor = null;
            VehicleSeat nextSeat = null;
            RaycastHit hit = default;
            bool didHit = false;

            if (rayOrigin != null)
            {
                float range = Mathf.Max(PickupRayRange, Mathf.Max(doorRange, seatRange));
                // The occupied seat's box can cover the inside door handle from the driver's eye.
                var seats = VehicleSeatRig.Seats;
                var ownSeat = seats != null && (uint)SeatedIndex < seats.Length ? seats[SeatedIndex] : null;
                RaycastHit[] hits = Physics.RaycastAll(rayOrigin.position, rayOrigin.forward, range, ~0, QueryTriggerInteraction.Ignore);
                float nearest = float.MaxValue;
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].collider.transform.IsChildOf(transform))
                        continue;
                    if (hits[i].collider.name == "Chassis" || (ownSeat && hits[i].collider == ownSeat.SeatCollider))
                        continue;
                    if (hits[i].distance >= nearest)
                        continue;

                    nearest = hits[i].distance;
                    hit = hits[i];
                    didHit = true;
                }
                if (didHit && SeatedIndex < 0 && CargoBed.IsRail(hit.collider))
                {
                    float best = PickupRayRange;
                    foreach (var candidate in hits)
                    {
                        if (candidate.distance <= nearest || candidate.distance > best ||
                            !CargoBed.Contains(candidate.point) ||
                            !candidate.collider.GetComponentInParent<LootItem>()) continue;
                        hit = candidate;
                        best = candidate.distance;
                    }
                }
            }

            ObserveMember(didHit && hit.distance<3.5f && SeatedIndex<0 ?
                hit.collider.GetComponentInParent<PickupSystem>() : null);
            _yardChest = didHit && SeatedIndex < 0 ? hit.collider.GetComponentInParent<YardChest>() : null;
            _lookTrader = didHit && SeatedIndex < 0 ? hit.collider.GetComponentInParent<TraderTerminal>() : null;
            _lookGrave = didHit && SeatedIndex < 0 && hit.normal.y > .7f
                ? hit.collider.GetComponent<GraveRobbers.World.DigSite>() : null;
            // Keep free shovel strokes outside the playable grave.
            _nearGround = didHit && !hit.rigidbody && hit.normal.y >= .7f &&
                Mathf.Abs(hit.point.y - transform.position.y) <= .35f &&
                (hit.point - transform.position).sqrMagnitude <= PickupReach * PickupReach;
            UpdateFillerTarget(didHit ? hit : default);
            if (didHit && _lookFiller == null)
            {
                VehicleDoor door = hit.collider.GetComponentInParent<VehicleDoor>();
                if (door != null && hit.distance <= doorRange)
                    nextDoor = door;

                if (nextDoor == null)
                {
                    VehicleSeat seat = hit.collider.GetComponentInParent<VehicleSeat>();
                    if (seat != null && hit.distance <= seatRange &&
                        (SeatedIndex >= 0 ? seat.CanSitFrom(transform.position, true) :
                            CanBoard(seat, DoorFor(seat), transform.position)))
                        nextSeat = seat;
                    if (nextSeat != null && playerController != null && playerController.IsSeated &&
                        Vector3.Distance(transform.position, nextSeat.SitFeet) < 0.75f)
                        nextSeat = null;
                }

                if (nextDoor == null && nextSeat == null && SeatedIndex < 0 && hit.distance <= PickupRayRange && ((lootMask.value & (1 << hit.collider.gameObject.layer)) != 0))
                {
                    nextLoot = hit.collider.GetComponentInParent<LootItem>();
                    if (nextLoot && !CanPickupItem(nextLoot)) nextLoot = null;
                    if (nextLoot && !IsWithinReach(nextLoot))
                    {
                        _cargoBlocked = CargoBed.Contains(hit.point);
                        nextLoot = null;
                    }
                }
            }

            if (_lookTarget != nextLoot)
            {
                if (_lookTarget != null)
                    HighlightTarget(_lookTarget, false);

                _lookTarget = nextLoot;
                if (_lookTarget != null)
                    HighlightTarget(_lookTarget, true);
            }

            _lookingAtExit = SeatedIndex >= 0 && nextDoor && nextDoor == SeatedDoor();
            _lookingAtIgnition = _driving && !_lookingAtExit && !BoardingCameraActive && !InTransit && !IsPouring &&
                _leaving < 0 && rayOrigin && PickupVehicle.Current &&
                PickupVehicle.Current.TryGetComponent<VehicleIgnition>(out var ignition) &&
                ignition.Targeted(rayOrigin, didHit ? hit.distance : float.MaxValue);
            if (SeatedIndex >= 0) nextDoor = null;
            var entrySeat = nextDoor ? SeatForDoor(nextDoor) : null;
            bool reachable = CanBoard(entrySeat, nextDoor, transform.position);
            _lookDoor = nextDoor;
            _doorReachable = reachable;
            _lookSeat = nextSeat;
            UpdateBedTarget(hit);
            if (_lookBed) _cargoBlocked = false;
            UpdateCargoPreview();
        }

        static void HighlightTarget(LootItem item, bool active)
        {
            if (item.IsMeleeTool) return;
            if (item.TryGetComponent(out Heirloom collectible)) collectible.Highlight(active);
            else item.SetHighlight(active);
        }

    }
}
