using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        VehicleDoor SeatedDoor()
        {
            int index = SeatedIndex;
            var seats = VehicleSeatRig.Seats;
            if (index < 0 || seats == null || index >= seats.Length || !seats[index]) return null;
            return DoorFor(seats[index]);
        }

        static VehicleSeat SeatForDoor(VehicleDoor door)
        {
            var seats = VehicleSeatRig.Seats;
            if (seats != null)
                foreach (var seat in seats)
                    if (seat && DoorFor(seat) == door) return seat;
            return null;
        }

        static bool CanBoard(VehicleSeat seat, VehicleDoor door, Vector3 feet)
        {
            if (!seat) return false;
            if (!door) return seat.CanSitFrom(feet, false);
            if (door.Moving) return false;

            // Use the doorway, not the cushion or the outer tip of a swinging panel.
            // The exit stance is 1.4 m from the seat and slightly behind it.
            var truck = seat.Truck;
            Vector3 local = truck.InverseTransformPoint(feet);
            if ((door.Left ? -local.x : local.x) < .8f) return false;
            Vector3 delta = local - truck.InverseTransformPoint(door.ClosedCenter);
            return Mathf.Abs(local.y - truck.InverseTransformPoint(seat.SitFeet).y) <= 1.25f
                && delta.x * delta.x + delta.z * delta.z <= 1.55f * 1.55f;
        }

        // Preserve the network entry point. A door now selects its corresponding seat.
        [ServerRpc]
        void RequestToggleDoorServerRpc(int doorIndex, ServerRpcParams rpcParams = default)
        {
            if (InTransit || NetworkManager.ServerTime.Time < _doorUntil) return;
            VehicleDoorRig.Ensure();
            VehicleDoor[] doors = VehicleDoorRig.Doors;
            if (doors == null || doorIndex < 0 || doorIndex >= doors.Length)
                return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            var door = doors[doorIndex];
            if (!door || door.Moving) return;
            if (SeatedIndex >= 0) return;
            var seat = SeatForDoor(door);
            if (seat) TrySit(seat.Index, senderId);
        }

        void UseDoor(VehicleDoor door, bool open, bool inside, bool exiting = false, float delay = 0f)
        {
            double start = NetworkManager.ServerTime.Time + delay;
            float duration = exiting ? (open ? SeatedPose.ExitDoorTime : SeatedPose.CloseTime) :
                open ? SeatedPose.EntryDoorTime : SeatedPose.InsideCloseTime;
            _doorUntil = start + duration;
            VehicleDoorRig.SetOpen(door.Index, open, duration, -delay);
            AnimateDoorClientRpc(door.Index, open, inside, start, duration);
        }

        [ClientRpc]
        void AnimateDoorClientRpc(int index, bool open, bool inside, double start, float duration)
        {
            _doorUntil = start + duration;
            if (inside && !open) _entryLookUntil = _doorUntil;
            if (!inside && !open && _leaving >= 0) _busyUntil = _doorUntil;
            if (!IsServer)
                VehicleDoorRig.SetOpen(index, open, duration, (float)(NetworkManager.ServerTime.Time - start));
            var doors = VehicleDoorRig.Doors;
            if (doors != null && index < doors.Length && HasFreeHand)
                _pose.ReachForDoor(doors[index], inside);
        }

        [ClientRpc]
        void ApplyDoorClientRpc(int doorIndex, bool open, ClientRpcParams clientRpcParams = default)
        {
            VehicleDoorRig.Ensure();
            VehicleDoorRig.SetOpen(doorIndex, open);
        }

        void SendDoorSnapshot(ulong clientId)
        {
            bool[] state = VehicleDoorRig.OpenState;
            if (state == null)
                return;

            var target = new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { clientId }
                }
            };

            for (int i = 0; i < state.Length; i++)
                ApplyDoorClientRpc(i, state[i], target);
        }

    }
}
