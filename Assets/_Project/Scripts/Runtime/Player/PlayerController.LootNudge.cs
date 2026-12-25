using GraveRobbers.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        const float LootPushHold = .4f;
        const float LootPushCooldown = .65f;
        bool _canNudgeLoot;
        LootItem _nudgeTarget;
        float _nudgeSince, _lastNudgeContact, _nextNudge;
        double _nextServerNudge;

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!_canNudgeLoot || !IsOwner || !IsSpawned || Mathf.Abs(hit.normal.y) > .45f)
                return;
            var loot = hit.collider.GetComponentInParent<LootItem>();
            Vector3 travel = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up).normalized;
            if (!loot || !loot.IsSpawned || loot.IsHeld.Value || loot.Armed ||
                Vector3.Dot(travel, -hit.normal) < .7f) return;

            float now = Time.time;
            if (loot != _nudgeTarget || now - _lastNudgeContact > .12f)
            {
                _nudgeTarget = loot;
                _nudgeSince = now;
            }
            _lastNudgeContact = now;
            if (now - _nudgeSince < LootPushHold || now < _nextNudge) return;
            _nextNudge = now + LootPushCooldown;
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
                body.linearVelocity.sqrMagnitude > .0256f || CargoBed.Contains(loot.CarryBox.bounds.center))
                return;

            Vector3 playerCenter = transform.TransformPoint(_controller.center);
            Vector3 contact = loot.CarryBox.ClosestPoint(playerCenter);
            if ((contact - playerCenter).sqrMagnitude > 1.1f * 1.1f) return;

            Bounds bounds = loot.CarryBox.bounds;
            Vector3 basePoint = new Vector3(bounds.center.x, bounds.min.y + .02f, bounds.center.z);
            if (!Physics.Raycast(basePoint, Vector3.down, out var ground, .16f, ~0,
                    QueryTriggerInteraction.Ignore) || ground.rigidbody || ground.normal.y < .7f) return;
            if (Physics.Linecast(playerCenter, contact, out var obstruction, ~0, QueryTriggerInteraction.Ignore) &&
                obstruction.collider != loot.CarryBox && !obstruction.transform.IsChildOf(transform)) return;

            Vector3 direction = Vector3.ProjectOnPlane(bounds.center - playerCenter, Vector3.up).normalized;
            body.AddForce(direction * .14f, ForceMode.VelocityChange);
        }
    }
}
