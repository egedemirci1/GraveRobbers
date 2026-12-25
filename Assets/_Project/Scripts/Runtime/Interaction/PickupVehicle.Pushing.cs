using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupVehicle
    {
        double _nextParkedPush;
        readonly RaycastHit[] _pushHits = new RaycastHit[16];

        internal bool TryPushParked(World.SeededRoute route, Transform pusher, Vector3 direction, float distance)
        {
            if (!pusher || !route || !route.IsServer || !route.IsSpawned || route.Finished || !_body ||
                _sender || _authority || IsTipped(_body.rotation) ||
                !float.IsFinite(direction.sqrMagnitude) || distance <= 0f) return false;

            double now = route.NetworkManager.ServerTime.Time;
            if (now < _nextParkedPush) return false;
            Quaternion rotation = _body.rotation;
            Vector3 position = _body.position;
            Vector3 local = Quaternion.Inverse(rotation) * (pusher.position - position);
            Vector3 edge = new Vector3(Mathf.Clamp(local.x, -1.22f, 1.22f), local.y,
                Mathf.Clamp(local.z, -3.49f, 2.87f));
            Vector3 inward = edge - local;
            Vector3 push = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            if (local.y < -.8f || local.y > .7f || inward.sqrMagnitude < .001f ||
                inward.sqrMagnitude > .85f*.85f ||
                Vector3.Dot(push, rotation*inward.normalized) < .40f) return false;

            float step = Mathf.Min(distance, .07f);
            Vector3 shell = position + rotation * new Vector3(0f, 1.12f, -.31f);
            int count = Physics.BoxCastNonAlloc(shell, new Vector3(1.22f,.81f,3.16f), push,
                _pushHits, rotation, step + .015f, ~0, QueryTriggerInteraction.Ignore);
            if (count == _pushHits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var hit = _pushHits[i];
                if (hit.rigidbody == _body || hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(pusher) ||
                    hit.collider.GetComponentInParent<World.CemeteryZombie>()) continue;
                if (hit.distance > .001f || Vector3.Dot(hit.normal, push) < -.25f) return false;
            }

            Vector3 next = position + push * step;
            if (!FindPushGround(next, out float ground) || !FindPushGround(position, out float previousGround) ||
                Mathf.Abs(ground - previousGround) > .12f) return false;
            next.y += ground - previousGround;

            _nextParkedPush = now + .11d;
            _remote = _following = false;
            _body.position = next;
            transform.position = next;
            _hasSnapshot = true;
            _acceptedPose = new Pose(next, rotation);
            _acceptedSteer = 0f;
            _spin += Vector3.Dot(next - position, transform.forward) * 125f;
            _acceptedSpin = _spin;
            route.SendParkedTruckPose(next, rotation, _spin);
            return true;
        }

        bool FindPushGround(Vector3 point, out float height)
        {
            height = 0f;
            float nearest = float.PositiveInfinity;
            int count = Physics.RaycastNonAlloc(point + Vector3.up*.35f, Vector3.down, _pushHits,
                1.25f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = _pushHits[i];
                if (hit.rigidbody || hit.transform.IsChildOf(transform) ||
                    hit.collider is CharacterController || hit.collider.GetComponentInParent<World.CemeteryZombie>() ||
                    hit.normal.y < .75f || hit.distance >= nearest) continue;
                nearest = hit.distance;
                height = hit.point.y;
            }
            return !float.IsPositiveInfinity(nearest);
        }
    }
}
