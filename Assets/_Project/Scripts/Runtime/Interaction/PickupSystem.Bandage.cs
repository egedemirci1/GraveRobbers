using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        bool Treating => _bandageStart.Value >= 0;
        float TreatmentTime => (float)(NetworkManager.ServerTime.Time - _bandageStart.Value);

        bool CanWrap => !IsDead && Health < MaxHealth && SeatedIndex < 0 && !_serverLeftHeld &&
            _serverHeld && _serverHeld.IsSpawned && _serverHeld.IsHeld.Value &&
            _serverHeld.HeldByClientId.Value == OwnerClientId && _serverHeld.TryGetComponent<BandageRoll>(out _);

        [ServerRpc]
        void RequestBandageServerRpc(NetworkObjectReference expected)
        {
            if (InTransit || IsPouring || !CanWrap || NetworkManager.ServerTime.Time < _doorUntil ||
                !expected.TryGet(out NetworkObject item) || item != _serverHeld.NetworkObject) return;
            _bandageStart.Value = NetworkManager.ServerTime.Time;
        }

        void TickBandage()
        {
            if (!CanWrap)
            {
                _bandageStart.Value = -1;
                return;
            }
            if (TreatmentTime < BandageRoll.Duration) return;
            var spent = _serverHeld;
            _bandageStart.Value = -1;
            ClearHeldReference(spent);
            spent.NetworkObject.Despawn();
            _health.Value = (byte)Mathf.Min(MaxHealth, Health + 40);
        }

        void PoseBandage(LootItem held)
        {
            if (!Treating || !held || !held.IsHeld.Value || held.HeldByClientId.Value != OwnerClientId ||
                !held.TryGetComponent<BandageRoll>(out var roll)) return;
            roll.Wrap(transform, TreatmentTime);
        }

        internal float BandageFocus => Treating ? BandageRoll.Focus(TreatmentTime) : 0;
    }
}
