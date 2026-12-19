using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        [ServerRpc]
        void RequestToggleDoorServerRpc(int doorIndex, ServerRpcParams rpcParams = default)
        {
            if (InTransit || NetworkManager.ServerTime.Time < _doorUntil) return;
            VehicleDoorRig.Ensure();
            VehicleDoor[] doors = VehicleDoorRig.Doors;
            if (doors == null || doorIndex < 0 || doorIndex >= doors.Length)
                return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            if (!NetworkManager.ConnectedClients.TryGetValue(senderId, out var client) || client.PlayerObject == null)
                return;

            var door = doors[doorIndex];
            var player = client.PlayerObject.transform;
            bool seated = _seatIndex.Value >= 0;
            if (!door.CanReach(player.position, player.rotation, seated)) return;
            if (door.Moving) return;
            bool inside = _seatIndex.Value >= 0;
            if (inside && DoorFor(VehicleSeatRig.Seats[_seatIndex.Value]) != door) return;
            UseDoor(door, !door.IsOpen, inside);
        }

        void UseDoor(VehicleDoor door, bool open, bool inside)
        {
            double start = NetworkManager.ServerTime.Time;
            float duration = inside ? (open ? .35f : .4f) : (open ? .5f : .4f);
            _doorUntil = start + duration;
            VehicleDoorRig.SetOpen(door.Index, open, duration);
            AnimateDoorClientRpc(door.Index, open, inside, start, duration);
        }

        [ClientRpc]
        void AnimateDoorClientRpc(int index, bool open, bool inside, double start, float duration)
        {
            _doorUntil = start + duration;
            if (!IsServer)
                VehicleDoorRig.SetOpen(index, open, duration, Mathf.Max(0, (float)(NetworkManager.ServerTime.Time - start)));
            var doors = VehicleDoorRig.Doors;
            if (doors != null && index < doors.Length && !IsHolding)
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
