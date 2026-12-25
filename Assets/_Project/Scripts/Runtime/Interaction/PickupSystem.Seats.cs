using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        bool _exitQueued;
        bool _closeAfterEntry;
        double _entryLookUntil;
        internal bool BoardingCameraActive => IsSpawned && NetworkManager.ServerTime.Time < _entryLookUntil;
        internal bool RearViewRequested => IsOwner && IsSpawned && _driving && !InTransit &&
            _leaving < 0 && !BoardingCameraActive && Application.isFocused &&
            Keyboard.current?.vKey.isPressed == true;

        void CompleteBoarding()
        {
            if (!_closeAfterEntry || InTransit) return;
            var door = SeatedDoor();
            if (door && door.Moving) return;
            _closeAfterEntry = false;
            if (_leaving < 0 && door && door.IsOpen)
                UseDoor(door, false, true);
        }

        bool HandleSeatExit()
        {
            if (SeatedIndex < 0 || InTransit || _leaving >= 0 || IsPouring || RearViewRequested)
            {
                _exitQueued = false;
                return false;
            }
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                _exitQueued = _lookingAtExit;
                if (_lookingAtIgnition)
                {
                    ToggleEngineServerRpc();
                    return true;
                }
            }
            if (!_exitQueued) return false;

            // A tap during a door swing should survive until the animation finishes.
            var door = SeatedDoor();
            if (NetworkManager.ServerTime.Time < _doorUntil || (door && door.Moving)) return true;
            _exitQueued = false;
            RequestStandServerRpc();
            return true;
        }

        static VehicleDoor DoorFor(VehicleSeat seat)
        {
            VehicleDoorRig.Ensure();
            VehicleDoor closest = null;
            float best = float.PositiveInfinity;
            if (VehicleDoorRig.Doors == null) return null;
            foreach (var door in VehicleDoorRig.Doors)
            {
                float distance = (door.ClosedCenter - seat.InteractionPoint).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                closest = door;
            }
            return closest;
        }

        [ServerRpc]
        void RequestSitServerRpc(int seatIndex, ServerRpcParams rpcParams = default)
        {
            TrySit(seatIndex, rpcParams.Receive.SenderClientId);
        }

        bool CanOccupy(VehicleSeat seat, LootItem item) =>
            seat && (!item || (HasFreeHand && !seat.IsDriverSeat && (item.OneHanded || item.CanFireOneHanded)));

        void TrySit(int seatIndex, ulong senderId)
        {
            if (InTransit || _leaving >= 0) return;
            VehicleSeatRig.Ensure();
            VehicleSeat[] seats = VehicleSeatRig.Seats;
            if (seats == null || seatIndex < 0 || seatIndex >= seats.Length)
                return;

            if (!NetworkManager.ConnectedClients.TryGetValue(senderId, out var client) || client.PlayerObject == null)
                return;

            if (!CanOccupy(seats[seatIndex], HeldItem) || IsPouring ||
                NetworkManager.ServerTime.Time < _doorUntil) return;

            bool entering = _seatIndex.Value < 0;
            var door = entering ? DoorFor(seats[seatIndex]) : null;
            Vector3 feet = client.PlayerObject.transform.position;
            if (entering ? !CanBoard(seats[seatIndex], door, feet) : !seats[seatIndex].CanSitFrom(feet, true))
                return;
            if (!VehicleSeatRig.TryClaim(seatIndex, senderId))
                return;

            PickupVehicle.Ensure();
            _engineOn.Value = false;
            if (seats[seatIndex].IsDriverSeat)
                PickupVehicle.Current?.AssignDriver(this);
            else if (!entering && seats[SeatedIndex].IsDriverSeat)
                PickupVehicle.Current?.BeginBraking(this);

            double start = NetworkManager.ServerTime.Time;
            if (entering)
            {
                if (door)
                {
                    var approach = new BoardingApproach(seats[seatIndex], door, feet, door.IsOpen);
                    if (door.IsOpen) start += approach.Duration;
                    else
                    {
                        UseDoor(door, true, false, delay: approach.Duration);
                        start = _doorUntil - SeatedPose.EntryDoorOverlap;
                    }
                }
                _busyUntil = start + SeatedPose.EnterTime;
                _closeAfterEntry = true;
            }
            _seatIndex.Value = seatIndex;
            SitClientRpc(seatIndex, entering, start, client.PlayerObject.transform.position, client.PlayerObject.transform.rotation);
        }

        [ClientRpc]
        void SitClientRpc(int seatIndex, bool entering, double start, Vector3 outside, Quaternion facing)
        {
            if (playerController == null)
                return;

            VehicleSeatRig.Ensure();
            VehicleSeat[] seats = VehicleSeatRig.Seats;
            if (seats == null || seatIndex < 0 || seatIndex >= seats.Length)
                return;

            VehicleSeat seat = seats[seatIndex];
            PickupVehicle.Ensure();
            if (seat.IsDriverSeat && !IsOwner)
                PickupVehicle.Current?.YieldToDriver();
            if (entering)
            {
                _busyUntil = start + SeatedPose.EnterTime;
                var entryDoor = DoorFor(seat);
                // Cover the gap before the server announces the actual closing stroke.
                _entryLookUntil = _busyUntil + (entryDoor ? SeatedPose.InsideCloseTime : 0f);
                bool openingForEntry = entryDoor &&
                    System.Math.Abs(_doorUntil - start - SeatedPose.EntryDoorOverlap) < .005d;
                _pose.BeginTransition(seat, false, start, outside, facing, entryDoor: entryDoor,
                    openingForEntry: openingForEntry);
            }
            else _entryLookUntil = 0;
            if (!IsOwner) return;
            bool wasDriving = _driving;
            _exitQueued = false;
            _driving = seat.IsDriverSeat;
            if (_driving)
                PickupVehicle.Current?.SetLocalDriver(true);
            else if (wasDriving)
                PickupVehicle.Current?.SetLocalDriver(false);
            playerController.BeginSeat(seat.SitFeet, seat.SitRotation, seat.SeatCollider, seat.Truck);
        }

        [ServerRpc]
        void RequestStandServerRpc(ServerRpcParams rpcParams = default)
        {
            if (InTransit || _leaving >= 0) return;
            ulong senderId = rpcParams.Receive.SenderClientId;
            int seatIndex = VehicleSeatRig.IndexOf(senderId);
            if (seatIndex < 0)
                return;

            var seat = VehicleSeatRig.Seats[seatIndex];
            var door = DoorFor(seat);
            double start = NetworkManager.ServerTime.Time;
            if (door != null && door.Moving) return;
            if (door != null && !door.IsOpen)
            {
                UseDoor(door, true, true, exiting: true);
                // Start turning as the door clears the outer knee, before the hand releases.
                start = _doorUntil - SeatedPose.ExitOverlap;
            }
            _engineOn.Value = false;
            if (seat.IsDriverSeat) PickupVehicle.Current?.BeginBraking(this);
            _leaving = seatIndex;
            _busyUntil = start + SeatedPose.ExitTime;
            BeginExitClientRpc(seatIndex, start);
        }

        [ClientRpc]
        void BeginExitClientRpc(int index, double start)
        {
            VehicleSeatRig.Ensure();
            var seats = VehicleSeatRig.Seats;
            if (seats == null || index >= seats.Length) return;
            _leaving = index;
            _busyUntil = start + SeatedPose.ExitTime;
            var seat = seats[index];
            _pose.BeginTransition(seat, true, start, seat.ExitFeet, seat.ExitRotation, _doorUntil > start);
            if (IsOwner && _driving)
            {
                PickupVehicle.Current?.SetLocalDriver(false);
                _driving = false;
            }
        }

        [ClientRpc]
        void StandClientRpc(int seatIndex)
        {
            _leaving = -1;
            if (!IsOwner || playerController == null)
                return;

            VehicleSeatRig.Ensure();
            VehicleSeat[] seats = VehicleSeatRig.Seats;
            if (seats == null || seatIndex < 0 || seatIndex >= seats.Length)
            {
                if (_driving)
                    PickupVehicle.Current?.SetLocalDriver(false);
                _driving = false;
                playerController.EndSeat(transform.position, transform.rotation);
                return;
            }

            VehicleSeat seat = seats[seatIndex];
            if (_driving)
                PickupVehicle.Current?.SetLocalDriver(false);
            _driving = false;
            playerController.EndSeat(seat.ExitFeet, seat.ExitRotation);
        }

        void CompleteExit()
        {
            var door = SeatedDoor();
            if (door && door.Moving) return;
            if (door && door.IsOpen)
            {
                // Keep the feet planted and the seat reserved through the closing stroke.
                UseDoor(door, false, false, exiting: true);
                _busyUntil = _doorUntil;
                return;
            }

            int index = _leaving;
            VehicleSeatRig.Release(OwnerClientId);
            _seatIndex.Value = -1;
            _leaving = -1;
            StandClientRpc(index);
        }

    }
}
