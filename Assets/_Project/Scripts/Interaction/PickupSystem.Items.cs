using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        [ServerRpc]
        void RequestPickupServerRpc(NetworkObjectReference lootRef, ServerRpcParams rpcParams = default)
        {
            if (_serverHeld != null)
                return;

            if (!lootRef.TryGet(out NetworkObject lootNet) ||
                !lootNet.TryGetComponent(out LootItem loot))
                return;

            if (InTransit || !IsWithinReach(loot))
                return;

            if (holdPoint == null)
                return;

            // First ServerRpc processed for this loot wins; others get false.
            Vector3 position = loot.transform.position;
            Quaternion rotation = loot.transform.rotation;
            Vector3 contact = loot.CarryBox.ClosestPoint(transform.position + Vector3.up);
            if (!loot.ServerTryBeginHold(holdPoint, OwnerClientId))
                return;

            _serverHeld = loot;
            _heldLootRef.Value = loot.NetworkObject;
            if (SeatedIndex < 0)
            {
                double start = NetworkManager.ServerTime.Time;
                _busyUntil = start + GroundPickupTime;
                BeginGroundPickupClientRpc(start, position, rotation, contact);
            }
        }

        [ClientRpc]
        void BeginGroundPickupClientRpc(double start, Vector3 position, Quaternion rotation, Vector3 contact)
        {
            _pickupStart = start;
            _pickupPosition = position;
            _pickupRotation = rotation;
            _busyUntil = start + GroundPickupTime;
            Vector3 offset = Vector3.ProjectOnPlane(contact - transform.position, Vector3.up);
            _stepDirection = offset.sqrMagnitude > .001f ? offset.normalized : Vector3.zero;
            _stepDistance = Mathf.Clamp(offset.magnitude - .62f, 0f, .95f);
            _stepApplied = 0f;
        }

        void AdvancePickupStep()
        {
            if (!IsGroundPickingUp || playerController == null || playerController.IsSeated) return;
            var controller = GetComponent<CharacterController>();
            if (controller == null || !controller.enabled) return;
            float phase = Mathf.Clamp01((float)(NetworkManager.ServerTime.Time - _pickupStart) / (GroundPickupTime * .32f));
            float distance = _stepDistance * Mathf.SmoothStep(0f, 1f, phase);
            controller.Move(_stepDirection * Mathf.Max(0f, distance - _stepApplied));
            _stepApplied = distance;
        }

        [ServerRpc]
        void RequestDropServerRpc()
        {
            if (InTransit || _serverHeld == null) return;
            if (_serverHeld.IsShovel && SeatedIndex < 0)
            {
                if (DigPhase is >= 0f and < 1f || NetworkManager.ServerTime.Time < _doorUntil) return;
                StartShovelDrop(_serverHeld);
                return;
            }
            ServerReleaseHeld();
        }

        [ServerRpc]
        void RequestDigServerRpc(NetworkObjectReference expected)
        {
            double now = NetworkManager.ServerTime.Time;
            if (_serverHeld == null || !_serverHeld.IsShovel || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value != OwnerClientId || SeatedIndex >= 0 ||
                InTransit || now < _doorUntil || now < _digStart.Value + DigDuration ||
                !expected.TryGet(out NetworkObject item) || item != _serverHeld.NetworkObject)
                return;
            _digStart.Value = now;
        }

        void ServerReleaseHeld()
        {
            if (!IsServer || _serverHeld == null)
                return;

            var loot = _serverHeld;
            _serverHeld = null;
            _digStart.Value = -1d;
            _heldLootRef.Value = default;
            loot.ServerTryEndHold(OwnerClientId);
        }

        bool IsWithinReach(LootItem loot)
        {
            if (loot == null || loot.CarryBox == null)
                return false;

            Vector3 contact = loot.CarryBox.ClosestPoint(transform.position + Vector3.up);
            Vector3 delta = contact - transform.position;
            float height = Vector3.Dot(delta, Vector3.up);
            return height >= -.35f && height <= 2.1f &&
                Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude <= PickupReach * PickupReach;
        }

    }
}
