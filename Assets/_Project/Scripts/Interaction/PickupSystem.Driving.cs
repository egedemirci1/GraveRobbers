using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        void TickDrive()
        {
            PickupVehicle vehicle = PickupVehicle.Current;
            if (vehicle == null || playerController == null)
                return;

            if (_driving)
                vehicle.SetInput(InTransit ? Vector2.zero : playerController.MoveAxes);

            if (!_driving && !vehicle.HasAuthority)
                return;

            _driveSend += Time.deltaTime;
            if (_driveSend < 0.05f)
                return;

            _driveSend = 0f;
            vehicle.ReadState(out Vector3 position, out Quaternion rotation, out _, out _, out float steer, out float spin);
            SubmitVehicleStateServerRpc(position, rotation, steer, spin);
        }

        [ServerRpc]
        void SubmitVehicleStateServerRpc(Vector3 position, Quaternion rotation, float steer, float spin)
        {
            ApplyVehicleStateClientRpc(position, rotation, steer, spin);
        }

        [ClientRpc]
        void ApplyVehicleStateClientRpc(Vector3 position, Quaternion rotation, float steer, float spin)
        {
            if (IsOwner)
                return;

            PickupVehicle.Ensure();
            PickupVehicle.Current?.ApplyRemote(position, rotation, steer, spin);
        }

    }
}
