using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        bool Treating => _bandageStart.Value >= 0;
        float TreatmentTime => (float)(NetworkManager.ServerTime.Time - _bandageStart.Value);
        double _painkillerUntil;

        bool CanWrap
        {
            get
            {
                if (IsDead || SeatedIndex >= 0 || _serverLeftHeld || !_serverHeld || !_serverHeld.IsSpawned ||
                    !_serverHeld.IsHeld.Value || _serverHeld.HeldByClientId.Value != OwnerClientId) return false;
                bool painkiller = _serverHeld.TryGetComponent<Painkiller>(out _);
                bool healing = _serverHeld.TryGetComponent<BandageRoll>(out _) ||
                    _serverHeld.TryGetComponent<AntisepticBottle>(out _) || _serverHeld.TryGetComponent<SutureKit>(out _) ||
                    _serverHeld.TryGetComponent<Injector>(out _);
                if (painkiller) return NetworkManager.ServerTime.Time >= _painkillerUntil;
                return healing && Health < MaxHealth;
            }
        }

        internal bool PainkillerActive => NetworkManager && NetworkManager.ServerTime.Time < _painkillerUntil;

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
            bool antiseptic = _serverHeld.TryGetComponent<AntisepticBottle>(out _);
            bool suture = _serverHeld.TryGetComponent<SutureKit>(out _);
            bool injector = _serverHeld.TryGetComponent<Injector>(out _);
            bool painkiller = _serverHeld.TryGetComponent<Painkiller>(out _);
            float duration = painkiller ? Painkiller.Duration : injector ? Injector.Duration :
                suture ? SutureKit.Duration : antiseptic ? AntisepticBottle.Duration : BandageRoll.Duration;
            if (TreatmentTime < duration) return;
            var spent = _serverHeld;
            _bandageStart.Value = -1;
            ClearHeldReference(spent);
            spent.NetworkObject.Despawn();
            if (painkiller) _painkillerUntil = NetworkManager.ServerTime.Time + 22;
            else _health.Value = (byte)Mathf.Min(MaxHealth,Health+(injector ? 50 : suture ? 30 : antiseptic ? 15 : 40));
        }

        void PoseBandage(LootItem held)
        {
            if (!Treating || !held || !held.IsHeld.Value || held.HeldByClientId.Value != OwnerClientId) return;
            if (held.TryGetComponent<BandageRoll>(out var roll))
            {
                float time = TreatmentTime;
                roll.Wrap(transform,time);
                if (IsOwner && playerController && roll.TryGetWrapFocus(out var point))
                    playerController.FrameBandageWrap(point, BandageRoll.Focus(time));
            }
            else if (held.TryGetComponent<AntisepticBottle>(out var antiseptic)) antiseptic.Apply(transform,TreatmentTime);
            else if (held.TryGetComponent<SutureKit>(out var kit)) kit.Stitch(transform,TreatmentTime);
            else if (held.TryGetComponent<Injector>(out var injector)) injector.Inject(transform,TreatmentTime);
            else if (held.TryGetComponent<Painkiller>(out var painkiller)) painkiller.Take(transform,TreatmentTime);
        }

        internal float BandageFocus => !Treating ? 0 : RightHeldItem && RightHeldItem.TryGetComponent<Painkiller>(out _)
            ? Painkiller.Focus(TreatmentTime) : RightHeldItem && RightHeldItem.TryGetComponent<Injector>(out _)
                ? Injector.Focus(TreatmentTime) : RightHeldItem && RightHeldItem.TryGetComponent<SutureKit>(out _)
                ? SutureKit.Focus(TreatmentTime) : RightHeldItem && RightHeldItem.TryGetComponent<AntisepticBottle>(out _)
                    ? AntisepticBottle.Focus(TreatmentTime) : 0f;
    }
}
