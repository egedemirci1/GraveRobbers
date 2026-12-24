using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        const int FuelCanPrice = 80;
        const int BandagePrice = 55;
        TraderTerminal _lookTrader;
        internal LootItem SellableHeirloom =>
            RightHeldItem && RightHeldItem.TryGetComponent<Heirloom>(out _) ? RightHeldItem :
            LeftHeldItem && LeftHeldItem.TryGetComponent<Heirloom>(out _) ? LeftHeldItem : null;

        void SellAtTrader()
        {
            var item = SellableHeirloom;
            if (!item || !_lookTrader.CanReach(this)) return;
            RequestSellHeirloomServerRpc(item.NetworkObject);
        }

        static int AmmoPrice(LootItem weapon) => Mathf.Max(20, Mathf.RoundToInt(weapon.MagazineCapacity * .8f));

        void BuyAtTrader(byte stock)
        {
            if (!_lookTrader || !_lookTrader.CanReach(this) || InTransit) return;
            var weapon = RightHeldItem && RightHeldItem.IsWeapon ? RightHeldItem :
                LeftHeldItem && LeftHeldItem.IsWeapon ? LeftHeldItem : null;
            var expected = stock == 2 && weapon ? new NetworkObjectReference(weapon.NetworkObject) : default;
            RequestPurchaseServerRpc(stock, expected);
        }

        [ServerRpc]
        void RequestSellHeirloomServerRpc(NetworkObjectReference expected, ServerRpcParams rpc = default)
        {
            if (rpc.Receive.SenderClientId != OwnerClientId || InTransit || SeatedIndex >= 0 ||
                !expected.TryGet(out NetworkObject target) || !target.TryGetComponent(out LootItem item) ||
                !target.TryGetComponent(out Heirloom heirloom) || !IsServerHolding(item) || !OwnsSlot(item)) return;

            var route = World.SeededRoute.Current;
            var terminal = TraderTerminal.ReachableFrom(this);
            if (!terminal || !route || !route.TryRecordSale(item, heirloom.SaleValue)) return;
            ServerReleaseHeld(item);
            target.Despawn(true);
            route.UpdateStationAfterTrade(terminal);
        }

        [ServerRpc]
        void RequestPurchaseServerRpc(byte stock, NetworkObjectReference expected, ServerRpcParams rpc = default)
        {
            if (rpc.Receive.SenderClientId != OwnerClientId || InTransit || SeatedIndex >= 0 ||
                !TraderTerminal.CanReachAny(this)) return;
            var route = World.SeededRoute.Current;
            var terminal = TraderTerminal.ReachableFrom(this);
            if (!route || !terminal) return;

            if (stock == 1 || stock == 3 || stock == 6 || stock == 7 || stock == 8 || stock == 9)
            {
                int price = stock == 1 ? FuelCanPrice : stock == 3 ? BandagePrice :
                    stock == 6 ? 45 : stock == 7 ? 75 : stock == 8 ? 110 : 35;
                if (route.TeamFunds < price) return;
                LootItem purchased = terminal.SpawnStock(stock, NetworkManager);
                if (!purchased) return;
                if (!route.SpendFunds(price)) purchased.NetworkObject.Despawn(true);
                else route.UpdateStationAfterTrade(terminal);
                return;
            }
            if (stock == 4 || stock == 5)
            {
                if (route.BuyVehicleUpgrade(stock)) route.UpdateStationAfterTrade(terminal);
                return;
            }
            if (stock != 2 || !expected.TryGet(out NetworkObject target) ||
                !target.TryGetComponent(out LootItem weapon) || !weapon.IsWeapon ||
                (weapon != _serverHeld && weapon != _serverLeftHeld) || !OwnsSlot(weapon) ||
                weapon.ReserveAmmo.Value >= weapon.MagazineCapacity * 6) return;
            int ammoPrice = AmmoPrice(weapon);
            if (!route.SpendFunds(ammoPrice)) return;
            weapon.ServerAddReserveAmmo();
            route.UpdateStationAfterTrade(terminal);
        }
    }
}
