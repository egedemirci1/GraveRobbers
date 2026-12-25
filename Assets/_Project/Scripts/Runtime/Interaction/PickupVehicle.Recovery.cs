using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupVehicle
    {
        float _tippedTime, _releaseTime;

        bool CanPark(float speed) => speed < .4f && _body.angularVelocity.magnitude < .35f &&
            (!IsTipped(_body.rotation) || Time.fixedTime - _releaseTime >= 3.6f);

        static bool IsTipped(Quaternion rotation) => (rotation * Vector3.up).y < .42262f; // 65 degrees

        // Only the current physics authority runs this. The regular drive snapshot
        // carries the corrected pose to the server, observers and late joiners.
        bool TryRecoverRollover()
        {
            if (!IsTipped(_body.rotation) || _body.linearVelocity.sqrMagnitude > .16f ||
                _body.angularVelocity.sqrMagnitude > .1225f)
            {
                _tippedTime = 0f;
                return false;
            }
            _tippedTime += Time.fixedDeltaTime;
            if (_tippedTime < 3f) return false;
            _tippedTime = 2.5f; // Retry blocked locations at most twice per second.

            Vector3 forward = Vector3.ProjectOnPlane(_body.rotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < .01f)
                forward = Vector3.Cross(_body.rotation * Vector3.right, Vector3.up);
            Quaternion yaw = Quaternion.LookRotation(forward);
            Vector3 center = _body.position;
            // Try the current footprint first, then the adjacent lanes.
            for (int i = 0; i < 5; i++)
            {
                float offset = i == 0 ? 0 : i == 1 ? 1.5f : i == 2 ? -1.5f : i == 3 ? 3f : -3f;
                if (!TryLanding(center + yaw * Vector3.right * offset, yaw, out Pose pose)) continue;
                _body.linearVelocity = _body.angularVelocity = Vector3.zero;
                _body.position = pose.position;
                _body.rotation = pose.rotation;
                _input = Vector2.zero;
                _steer = _tippedTime = 0f;
                foreach (var wheel in _wheels)
                {
                    wheel.Collider.motorTorque = 0;
                    wheel.Collider.steerAngle = 0;
                }
                _body.WakeUp();
                return true;
            }
            return false;
        }

        bool TryLanding(Vector3 origin, Quaternion yaw, out Pose pose)
        {
            pose = default;
            if (!Support(origin, out RaycastHit ground)) return false;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, ground.normal) * yaw;
            Vector3 position = ground.point + ground.normal * .12f;
            // Reject cliff edges and uneven ground under the tyres.
            foreach (var wheel in _wheels)
            {
                Vector3 hub = Vector3.Scale(wheel.Collider.transform.localPosition, transform.lossyScale);
                hub.y = 0;
                Vector3 contact = ground.point + rotation * hub;
                if (!Support(contact, out var floor) || Mathf.Abs(floor.point.y - contact.y) > .16f)
                    return false;
            }
            // Include bumpers, rails and roof. Never land on a player or loose load.
            Vector3 box = position + rotation * new Vector3(0, 1.06f, -.32f);
            foreach (var hit in Physics.OverlapBox(box, new Vector3(1.27f, 1f, 3.24f),
                         rotation, ~0, QueryTriggerInteraction.Ignore))
                if (hit.attachedRigidbody != _body && !hit.transform.IsChildOf(transform))
                    return false;
            pose = new Pose(position, rotation);
            return true;
        }

        bool Support(Vector3 point, out RaycastHit ground)
        {
            ground = default;
            float nearest = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(point + Vector3.up * 1.5f, Vector3.down,
                         5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody || hit.collider is CharacterController || hit.distance >= nearest) continue;
                ground = hit;
                nearest = hit.distance;
            }
            return ground.normal.y > .85f;
        }
    }
}
