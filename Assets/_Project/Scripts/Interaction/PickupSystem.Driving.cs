using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        Vector3 _lastFuelPosition;
        bool _trackingFuel;
        double _nextFuelSync;
        int _publishedFuel;
        float _driveSpeed;
        double _driveSampleTime;

        void SampleDriveDistance(Vector3 position)
        {
            var seats = VehicleSeatRig.Seats;
            if (seats == null || SeatedIndex < 0 || SeatedIndex >= seats.Length ||
                !seats[SeatedIndex].IsDriverSeat || VehicleSeatRig.IndexOf(OwnerClientId) != SeatedIndex)
                return;

            var tank = FuelFiller.Current;
            if (!tank) return;
            if (!_trackingFuel)
            {
                _trackingFuel = true;
                _driveSpeed = 0;
                _driveSampleTime = NetworkManager.ServerTime.Time;
                _lastFuelPosition = position;
                _publishedFuel = tank.Millilitres;
                return;
            }

            Vector3 delta = position - _lastFuelPosition;
            // Ignore suspension travel and stationary vibration. Rebase after a teleport.
            float metres = new Vector2(delta.x, delta.z).magnitude;
            double now = NetworkManager.ServerTime.Time;
            _driveSpeed = metres / Mathf.Max(.03f, (float)(now - _driveSampleTime));
            _driveSampleTime = now;
            if (metres >= .015f)
            {
                _lastFuelPosition = position;
                if (metres < 10f) tank.Consume(metres);
            }
            if (_publishedFuel == tank.Millilitres) return;
            if (!tank.Empty && metres >= .015f && now < _nextFuelSync) return;
            _publishedFuel = tank.Millilitres;
            _nextFuelSync = now + .2;
            ApplyFillerClientRpc(tank.Open, tank.Millilitres, false);
        }

        void TickDrive()
        {
            UpdateFuelAlert();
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
            SampleDriveDistance(position);
            if (!IsClient) PickupVehicle.Current?.ApplyRemote(position, rotation, steer, spin);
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
