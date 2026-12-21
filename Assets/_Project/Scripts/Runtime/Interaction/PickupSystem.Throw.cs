using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        const float ThrowRelease = .48f, ThrowEnd = .88f;
        double _throwStart = -1d;
        Vector3 _throwDirection;
        LootItem _throwItem;
        bool _releasedThrow;

        [ServerRpc]
        void RequestThrowServerRpc(NetworkObjectReference expected, Vector3 direction)
        {
            if (InTransit || IsPouring || SeatedIndex >= 0 || NetworkManager.ServerTime.Time < _doorUntil ||
                !_serverHeld || !_serverHeld.IsGrenade || _serverHeld.Armed || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value != OwnerClientId || _serverLeftHeld != _serverHeld ||
                !expected.TryGet(out var net) || net != _serverHeld.NetworkObject ||
                !(direction.sqrMagnitude is > .9f and < 1.1f)) return;

            double start = NetworkManager.ServerTime.Time;
            BeginThrow(_serverHeld, start, direction.normalized);
            BeginThrowClientRpc(expected, start, _throwDirection);
        }

        [ClientRpc]
        void BeginThrowClientRpc(NetworkObjectReference expected, double start, Vector3 direction)
        {
            if (!IsServer && expected.TryGet(out var net) && net.TryGetComponent(out LootItem item))
                BeginThrow(item, start, direction);
        }

        void BeginThrow(LootItem item, double start, Vector3 direction)
        {
            _throwItem = item;
            _throwStart = start;
            _throwDirection = direction;
            _releasedThrow = false;
            _busyUntil = start + ThrowEnd;
        }

        void AnimateThrow()
        {
            if (_throwStart < 0) return;
            float t = (float)(NetworkManager.ServerTime.Time - _throwStart);
            if (!_throwItem || (!_releasedThrow && IsServer && _throwItem != _serverHeld))
            {
                _throwStart = -1;
                return;
            }

            bool held = !_releasedThrow && _throwItem.IsHeld.Value &&
                _throwItem.HeldByClientId.Value == OwnerClientId;
            float poseTime = held ? Mathf.Min(t, ThrowRelease) : t;
            Vector3 release = GrenadePose.Throw(transform, held ? _throwItem : null,
                _throwDirection, poseTime, ThrowRelease, ThrowEnd);
            if (_hands)
            {
                _hands.SetBlendShapeWeight(_curlL, 78f * Mathf.InverseLerp(.32f, .18f, poseTime));
                _hands.SetBlendShapeWeight(_curlR, 96f * Mathf.InverseLerp(ThrowRelease, .405f, poseTime));
            }
            if (IsServer && held && t >= ThrowRelease)
            {
                _releasedThrow = true;
                ReleaseGrenade(_throwItem, release);
            }
            if (t < ThrowEnd) return;
            _throwStart = -1;
            _throwItem = null;
        }

        void ReleaseGrenade(LootItem item, Vector3 position)
        {
            // Do not let the animated hand push a grenade through a wall.
            Vector3 chest = transform.position + Vector3.up * 1.4f;
            Vector3 path = position - chest;
            float distance = path.magnitude;
            foreach (var hit in Physics.SphereCastAll(chest, .09f, path.normalized, distance,
                         ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(item.transform)) continue;
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - .015f));
            }
            position = chest + path.normalized * distance;
            Quaternion rotation = item.transform.rotation;
            ServerReleaseHeld(item);
            item.PlaceAt(position, rotation);
            if (item.TryGetComponent(out NetworkTransform sync) && sync.CanCommitToTransform)
                sync.Teleport(position, rotation, item.transform.localScale);
            item.LaunchGrenade(_throwDirection, GetComponent<CharacterController>());
        }
    }
}
