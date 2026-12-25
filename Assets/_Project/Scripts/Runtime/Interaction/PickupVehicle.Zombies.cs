using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupVehicle
    {
        double _lastContactTime = -1;
        Collider[] _truckSolids;

        internal void IgnoreZombie(CapsuleCollider zombie)
        {
            _truckSolids ??= GetComponentsInChildren<Collider>(true);
            foreach (var part in _truckSolids)
                if (part && part.enabled && !part.isTrigger && part.attachedRigidbody == _body)
                    Physics.IgnoreCollision(zombie, part);
        }

        // Evaluate only accepted driver snapshots, never the smoothed observer transform.
        void CheckZombieContacts(Vector3 position, Quaternion rotation, double now)
        {
            double elapsed = now - _lastContactTime;
            bool first = _lastContactTime < 0;
            _lastContactTime = now;
            var route = World.SeededRoute.Current;
            if (!route || !route.IsServer || first || elapsed > .25 ||
                IsTipped(rotation) || IsTipped(_acceptedPose.rotation)) return;
            Vector3 delta = position - _acceptedPose.position;
            float seconds = Mathf.Max(.05f, (float)elapsed);
            if (delta.sqrMagnitude > 55f * 55f * seconds * seconds) return;
            foreach (var zombie in route.ActiveZombies)
                if (zombie && zombie.isActiveAndEnabled)
                    zombie.TruckContact(_acceptedPose, new Pose(position,rotation), delta / seconds, now);
        }
    }
}
