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
            if (!lootRef.TryGet(out NetworkObject lootNet) ||
                !lootNet.TryGetComponent(out LootItem loot))
                return;

            var plan = PlanPickup(loot, _serverHeld, _serverLeftHeld, _serverHolsteredWeapon);
            if (plan == HandPlan.Blocked) return;

            if (InTransit || SeatedIndex >= 0 || !TryPickupApproach(loot, out Vector3 contact))
                return;

            if (holdPoint == null)
                return;

            // First ServerRpc processed for this loot wins; others get false.
            Vector3 position = loot.transform.position;
            Quaternion rotation = loot.transform.rotation;
            if (!loot.ServerTryBeginHold(holdPoint, OwnerClientId))
                return;

            if (plan == HandPlan.MoveRightToLeft)
            {
                LootItem previousRight = _serverHeld;
                _serverHeld = loot;
                _heldLootRef.Value = loot.NetworkObject;
                _serverLeftHeld = previousRight;
                _leftHeldLootRef.Value = previousRight.NetworkObject;
            }
            else if (plan == HandPlan.Left)
            {
                _serverLeftHeld = loot;
                _leftHeldLootRef.Value = loot.NetworkObject;
            }
            else
            {
                _serverHeld = loot;
                _heldLootRef.Value = loot.NetworkObject;
                if (plan == HandPlan.Both)
                {
                    _serverLeftHeld = loot;
                    _leftHeldLootRef.Value = loot.NetworkObject;
                }
            }
            if (SeatedIndex < 0)
            {
                double start = NetworkManager.ServerTime.Time;
                // Reserve the gun immediately, but start reaching for it only after both palms meet.
                if (plan == HandPlan.MoveRightToLeft) start += HandoffDuration;
                _busyUntil = start + GroundPickupTime;
                BeginGroundPickupClientRpc(start, position, rotation, contact);
                if (plan == HandPlan.MoveRightToLeft)
                    SetHandoffClientRpc(loot.NetworkObject, _serverLeftHeld.NetworkObject);
                else
                    SetPickupAnimationItemClientRpc(loot.NetworkObject);
            }
        }

        LootItem _handoffItem;

        [ClientRpc]
        void SetHandoffClientRpc(NetworkObjectReference gun, NetworkObjectReference smallItem)
        {
            _pickupAnimationItem = gun.TryGet(out NetworkObject weapon) ? weapon.GetComponent<LootItem>() : null;
            _handoffItem = smallItem.TryGet(out NetworkObject existing) ? existing.GetComponent<LootItem>() : null;
        }

        [ClientRpc]
        void SetPickupAnimationItemClientRpc(NetworkObjectReference lootRef)
        {
            _pickupAnimationItem = lootRef.TryGet(out NetworkObject net) &&
                net.TryGetComponent(out LootItem item) ? item : null;
        }

        [ClientRpc]
        void BeginGroundPickupClientRpc(double start, Vector3 position, Quaternion rotation, Vector3 contact)
        {
            _pickupStart = start;
            _handoffItem = null;
            _pickupPosition = position;
            _pickupRotation = rotation;
            _busyUntil = start + GroundPickupTime;
            Vector3 offset = Vector3.ProjectOnPlane(contact - transform.position, Vector3.up);
            _stepDirection = offset.sqrMagnitude > .001f ? offset.normalized : Vector3.zero;
            _stepDistance = PickupStep(offset.magnitude, contact, transform.position);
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
            LootItem drop = _serverLeftHeld && _serverLeftHeld != _serverHeld ? _serverLeftHeld : _serverHeld;
            if (InTransit || !drop || SeatedIndex >= 0 || IsPouring ||
                DigPhase is >= 0f and < 1f || NetworkManager.ServerTime.Time < _doorUntil) return;
            StartGroundDrop(drop);
        }

        [ServerRpc]
        void RequestDigServerRpc(NetworkObjectReference expected)
        {
            double now = NetworkManager.ServerTime.Time;
            if (_serverHeld == null || !_serverHeld.IsShovel || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value != OwnerClientId || SeatedIndex >= 0 ||
                InTransit || IsPouring || now < _doorUntil || now < _digStart.Value + DigDuration ||
                !expected.TryGet(out NetworkObject item) || item != _serverHeld.NetworkObject)
                return;
            if (StartDigStroke(_serverHeld)) _digStart.Value = now;
        }

        void ServerReleaseHeld()
        {
            ServerReleaseHeld(_serverHeld);
        }

        void ServerReleaseHeld(LootItem loot)
        {
            if (!IsServer || loot == null || (loot != _serverHeld && loot != _serverLeftHeld))
                return;

            ClearHeldReference(loot);
            _digStart.Value = -1d;
            loot.ServerTryEndHold(OwnerClientId);
        }

        void ClearHeldReference(LootItem loot)
        {
            if (loot == _serverHeld)
            {
                _serverHeld = null;
                _heldLootRef.Value = default;
            }
            if (loot == _serverLeftHeld)
            {
                // Return the support hand without releasing or duplicating the gun.
                _serverLeftHeld = _serverHeld && _serverHeld.IsWeapon ? _serverHeld : null;
                _leftHeldLootRef.Value = _serverLeftHeld ? new NetworkObjectReference(_serverLeftHeld.NetworkObject) : default;
            }
            if (_serverHeld == null && _serverLeftHeld != null)
            {
                _serverHeld = _serverLeftHeld;
                _heldLootRef.Value = _serverHeld.NetworkObject;
                _serverLeftHeld = null;
                _leftHeldLootRef.Value = default;
            }
            if (_serverHeld == null && _serverLeftHeld == null)
                RestoreHolsteredWeapon();
        }

        void ServerHolsterWeapon(LootItem weapon)
        {
            if (!IsServer || !weapon || weapon != _serverHeld || weapon != _serverLeftHeld ||
                _serverHolsteredWeapon != null) return;
            _serverHeld = null;
            _serverLeftHeld = null;
            _heldLootRef.Value = default;
            _leftHeldLootRef.Value = default;
            _serverHolsteredWeapon = weapon;
            _holsteredWeaponRef.Value = weapon.NetworkObject;
        }

        void RestoreHolsteredWeapon()
        {
            if (!IsServer || _serverHeld != null || _serverLeftHeld != null || !_serverHolsteredWeapon)
                return;
            _serverHeld = _serverHolsteredWeapon;
            _serverLeftHeld = _serverHolsteredWeapon;
            _heldLootRef.Value = _serverHeld.NetworkObject;
            _leftHeldLootRef.Value = _serverLeftHeld.NetworkObject;
            _serverHolsteredWeapon = null;
            _holsteredWeaponRef.Value = default;
        }

        void ReleaseOnDespawn()
        {
            // Shutdown can despawn loot first. Never transfer items between hands or
            // re-equip the holstered weapon while tearing down the player.
            var right = _serverHeld;
            var left = _serverLeftHeld;
            var back = _serverHolsteredWeapon;
            _serverHeld = _serverLeftHeld = _serverHolsteredWeapon = null;
            _heldLootRef.Value = default;
            _leftHeldLootRef.Value = default;
            _holsteredWeaponRef.Value = default;
            if (right && right.IsSpawned) right.ServerTryEndHold(OwnerClientId);
            if (left && left != right && left.IsSpawned) left.ServerTryEndHold(OwnerClientId);
            if (back && back.IsSpawned) back.ServerTryEndHold(OwnerClientId);
        }

        bool IsServerHolding(LootItem loot) => loot && (loot == _serverHeld || loot == _serverLeftHeld);

        enum HandPlan { Blocked, Right, Left, Both, MoveRightToLeft }

        bool CanPickupItem(LootItem loot) =>
            PlanPickup(loot, RightHeldItem, LeftHeldItem, HolsteredWeapon) != HandPlan.Blocked;

        // UI and server use the same slot rules. A support hand is not a second item.
        static HandPlan PlanPickup(LootItem item, LootItem right, LootItem left, LootItem back)
        {
            if (!item || item.IsHeld.Value || item.Armed || (back && (!item.OneHanded || item.IsWeapon)))
                return HandPlan.Blocked;
#if UNITY_EDITOR
            if (item.TryGetComponent(out MeleeSession session) && session.Returning) return HandPlan.Blocked;
            if (item.TryGetComponent(out MeleeStake stake) && stake.Sealed) return HandPlan.Blocked;
#endif
            if (!right && !left)
                return item.OneHanded ? HandPlan.Right : HandPlan.Both;
            if (right && left && right != left) return HandPlan.Blocked;

            var held = right ? right : left;
#if UNITY_EDITOR
            if (item.IsMeleeTool)
            {
                if (!held.OneHanded || held.IsWeapon || held.IsMeleeTool)
                    return HandPlan.Blocked;
                return right ? HandPlan.MoveRightToLeft : HandPlan.Right;
            }
            if (held.IsMeleeTool && item.IsWeapon)
                return HandPlan.Blocked;
#endif
            if (held.IsWeapon)
                return right && item.OneHanded && !item.IsWeapon ? HandPlan.Left : HandPlan.Blocked;
            if (!held.OneHanded) return HandPlan.Blocked;
            if (item.IsWeapon)
                return right ? HandPlan.MoveRightToLeft : HandPlan.Right;
            if (!item.OneHanded) return HandPlan.Blocked;
            return right ? HandPlan.Left : HandPlan.Right;
        }

        bool IsWithinReach(LootItem loot) => TryPickupApproach(loot, out _);

        static float PickupStep(float distance, Vector3 contact, Vector3 feet)
        {
            float reach = CargoBed.Contains(contact) ? 1.25f : contact.y - feet.y >= .75f ? .95f : .62f;
            return Mathf.Clamp(distance - reach, 0f, .95f);
        }

        bool TryPickupApproach(LootItem loot, out Vector3 contact)
        {
            contact = default;
            if (!loot || !loot.CarryBox || loot.IsHeld.Value)
                return false;

            Vector3 feet = transform.position;
            float drop = playerController ? playerController.StanceDrop : 0f;
            Vector3 eye = feet + Vector3.up * (1.6f - drop);
            contact = loot.CarryBox.ClosestPoint(eye);
            float height = contact.y - feet.y;
            Vector3 offset = Vector3.ProjectOnPlane(contact - feet, Vector3.up);
            float distance = offset.magnitude;
            if (height < -.35f || height > 2.1f - drop || distance > PickupReach) return false;

            // Only a load inside the open bed can be reached over the rail.
            if (CargoBed.Contains(contact))
            {
                Vector3 above = contact;
                above.y = Mathf.Max(eye.y, contact.y);
                if (!ClearReach(loot, eye, above) || !ClearReach(loot, above, contact)) return false;
            }
            else if (!ClearReach(loot, eye, contact)) return false;

            float step = PickupStep(distance, contact, feet);
            Vector3 direction = distance > .01f ? offset.normalized : transform.forward;
            Quaternion facing = Quaternion.LookRotation(direction);
            if (step > 0f && !SpaceFree(loot, feet + direction * (step * .5f) + Vector3.up * (1.02f - drop * .5f),
                new Vector3(.32f, .72f - drop * .5f, step * .5f + .32f), facing)) return false;

            Vector3 stance = feet + direction * step;
            // A high pickup reaches over the bed rail. A low pickup bends at the hips.
            if (height >= .75f)
                return SpaceFree(loot, stance + direction * .28f + Vector3.up * (1.59f - drop),
                    new Vector3(.25f, .19f, .31f), facing);
            return RoomToBend(loot, stance, facing);
        }

        readonly RaycastHit[] _pickupHits = new RaycastHit[16];

        bool ClearReach(LootItem loot, Vector3 from, Vector3 to)
        {
            Vector3 sight = to - from;
            if (sight.sqrMagnitude < .000001f) return true;
            int count = Physics.RaycastNonAlloc(from, sight, _pickupHits, sight.magnitude,
                ~0, QueryTriggerInteraction.Ignore);
            if (count == _pickupHits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var obstacle = _pickupHits[i].collider.transform;
                if (!obstacle.IsChildOf(loot.transform) && !obstacle.IsChildOf(transform)) return false;
            }
            return true;
        }
    }
}
