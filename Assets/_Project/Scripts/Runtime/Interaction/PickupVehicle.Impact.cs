using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupVehicle
    {
        const float MinimumImpactSpeed = 5f;
        float _nextImpactTime;
        float _nextCabinStrike;

        internal void ReactToCabinStrike(Vector3 point, float side)
        {
            if (!_authority || !_body || _body.isKinematic || _released ||
                Time.time < _nextCabinStrike) return;

            _nextCabinStrike = Time.time + .24f;
            float along = Mathf.Clamp(Vector3.Dot(point - _body.worldCenterOfMass, transform.forward), -.8f, .8f);
            Vector3 contact = _body.worldCenterOfMass + transform.up * .55f + transform.forward * along;
            _body.AddForceAtPosition(-transform.right * (side * _body.mass * .085f), contact, ForceMode.Impulse);
        }

        static float ReboundSpeed(float approachSpeed) =>
            Mathf.Clamp((approachSpeed - MinimumImpactSpeed) * .43f, 0f, 7.5f);

        void OnCollisionEnter(Collision collision)
        {
            if (!_authority || !_body || _body.isKinematic || collision.rigidbody ||
                Time.fixedTime < _nextImpactTime) return;

            Vector3 incoming = collision.relativeVelocity;
            float strongest = MinimumImpactSpeed;
            Vector3 surfaceNormal = Vector3.zero;
            Vector3 strike = Vector3.zero;
            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint contact = collision.GetContact(i);
                if (Mathf.Abs(contact.normal.y) > .45f) continue;
                float approach = Mathf.Abs(Vector3.Dot(incoming, contact.normal));
                if (approach <= strongest) continue;
                strongest = approach;
                surfaceNormal = contact.normal;
                strike = contact.point;
            }
            if (surfaceNormal == Vector3.zero) return;

            _nextImpactTime = Time.fixedTime + .24f;
            Vector3 away = Vector3.ProjectOnPlane(surfaceNormal, Vector3.up).normalized;
            float rebound = ReboundSpeed(strongest);
            float addedSpeed = Mathf.Max(0f, rebound - Vector3.Dot(_body.linearVelocity, away));
            _body.linearVelocity += away * addedSpeed;

            // Lift only on hard hits, ramping up with the speed into the obstacle.
            float lift = Mathf.Clamp((strongest - 8f) * .38f, 0f, 4.8f);
            if (lift > 0f)
                _body.linearVelocity += Vector3.up * Mathf.Max(0f, lift - _body.linearVelocity.y);

            // A centered hit rebounds straight. An off-center hit also twists the truck.
            Vector3 lever = Vector3.ClampMagnitude(strike - _body.worldCenterOfMass, 3f);
            Vector3 twist = Vector3.Cross(lever, away) * (rebound * .24f);
            _body.angularVelocity += Vector3.ClampMagnitude(twist, 2.8f);
        }
    }
}
