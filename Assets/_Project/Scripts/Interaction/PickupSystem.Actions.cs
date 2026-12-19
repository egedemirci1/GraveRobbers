using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        void HandleInput()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (_lookFiller != null)
            {
                if (kb != null && kb.eKey.wasPressedThisFrame)
                    RequestFillerServerRpc(false, _lookFiller.Open);
                else if (mouse != null && mouse.leftButton.wasPressedThisFrame && _lookFiller.Open)
                    RequestFillerServerRpc(true, true);
                return;
            }
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                if (_lookDoor != null && !_doorReachable)
                    return;
                if (playerController != null && playerController.IsSeated)
                {
                    if (_lookDoor != null && _doorReachable)
                        RequestToggleDoorServerRpc(_lookDoor.Index);
                    else if (_lookSeat != null)
                        RequestSitServerRpc(_lookSeat.Index);
                    else
                        RequestStandServerRpc();
                }
                else if (_lookDoor != null && _doorReachable)
                    RequestToggleDoorServerRpc(_lookDoor.Index);
                else if (_lookSeat != null)
                    RequestSitServerRpc(_lookSeat.Index);
                else if (IsHolding)
                    RequestDropServerRpc();
                else if (_lookTarget != null)
                    RequestPickupServerRpc(_lookTarget.NetworkObject);
                return;
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                _heldLootRef.Value.TryGet(out NetworkObject held) && held.TryGetComponent(out LootItem item))
            {
                Vector3 dir = rayOrigin != null ? rayOrigin.forward : transform.forward;
                if (item.IsShovel && SeatedIndex < 0)
                    RequestDigServerRpc(held);
                else if (item.IsWeapon)
                    RequestFireServerRpc(held, dir);
            }
        }

        [ServerRpc]
        void RequestFireServerRpc(NetworkObjectReference expected, Vector3 direction)
        {
            if (_serverHeld == null || !_serverHeld.IsWeapon || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value != OwnerClientId ||
                !expected.TryGet(out NetworkObject item) || item != _serverHeld.NetworkObject ||
                Time.timeAsDouble < _nextShot || !(direction.sqrMagnitude is > .9f and < 1.1f))
                return;

            _nextShot = Time.timeAsDouble + .1;
            Vector3 origin = rayOrigin != null ? rayOrigin.position : transform.position + Vector3.up * 1.6f;
            float nearest = 100f;
            RaycastHit hit = default;
            foreach (var candidate in Physics.RaycastAll(origin, direction, nearest, ~0, QueryTriggerInteraction.Ignore))
            {
                if (candidate.distance >= nearest || candidate.transform.IsChildOf(transform) ||
                    candidate.collider.transform.IsChildOf(item.transform))
                    continue;
                nearest = candidate.distance;
                hit = candidate;
            }

            if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForceAtPosition(direction.normalized * 2f, hit.point, ForceMode.Impulse);
            _serverHeld.PlayShotClientRpc(OwnerClientId, hit.point, hit.normal);
        }

    }
}
