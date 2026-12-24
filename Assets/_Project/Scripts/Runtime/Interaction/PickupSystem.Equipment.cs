using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        const float EquipTime = .62f;
        string _equipmentMessage;
        float _equipmentUntil;

        static bool Stowable(LootItem item) => item && (item.IsWeapon || item.IsMeleeTool || item.IsShovel);
        static bool LightGrip(LootItem item) => item && (item.OneHanded || item.CanFireOneHanded);
        static bool NeedsBoth(LootItem item) => item && !item.OneHanded && !item.IsWeapon;

        static bool Attacking(LootItem item) => item && (
            item.TryGetComponent<MeleeSword>(out var sword) && sword.Swinging ||
            item.TryGetComponent<MeleeAxe>(out var axe) && axe.Swinging ||
            item.TryGetComponent<MeleeHammer>(out var hammer) && hammer.Swinging ||
            item.TryGetComponent<MeleeSickle>(out var sickle) && sickle.Swinging ||
            item.TryGetComponent<MeleeStake>(out var stake) && stake.Thrusting);

        bool HandsBusy => InTransit || IsPlacing || IsPouring || SeatedIndex >= 0 || _leaving >= 0 ||
            DigPhase is >= 0f and < 1f || NetworkManager.ServerTime.Time < _doorUntil || Attacking(RightHeldItem);

        void EquipmentHint(string message)
        {
            _equipmentMessage = message;
            _equipmentUntil = Time.unscaledTime + 1.45f;
        }

        // The same object in both hands means a supporting grip, never two items.
        static string PlanEquipment(bool exchange, ref LootItem right, ref LootItem left, ref LootItem back)
        {
            if (right && right == left) left = null;
            if (exchange)
            {
                if (!right && !left) return "Ellerin boş";
                if ((right && !LightGrip(right)) || (left && !LightGrip(left))) return "İki elle tutuluyor";
                (right,left) = (left,right);
            }
            else
            {
                var outgoing = Stowable(right) ? right : Stowable(left) ? left : null;
                if (!outgoing && !back) return right || left ? "Bu eşya kılıfa takılamaz" : "Kılıf boş";
                if (outgoing)
                {
                    if (outgoing == right) right = null;
                    else left = null;
                }
                if (back)
                {
                    if (right && left) return "Önce bir elini boşalt";
                    var other = right ? right : left;
                    if (other && (!other.OneHanded || NeedsBoth(back))) return "İki elin de boş olmalı";
                    right = back;
                    left = other;
                }
                else if (!right)
                {
                    right = left;
                    left = null;
                }
                back = outgoing;
            }
            if (right && !left && !right.OneHanded) left = right;
            return null;
        }

        void ChangeEquipment(bool exchange)
        {
            if (HandsBusy) return;
            var right = RightHeldItem;
            var left = LeftHeldItem;
            var back = HolsteredWeapon;
            string error = PlanEquipment(exchange,ref right,ref left,ref back);
            if (error != null) { EquipmentHint(error); return; }
            ChangeEquipmentServerRpc(exchange,_heldLootRef.Value,_leftHeldLootRef.Value,_holsteredWeaponRef.Value);
        }

        bool OwnsSlot(LootItem loot) => !loot || (loot.IsSpawned && loot.IsHeld.Value &&
            loot.HeldByClientId.Value == OwnerClientId && !loot.Armed);

        [ServerRpc]
        void ChangeEquipmentServerRpc(bool exchange, NetworkObjectReference expectedRight,
            NetworkObjectReference expectedLeft, NetworkObjectReference expectedBack)
        {
            if (HandsBusy || !expectedRight.Equals(_heldLootRef.Value) || !expectedLeft.Equals(_leftHeldLootRef.Value) ||
                !expectedBack.Equals(_holsteredWeaponRef.Value)) return;
            var right = _serverHeld;
            var left = _serverLeftHeld;
            var back = _serverHolsteredWeapon;
            bool exchangingItems = exchange && right && left && right != left;
            if (!OwnsSlot(right) || !OwnsSlot(left) || !OwnsSlot(back) ||
                PlanEquipment(exchange,ref right,ref left,ref back) != null) return;

            double start = NetworkManager.ServerTime.Time;
            bool swordTransfer = !exchange &&
                ((back && back.TryGetComponent<MeleeSword>(out _)) ||
                 (_serverHolsteredWeapon && _serverHolsteredWeapon.TryGetComponent<MeleeSword>(out _)));
            bool meleeTransfer = !exchange &&
                ((back && back.IsMeleeTool) || (_serverHolsteredWeapon && _serverHolsteredWeapon.IsMeleeTool));
            float duration = swordTransfer ? 1.12f : exchangingItems ? .76f : meleeTransfer ? .94f :
                !exchange && back && _serverHolsteredWeapon ? .94f : EquipTime;
            _busyUntil = start + duration;
            _serverHeld = right;
            _serverLeftHeld = left;
            _serverHolsteredWeapon = back;
            _heldLootRef.Value = right ? new NetworkObjectReference(right.NetworkObject) : default;
            _leftHeldLootRef.Value = left ? new NetworkObjectReference(left.NetworkObject) : default;
            _holsteredWeaponRef.Value = back ? new NetworkObjectReference(back.NetworkObject) : default;
            EquipmentChangedClientRpc(start,duration);
        }

        [ClientRpc]
        void EquipmentChangedClientRpc(double start,float duration)
        {
            _transfer.Begin(start, duration);
            _busyUntil = System.Math.Max(_busyUntil,start+duration);
        }
    }
}
