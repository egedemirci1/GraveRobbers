using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        bool CanInspectRouteMap => SeatedIndex < 0 && !InTransit && !IsPlacing &&
            !IsGroundPickingUp && !ChoosingDrop && !IsPouring && !_lookBed &&
            !_lookDoor && !_lookSeat && !_lookTrader && !_yardChest && !_lookFiller &&
            RightHeldItem && RightHeldItem.TryGetComponent<RouteMapProp>(out _);

        void HandleInput()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var mapHeld = RightHeldItem;
            if (kb?.eKey.wasPressedThisFrame == true && CanInspectRouteMap &&
                mapHeld.TryGetComponent(out RouteMapProp routeMap))
            {
                routeMap.ToggleInspection(this);
                return;
            }
            if (RightHeldItem && RightHeldItem.TryGetComponent(out MeleeSickle sickle) &&
                !IsPlacing && !IsGroundPickingUp && SeatedIndex<0 && mouse!=null &&
                kb?.eKey.wasPressedThisFrame!=true && kb?.gKey.wasPressedThisFrame!=true &&
                sickle.ReadInput(this,mouse)) return;
            if (RightHeldItem && RightHeldItem.TryGetComponent(out MeleeStake stake))
            {
                if (stake.Thrusting || mouse==null || IsPlacing || IsGroundPickingUp || SeatedIndex>=0 ||
                    kb?.eKey.wasPressedThisFrame==true || kb?.gKey.wasPressedThisFrame==true)
                    stake.CancelPress();
                else if (stake.ReadPress(this,mouse)) return;
                if (stake.Thrusting) return;
            }
            if (RightHeldItem && RightHeldItem.TryGetComponent(out MeleeSword sword))
            {
                if (sword.Swinging || mouse==null || IsPlacing || IsGroundPickingUp || SeatedIndex>=0 ||
                    kb?.eKey.wasPressedThisFrame==true || kb?.gKey.wasPressedThisFrame==true)
                    sword.CancelPress();
                else if (sword.ReadPress(this,mouse)) return;
                if (sword.Swinging) return;
            }
            if (RightHeldItem && RightHeldItem.TryGetComponent(out MeleeHammer hammer))
            {
                if (hammer.Swinging || mouse==null || IsPlacing || IsGroundPickingUp || SeatedIndex>=0 ||
                    kb?.eKey.wasPressedThisFrame==true || kb?.gKey.wasPressedThisFrame==true)
                    hammer.CancelPress();
                else if (hammer.ReadPress(this,mouse)) return;
                if (hammer.Swinging) return;
            }
            if (RightHeldItem && RightHeldItem.TryGetComponent(out MeleeAxe axe))
            {
                if (SeatedIndex >= 0 || mouse == null || kb?.eKey.wasPressedThisFrame == true ||
                    kb?.gKey.wasPressedThisFrame == true)
                    axe.CancelPress();
                else
                    axe.ReadPress(this,mouse,rayOrigin ? rayOrigin.forward : transform.forward);
            }
            if (_lookFiller != null)
            {
                if (kb != null && kb.eKey.wasPressedThisFrame)
                {
                    RequestFillerServerRpc(false, _lookFiller.Open);
                    return;
                }
                if (mouse != null && mouse.leftButton.wasPressedThisFrame && _lookFiller.Open &&
                    RightHeldItem && RightHeldItem.fuelCan)
                {
                    RequestFillerServerRpc(true, true);
                    return;
                }
            }
            if (SeatedIndex >= 0 && _lookSeat && kb != null && kb.qKey.wasPressedThisFrame)
            {
                RequestSitServerRpc(_lookSeat.Index);
                return;
            }
            if (SeatedIndex < 0 && _lookTrader && kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) { BuyAtTrader(1); return; }
                if (kb.digit2Key.wasPressedThisFrame) { BuyAtTrader(2); return; }
                if (kb.digit3Key.wasPressedThisFrame) { BuyAtTrader(3); return; }
                if (kb.digit4Key.wasPressedThisFrame) { BuyAtTrader(4); return; }
                if (kb.digit5Key.wasPressedThisFrame) { BuyAtTrader(5); return; }
                if (kb.digit6Key.wasPressedThisFrame) { BuyAtTrader(6); return; }
                if (kb.digit7Key.wasPressedThisFrame) { BuyAtTrader(7); return; }
                if (kb.digit8Key.wasPressedThisFrame) { BuyAtTrader(8); return; }
                if (kb.digit9Key.wasPressedThisFrame) { BuyAtTrader(9); return; }
            }
            if (SeatedIndex < 0 && kb != null && kb.eKey.wasPressedThisFrame)
            {
                if (_cargoBlocked) return;
                if (_lookTrader)
                {
                    SellAtTrader();
                    return;
                }
                if (_yardChest)
                {
                    OpenYardServerRpc(_yardChest.Skill);
                    return;
                }
                if (!_lookTarget && TryUseMeleeGrave()) return;
                if (!_lookBed && !_lookDoor && !_lookSeat && TryRecallAxe()) return;
                if (_lookBed)
                {
                    if (_bedSpace && DropItem is LootItem cargoItem)
                        RequestLoadServerRpc(cargoItem.NetworkObject, _bedAim);
                    return;
                }
                if (_lookDoor != null && !_doorReachable)
                    return;
                if (_lookDoor != null && _doorReachable)
                    RequestToggleDoorServerRpc(_lookDoor.Index);
                else if (_lookSeat != null)
                    RequestSitServerRpc(_lookSeat.Index);
                else if (_lookTarget != null && CanPickupItem(_lookTarget))
                    RequestPickupServerRpc(_lookTarget.NetworkObject);
                return;
            }

            if (kb != null && kb.rKey.wasPressedThisFrame &&
                _heldLootRef.Value.TryGet(out NetworkObject reloadRef) &&
                reloadRef.TryGetComponent(out LootItem reloadWeapon) && reloadWeapon.IsWeapon)
                RequestReloadServerRpc(reloadRef);

            if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                _heldLootRef.Value.TryGet(out NetworkObject held) && held.TryGetComponent(out LootItem item))
            {
                Vector3 dir = rayOrigin != null ? rayOrigin.forward : transform.forward;
                if ((item.TryGetComponent<BandageRoll>(out _) || item.TryGetComponent<AntisepticBottle>(out _) || item.TryGetComponent<SutureKit>(out _) || item.TryGetComponent<Injector>(out _) || item.TryGetComponent<Painkiller>(out _)) && SeatedIndex < 0)
                    RequestBandageServerRpc(held);
                else if (item.IsGrenade && SeatedIndex < 0)
                    RequestThrowServerRpc(held, dir);
                else if (item.IsShovel && SeatedIndex < 0)
                    RequestDigServerRpc(held);
                else if (item.IsWeapon)
                {
                    if (item.MagazineAmmo.Value==0)
                    {
                        if (SeatedIndex<0 && !HandsBusy && !IsGroundPickingUp &&
                            (!IsSingleHandWeapon(item) || item.CanShootWithLeftOccupied))
                            DryTrigger(item);
                        return;
                    }
                    RequestFireServerRpc(held, dir);
                }
            }
        }

        [ServerRpc]
        void RequestFireServerRpc(NetworkObjectReference expected, Vector3 direction)
        {
            if (InTransit || SeatedIndex >= 0 || NetworkManager.ServerTime.Time < _doorUntil || _serverHeld == null || !_serverHeld.IsWeapon || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value != OwnerClientId ||
                !expected.TryGet(out NetworkObject item) || item != _serverHeld.NetworkObject ||
                _serverHeld.MagazineAmmo.Value == 0 || Time.timeAsDouble < _nextShot ||
                !(direction.sqrMagnitude is > .9f and < 1.1f))
                return;

            bool singleHand = _serverLeftHeld && _serverLeftHeld != _serverHeld;
            if (singleHand && !_serverHeld.CanShootWithLeftOccupied) return;

            _nextShot = Time.timeAsDouble + .1;
            Vector3 shotDirection = direction.normalized;
            if (singleHand)
            {
                Quaternion aim = Quaternion.LookRotation(shotDirection);
                Vector2 spread = Random.insideUnitCircle * Mathf.Tan(_serverHeld.OneHandSpreadDegrees * Mathf.Deg2Rad);
                shotDirection = (shotDirection + aim * new Vector3(spread.x, spread.y, 0f)).normalized;
            }
            _serverHeld.ServerConsumeRound();
            var hit = TraceShot(shotDirection, item.transform, _serverLeftHeld);
            var route = World.SeededRoute.Current;
            if (route) route.AlertZombies(transform.position, 92f);
            if (hit.collider && hit.collider.TryGetComponent<World.CemeteryZombie>(out var zombie))
                zombie.Shoot(transform.position);
            if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForceAtPosition(shotDirection * 2f, hit.point, ForceMode.Impulse);
            _serverHeld.PlayShotClientRpc(OwnerClientId, hit.point, hit.normal);
        }

        const float ShotRange = 100f;
        readonly RaycastHit[] _shotHits = new RaycastHit[16];
        Vector3 ShotOrigin => !IsOwner && playerController && playerController.IsCrouching
            ? playerController.DigSight().origin
            : rayOrigin ? rayOrigin.position : transform.position + Vector3.up * 1.6f;

        internal Vector3 RifleTarget(LootItem gun, Vector3 replicatedLook)
        {
            // Remote camera transforms don't follow the owner's pitch.
            Vector3 direction = IsOwner && rayOrigin ? rayOrigin.forward : replicatedLook;
            var hit = TraceShot(direction, gun.transform, IsSpawned ? LeftHeldItem : null);
            return hit.collider ? hit.point : ShotOrigin + direction * ShotRange;
        }

        RaycastHit TraceShot(Vector3 direction, Transform gun, LootItem left)
        {
            var hits = _shotHits;
            int count = Physics.RaycastNonAlloc(ShotOrigin, direction, hits, ShotRange, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length)
            {
                // A full buffer is not guaranteed to include the closest surface.
                hits = Physics.RaycastAll(ShotOrigin, direction, ShotRange, ~0, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }

            float nearest = ShotRange;
            RaycastHit hit = default;
            for (int i = 0; i < count; i++)
            {
                var candidate = hits[i];
                if (candidate.distance >= nearest || candidate.transform.IsChildOf(transform) ||
                    candidate.collider.transform.IsChildOf(gun) ||
                    (left && candidate.collider.transform.IsChildOf(left.transform)))
                    continue;
                nearest = candidate.distance;
                hit = candidate;
            }
            return hit;
        }

        [ServerRpc]
        void RequestReloadServerRpc(NetworkObjectReference expected)
        {
            if (InTransit || SeatedIndex >= 0 || NetworkManager.ServerTime.Time < _doorUntil || !_serverHeld || !_serverHeld.IsWeapon || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value != OwnerClientId ||
                !expected.TryGet(out NetworkObject item) || item != _serverHeld.NetworkObject ||
                (_serverLeftHeld && _serverLeftHeld != _serverHeld) ||
                _serverHeld.MagazineAmmo.Value >= _serverHeld.MagazineCapacity ||
                _serverHeld.ReserveAmmo.Value == 0)
                return;

            _reloadItem = _serverHeld;
            _reloadStart.Value = NetworkManager.ServerTime.Time;
            _busyUntil = _reloadStart.Value + ReloadDuration;
        }

        void TickReload()
        {
            if (!_reloadItem || _reloadStart.Value < 0 ||
                NetworkManager.ServerTime.Time < _reloadStart.Value + ReloadDuration)
                return;

            LootItem weapon = _reloadItem;
            _reloadItem = null;
            _reloadStart.Value = -1d;
            _busyUntil = NetworkManager.ServerTime.Time;
            if (_serverHeld == weapon && weapon.IsHeld.Value && weapon.HeldByClientId.Value == OwnerClientId &&
                (!_serverLeftHeld || _serverLeftHeld == weapon))
                weapon.ServerReloadMagazine();
        }

    }
}
