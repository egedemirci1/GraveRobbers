using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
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
            if (InTransit || _leaving >= 0) return;
            VehicleSeatRig.Ensure();
            VehicleSeat[] seats = VehicleSeatRig.Seats;
            if (seats == null || seatIndex < 0 || seatIndex >= seats.Length)
                return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            if (!NetworkManager.ConnectedClients.TryGetValue(senderId, out var client) || client.PlayerObject == null)
                return;

            if (!seats[seatIndex].CanSitFrom(client.PlayerObject.transform.position, _seatIndex.Value >= 0))
                return;

            bool entering = _seatIndex.Value < 0;
            if (entering && DoorFor(seats[seatIndex]) is VehicleDoor door && (!door.IsOpen || door.Moving))
                return;
            if (!VehicleSeatRig.TryClaim(seatIndex, senderId))
                return;

            double start = NetworkManager.ServerTime.Time;
            if (entering) _busyUntil = start + SeatedPose.EnterTime;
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
            if (entering)
            {
                _busyUntil = start + SeatedPose.EnterTime;
                _pose.BeginTransition(seat, false, start, IsOwner ? transform.position : outside,
                    IsOwner ? transform.rotation : facing);
            }
            if (!IsOwner) return;
            bool wasDriving = _driving;
            _seatHintUntil = Time.unscaledTime + (entering ? SeatedPose.EnterTime : 0f) + 2f;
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
                UseDoor(door, true, true);
                start = _doorUntil;
            }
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
            _pose.BeginTransition(seat, true, start, seat.ExitFeet, seat.ExitRotation);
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

    }
}
