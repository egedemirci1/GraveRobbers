using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        const float FlowStart = 1.15f, FlowEnd = 3.55f, PourDuration = 4.55f;
        FuelFiller _pourTarget;
        LootItem _pourCan;
        int _pourAmount, _transferred;
        FuelPourPose _pourPose;

        float PourTime => IsSpawned && _pourStart.Value >= 0
            ? (float)(NetworkManager.ServerTime.Time - _pourStart.Value) : -1f;
        public bool IsPouring => PourTime is >= 0 and < PourDuration;

        void BeginPour(FuelFiller target, int amount)
        {
            _pourTarget = target;
            target.Pourer = this;
            _pourCan = _serverHeld;
            _pourAmount = amount;
            _transferred = 0;
            _pourStart.Value = NetworkManager.ServerTime.Time;
        }

        void TickPour()
        {
            float time = PourTime;
            if (IsOwner && time >= 0 && time < .85f && FuelFiller.Current is FuelFiller port &&
                TryGetComponent(out CharacterController controller) && controller.enabled)
            {
                Vector3 gap = Vector3.ProjectOnPlane(port.transform.position - transform.position, Vector3.up);
                float step = Mathf.Max(0, gap.magnitude - .90f);
                float speed = 1.45f * Mathf.Clamp01(time / .14f) * Mathf.Clamp01((.85f - time) / .18f);
                if (step > .001f) controller.Move(gap.normalized * Mathf.Min(step, speed * Time.deltaTime));
            }
            if (IsServer && _pourStart.Value >= 0)
            {
                if (!_pourTarget || !_pourTarget.Open || !_pourTarget.InReach(transform.position) ||
                    !_pourCan || _serverHeld != _pourCan || !_pourCan.IsHeld.Value ||
                    _pourCan.HeldByClientId.Value != OwnerClientId || SeatedIndex >= 0)
                {
                    EndPour();
                    return;
                }

                // Publish ten updates per second and always transfer the exact remainder.
                float progress = Mathf.InverseLerp(FlowStart, FlowEnd, time);
                int step = Mathf.FloorToInt(progress * 24f);
                int delta = _pourAmount * step / 24 - _transferred;
                if (delta > 0)
                {
                    _transferred += delta;
                    _pourCan.FuelMillilitres.Value -= (ushort)delta;
                    _pourTarget.SetState(true, _pourTarget.Millilitres + delta, false);
                    ApplyFillerClientRpc(true, _pourTarget.Millilitres, false);
                }
                if (time >= PourDuration) EndPour();
            }
            if (_pourPose != null && (!IsPouring || !IsHolding))
                ClearPourPose();
        }

        void EndPour()
        {
            if (_pourTarget && _pourTarget.Pourer == this) _pourTarget.Pourer = null;
            _pourTarget = null;
            _pourCan = null;
            if (IsServer && IsSpawned && _pourStart.Value >= 0) _pourStart.Value = -1;
            ClearPourPose();
        }

        void ClearPourPose()
        {
            _pourPose?.Release();
            _pourPose = null;
        }

        void PresentPour(LootItem can)
        {
            var filler = FuelFiller.Current;
            if (!filler) return;
            _pourPose ??= new FuelPourPose(transform, can);
            float time = PourTime;
            _pourPose.Apply(filler.transform, time, FlowStart, FlowEnd, PourDuration);
        }
    }
}
