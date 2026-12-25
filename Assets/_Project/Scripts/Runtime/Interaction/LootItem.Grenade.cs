using System.Collections;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class LootItem
    {
        internal bool IsGrenade { get; private set; }
        bool _smokeGrenade;
        internal bool IsSmokeGrenade => _smokeGrenade;
        internal bool Armed => _armed.Value;

        void IdentifyGrenade()
        {
            _smokeGrenade = name.StartsWith("Weapon_Smoke", System.StringComparison.OrdinalIgnoreCase);
            IsGrenade = _smokeGrenade || name.StartsWith("Weapon_RGD-5", System.StringComparison.OrdinalIgnoreCase);
        }

        internal void LaunchGrenade(Vector3 direction, CharacterController carrier)
        {
            if (!IsServer || !IsGrenade || Armed || IsHeld.Value) return;
            _armed.Value = true;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.linearVelocity = direction * 13f + Vector3.up * 3.2f;
            _body.angularVelocity = transform.right * 11f + Vector3.up * 4f;
            StartCoroutine(Detonate(carrier));
        }

        IEnumerator Detonate(CharacterController carrier)
        {
            double start = NetworkManager.ServerTime.Time;
            if (carrier) Physics.IgnoreCollision(CarryBox, carrier, true);
            while (IsSpawned && NetworkManager.ServerTime.Time < start + .18) yield return null;
            if (carrier) Physics.IgnoreCollision(CarryBox, carrier, false);
            double deadline = start + (_smokeGrenade ? 1.25 : 2.25);
            while (IsSpawned && NetworkManager.ServerTime.Time < deadline) yield return null;
            if (!IsSpawned) yield break;

            Vector3 point = _body.worldCenterOfMass;
            _body.isKinematic = true;
            _body.detectCollisions = false;
            if (!_smokeGrenade)
            {
                var moved = new System.Collections.Generic.HashSet<Rigidbody>();
                foreach (var hit in Physics.OverlapSphere(point, 4f, ~0, QueryTriggerInteraction.Ignore))
                {
                    var body = hit.attachedRigidbody;
                    if (!body || body.isKinematic || !moved.Add(body)) continue;
                    if (Physics.Linecast(point, body.worldCenterOfMass, out var wall, ~0,
                        QueryTriggerInteraction.Ignore) && wall.rigidbody != body) continue;
                    body.AddExplosionForce(9f, point, 4f, .35f, ForceMode.Impulse);
                }
            }
            DetonateClientRpc(point, _smokeGrenade);
            // Allow the reliable event to be queued before despawning this scene object.
            yield return new WaitForSeconds(.15f);
            if (IsSpawned) NetworkObject.Despawn();
        }

        [Unity.Netcode.ClientRpc]
        void DetonateClientRpc(Vector3 point, bool smoke)
        {
            foreach (var renderer in _renderers) if (renderer) renderer.enabled = false;
            if (smoke) RocketExplosion.SmokeScreen(point);
            else RocketExplosion.Play(point, Vector3.up);
        }
    }
}
