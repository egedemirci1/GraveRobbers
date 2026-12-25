using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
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
        double _driveSampleTime, _nextEngineNoise;
        bool _sendingDrive;
        internal bool EngineRunning => _engineOn.Value;
        double _ignitionStart = -1;
        bool _ignitionPending, _startingEngine;
        internal float IgnitionTime => _ignitionStart < 0 ? -1 : (float)(NetworkManager.ServerTime.Time - _ignitionStart);
        internal bool StartingEngine => _startingEngine;

        [ServerRpc]
        void ToggleEngineServerRpc()
        {
            var seats = VehicleSeatRig.Seats;
            if (InTransit || BoardingCameraActive || _leaving >= 0 || IsPouring || seats == null ||
                SeatedIndex < 0 || SeatedIndex >= seats.Length || !seats[SeatedIndex].IsDriverSeat ||
                VehicleSeatRig.IndexOf(OwnerClientId) != SeatedIndex) return;
            var tank = FuelFiller.Current;
            if (!EngineRunning && tank && tank.Empty) return;
            _ignitionStart = NetworkManager.ServerTime.Time;
            _startingEngine = !EngineRunning;
            _ignitionPending = true;
            _busyUntil = _ignitionStart + VehicleIgnition.Duration;
            TurnKeyClientRpc(_ignitionStart, _startingEngine);
        }

        [ClientRpc]
        void TurnKeyClientRpc(double start, bool starting)
        {
            _ignitionStart = start;
            _startingEngine = starting;
            _busyUntil = start + VehicleIgnition.Duration;
            var truck = PickupVehicle.Current;
            if (truck && truck.TryGetComponent<PickupEngineAudio>(out var audio))
                audio.TurnKey(starting, IgnitionTime);
        }

        void TickIgnition()
        {
            if (!_ignitionPending || IgnitionTime < VehicleIgnition.SwitchTime) return;
            _ignitionPending = false;
            if (_leaving >= 0 || SeatedIndex < 0 || VehicleSeatRig.IndexOf(OwnerClientId) != SeatedIndex) return;
            var tank = FuelFiller.Current;
            _engineOn.Value = _startingEngine && (!tank || !tank.Empty);
        }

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
                if (EngineRunning && metres < 10f) tank.Consume(metres);
            }
            if (tank.Empty && EngineRunning) _engineOn.Value = false;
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
            {
                vehicle.Ignition = EngineRunning;
                // Turning the key locks interactions, but the left hand and pedals remain free.
                bool turningKey = IgnitionTime is >= 0f and < VehicleIgnition.Duration;
                vehicle.SetInput(InTransit && !turningKey ? Vector2.zero : playerController.MoveAxes);
            }

            if (!_driving && !vehicle.HasAuthority)
            {
                if (_sendingDrive)
                {
                    _sendingDrive = false;
                    vehicle.ReadState(out var parked, out var facing, out _, out _, out var angle, out var roll);
                    FinishBrakingServerRpc(parked, facing, angle, roll);
                }
                return;
            }

            _sendingDrive = true;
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
            PublishDrive(position, rotation, steer, spin);
        }

        void PublishDrive(Vector3 position, Quaternion rotation, float steer, float spin)
        {
            var vehicle = PickupVehicle.Current;
            if (!vehicle || !vehicle.AcceptState(this, position, rotation, steer, spin)) return;
            TrackCargoLoss(position, rotation);
            SampleDriveDistance(position);
            double now = NetworkManager.ServerTime.Time;
            if (EngineRunning && now >= _nextEngineNoise)
            {
                _nextEngineNoise = now + 1.4;
                float noiseRange = _driveSpeed > 4f ? 62f : _driveSpeed > .7f ? 42f : 24f;
                World.SeededRoute.Current?.AlertZombies(position,noiseRange);
            }
            if (!IsClient) vehicle.ApplyRemote(position, rotation, steer, spin);
            ApplyVehicleStateClientRpc(position, rotation, steer, spin);
        }

        [ServerRpc]
        void FinishBrakingServerRpc(Vector3 position, Quaternion rotation, float steer, float spin)
        {
            var seats = VehicleSeatRig.Seats;
            if (_leaving < 0 && SeatedIndex >= 0 && seats != null && seats[SeatedIndex].IsDriverSeat) return;
            PublishDrive(position, rotation, steer, spin);
            PickupVehicle.Current?.ReleaseSender(this);
        }

        [ServerRpc]
        void RequestVehicleSnapshotServerRpc()
        {
            PickupVehicle.Ensure();
            VehicleDoorRig.Ensure();
            SendDoorSnapshot(OwnerClientId);
            SendFillerSnapshot(OwnerClientId);
            var vehicle = PickupVehicle.Current;
            if (!vehicle) return;
            vehicle.ReadSnapshot(out Pose pose, out float steer, out float spin);
            VehicleSnapshotClientRpc(pose.position, pose.rotation, steer, spin, new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } }
            });
        }

        [ClientRpc]
        void VehicleSnapshotClientRpc(Vector3 position, Quaternion rotation, float steer, float spin,
            ClientRpcParams target = default)
        {
            PickupVehicle.Ensure();
            var vehicle = PickupVehicle.Current;
            if (!vehicle || vehicle.HasAuthority) return;
            vehicle.ApplyRemote(position, rotation, steer, spin);
            vehicle.SnapToRemote();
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
