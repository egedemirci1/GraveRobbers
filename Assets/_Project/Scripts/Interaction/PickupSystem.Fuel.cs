using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        FuelFiller _lookFiller;

        void UpdateFillerTarget(RaycastHit hit)
        {
            var filler = FuelFiller.Current;
            _lookFiller = filler && rayOrigin && SeatedIndex < 0 && filler.InReach(transform.position)
                && (IsPouring || filler.AimedAt(rayOrigin, hit)) ? filler : null;
        }

        [ServerRpc]
        void RequestFillerServerRpc(bool fill, bool expectedOpen)
        {
            var filler = FuelFiller.Current;
            if (!filler || filler.Pourer || filler.Moving || filler.Open != expectedOpen || InTransit ||
                SeatedIndex >= 0 || !filler.InReach(transform.position)) return;

            int volume = filler.Millilitres;
            if (fill)
            {
                if (!filler.Open || !_serverHeld || !_serverHeld.fuelCan ||
                    !_serverHeld.IsHeld.Value || _serverHeld.HeldByClientId.Value != OwnerClientId) return;
                int amount = Mathf.Min(filler.CapacityMl - volume, _serverHeld.FuelMillilitres.Value);
                if (amount <= 0) return;
                BeginPour(filler, amount);
                return;
            }
            if (_serverHeld && !_serverHeld.OneHanded && !_serverHeld.fuelCan) return;
            filler.SetState(!filler.Open, volume, false);
            ApplyFillerClientRpc(filler.Open, volume, false);
        }

        [ClientRpc]
        void ApplyFillerClientRpc(bool open, int millilitres, bool snap, ClientRpcParams target = default)
        {
            if (!IsServer) FuelFiller.Current?.SetState(open, millilitres, snap);
        }

        void SendFillerSnapshot(ulong clientId)
        {
            var filler = FuelFiller.Current;
            if (!filler) return;
            ApplyFillerClientRpc(filler.Open, filler.Millilitres, true, new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = new[] { clientId } }
            });
        }
    }
}
