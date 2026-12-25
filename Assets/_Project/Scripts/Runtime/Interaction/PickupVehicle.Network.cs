using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupVehicle
    {
        // The last driver may finish braking until the server grants a new driver.
        PickupSystem _sender;
        double _brakeUntil;
        bool _hasSnapshot;
        Pose _acceptedPose;
        float _acceptedSteer, _acceptedSpin;
        PhysicsMaterial _bedSurface;
        Vector3 _filteredPosition;
        Quaternion _filteredRotation;
        bool _following;

        // The driver sends poses at 20 Hz. Give PhysX a continuous moving floor
        // between samples so the server's loose loads receive contact friction.
        void FollowRemoteBody()
        {
            if (!_following)
            {
                _filteredPosition = _body.position;
                _filteredRotation = _body.rotation;
                _following = true;
            }
            float blend = 1f - Mathf.Exp(-22f * Time.fixedDeltaTime);
            _filteredPosition = Vector3.Lerp(_filteredPosition, _remotePos, blend);
            _filteredRotation = Quaternion.Slerp(_filteredRotation, _remoteRot, blend);
            _body.MovePosition(Vector3.Lerp(_body.position, _filteredPosition, blend));
            _body.MoveRotation(Quaternion.Slerp(_body.rotation, _filteredRotation, blend));
        }

        internal Vector3 BedVelocity(Vector3 point) =>
            _body && (_authority || _remote) ? _body.GetPointVelocity(point) : Vector3.zero;

        internal void AssignDriver(PickupSystem driver)
        {
            _lastContactTime = -1;
            _sender = driver;
            _brakeUntil = 0;
        }

        internal void BeginBraking(PickupSystem driver)
        {
            if (_sender == driver)
                _brakeUntil = driver.NetworkManager.ServerTime.Time + 4;
        }

        internal void ReleaseSender(PickupSystem driver)
        {
            if (_sender == driver) _sender = null;
        }

        internal bool AcceptState(PickupSystem sender, Vector3 position, Quaternion rotation,
            float steer, float spin)
        {
            if (_sender != sender || !float.IsFinite(position.sqrMagnitude) ||
                !float.IsFinite(steer) || !float.IsFinite(spin) ||
                !(Quaternion.Dot(rotation, rotation) is > .99f and < 1.01f)) return false;
            var seats = VehicleSeatRig.Seats;
            int seat = sender.SeatedIndex;
            bool driving = seat >= 0 && seats != null && seat < seats.Length && seats[seat].IsDriverSeat
                && VehicleSeatRig.IndexOf(sender.OwnerClientId) == seat;
            if (!driving && sender.NetworkManager.ServerTime.Time >= _brakeUntil) return false;
            CheckZombieContacts(position, rotation.normalized, sender.NetworkManager.ServerTime.Time);
            _hasSnapshot = true;
            _acceptedPose = new Pose(position, rotation.normalized);
            _acceptedSteer = steer;
            _acceptedSpin = spin;
            return true;
        }

        internal void ReadSnapshot(out Pose pose, out float steer, out float spin)
        {
            pose = _hasSnapshot ? _acceptedPose : new Pose(transform.position, transform.rotation);
            steer = _hasSnapshot ? _acceptedSteer : _steer;
            spin = _hasSnapshot ? _acceptedSpin : _spin;
        }

        internal void YieldToDriver()
        {
            if (!_authority) return;
            _authority = _released = false;
            _input = Vector2.zero;
            _body.isKinematic = true;
            SetWheelsEnabled(false);
        }

        internal void SnapToRemote()
        {
            if (!_remote || _authority) return;
            _following = false;
            _body.position = _remotePos;
            _body.rotation = _remoteRot;
            transform.SetPositionAndRotation(_remotePos, _remoteRot);
        }
    }
}
