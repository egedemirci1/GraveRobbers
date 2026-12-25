using GraveRobbers.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        const float LootPushCooldown = .22f;
        bool _canNudgeLoot;
        float _nextNudge;
        double _nextServerNudge;

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!_canNudgeLoot || !IsOwner || !IsSpawned || Time.time < _nextNudge)
                return;
            var loot = hit.collider.GetComponentInParent<LootItem>();
            Vector3 travel = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up).normalized;
            if (!loot || !loot.IsSpawned || loot.IsHeld.Value || loot.Armed ||
                Vector3.Dot(travel, -hit.normal) < .1f) return;

            _nextNudge = Time.time + LootPushCooldown;
            RequestLootNudgeServerRpc(loot.NetworkObject);
        }

        [ServerRpc]
        void RequestLootNudgeServerRpc(NetworkObjectReference target)
        {
            double now = NetworkManager.ServerTime.Time;
            if (now < _nextServerNudge || IsSeated || (_pickup && _pickup.IsDead)) return;
            _nextServerNudge = now + LootPushCooldown;
            if (!target.TryGet(out var net) || !net.TryGetComponent(out LootItem loot) ||
                loot.IsHeld.Value || loot.Armed || !loot.CarryBox ||
                !loot.TryGetComponent(out Rigidbody body) || body.isKinematic ||
                body.linearVelocity.sqrMagnitude > .25f || CargoBed.Contains(loot.CarryBox.bounds.center))
                return;

            Vector3 playerCenter = transform.TransformPoint(_controller.center);
            Vector3 contact = loot.CarryBox.ClosestPoint(playerCenter);
            if ((contact - playerCenter).sqrMagnitude > 1.1f * 1.1f) return;

            Bounds bounds = loot.CarryBox.bounds;
            if (Physics.Linecast(playerCenter, contact, out var obstruction, ~0, QueryTriggerInteraction.Ignore) &&
                obstruction.collider != loot.CarryBox && !obstruction.transform.IsChildOf(transform)) return;

            Vector3 direction = Vector3.ProjectOnPlane(bounds.center - playerCenter, Vector3.up).normalized;
            body.AddForce(direction * .24f, ForceMode.VelocityChange);
        }
    }
}
