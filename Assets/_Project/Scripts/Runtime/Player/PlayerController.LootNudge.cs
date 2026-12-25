using GraveRobbers.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        const float LootPushInterval = .12f;
        readonly Collider[] _nearbyLoot = new Collider[16];
        float _nextLootProbe;
        double _nextLootPush;

        void PushLootAhead(Vector3 step)
        {
            Vector3 planar = Vector3.ProjectOnPlane(step, Vector3.up);
            if (planar.sqrMagnitude < .000001f || Time.time < _nextLootProbe) return;
            _nextLootProbe = Time.time + LootPushInterval;

            Vector3 direction = planar.normalized;
            Vector3 center = transform.TransformPoint(_controller.center);
            float radius = _controller.radius;
            float halfShaft = Mathf.Max(0f, _controller.height * .5f - radius);
            Vector3 ahead = center + direction * Mathf.Min(planar.magnitude + .08f, .23f);
            int count = Physics.OverlapCapsuleNonAlloc(ahead - Vector3.up * (halfShaft + .10f),
                ahead + Vector3.up * halfShaft, radius, _nearbyLoot, ~0, QueryTriggerInteraction.Ignore);

            bool besideTruck = false;
            LootItem closest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider candidate = _nearbyLoot[i];
                if (candidate.GetComponentInParent<PickupVehicle>())
                    besideTruck = true;
                var loot = candidate.GetComponentInParent<LootItem>();
                if (!loot || !loot.IsSpawned || loot.IsHeld.Value || loot.Armed || !loot.CarryBox) continue;
                Vector3 offset = loot.CarryBox.bounds.center - center;
                if (Vector3.Dot(offset, direction) <= 0f || offset.sqrMagnitude >= best) continue;
                best = offset.sqrMagnitude;
                closest = loot;
            }
            if (closest) PushLootServerRpc(closest.NetworkObject);
            else if (besideTruck) PushTruckServerRpc(direction);
        }

        [ServerRpc]
        void PushTruckServerRpc(Vector3 direction)
        {
            if (IsSeated || (_pickup && (_pickup.IsDead || _pickup.SeatedIndex >= 0))) return;
            var truck = PickupVehicle.Current;
            if (truck) truck.TryPushParked(World.SeededRoute.Current, transform, direction, .065f);
        }

        [ServerRpc]
        void PushLootServerRpc(NetworkObjectReference target)
        {
            double now = NetworkManager.ServerTime.Time;
            if (now < _nextLootPush || IsSeated || (_pickup && (_pickup.IsDead || _pickup.SeatedIndex >= 0))) return;
            _nextLootPush = now + LootPushInterval;
            if (!target.TryGet(out var net) || !net.TryGetComponent(out LootItem loot) ||
                loot.IsHeld.Value || loot.Armed || !loot.CarryBox ||
                !loot.TryGetComponent(out Rigidbody body) || body.isKinematic ||
                CargoBed.Contains(loot.CarryBox.bounds.center)) return;

            Vector3 center = transform.TransformPoint(_controller.center);
            float halfShaft = Mathf.Max(0f, _controller.height * .5f - _controller.radius);
            Vector3 itemCenter = loot.CarryBox.bounds.center;
            Vector3 core = center + Vector3.up * Mathf.Clamp(itemCenter.y - center.y, -halfShaft, halfShaft);
            Vector3 contact = loot.CarryBox.ClosestPoint(core);
            float reach = _controller.radius + .35f;
            if ((contact - core).sqrMagnitude > reach * reach) return;

            Vector3 direction = Vector3.ProjectOnPlane(itemCenter - center, Vector3.up).normalized;
            float boost = .65f - Vector3.Dot(body.linearVelocity, direction);
            if (boost > 0f)
                body.AddForce(direction * Mathf.Min(boost, .65f), ForceMode.VelocityChange);
        }

    }
}
