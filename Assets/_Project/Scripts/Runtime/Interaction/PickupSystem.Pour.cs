using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal static class FuelFlow
    {
        public const float Start = 1.85f, Stop = 2.95f, Flight = .11f;
        public const float DropOne = Stop + .05f, DropTwo = Stop + .125f;
        public const float Finished = DropTwo + Flight;
        const float Rise = .22f, Fall = .26f;
        const float Area = Stop - Start - (Rise + Fall) * .5f;

        public static float Rate(float t) =>
            Mathf.Clamp01(Mathf.Min((t - Start) / Rise, (Stop - t) / Fall));

        // Integrate the trapezoidal rate at the tank, after the liquid's flight.
        public static int Delivered(float t, int amount)
        {
            if (t <= Start + Flight) return 0;
            if (t >= Finished) return amount;
            int drops = Mathf.Min(2, amount - 1);
            int stream = amount - drops;
            if (t >= Stop + Flight)
                return stream + (drops == 2 && t >= DropOne + Flight ? 1 : 0);

            float elapsed = t - Flight - Start;
            float remaining = Stop - Start - elapsed;
            float area = elapsed < Rise ? elapsed * elapsed / (2 * Rise)
                : remaining < Fall ? Area - remaining * remaining / (2 * Fall)
                : elapsed - Rise * .5f;
            return Mathf.Clamp(Mathf.FloorToInt(stream * area / Area), 0, stream);
        }
    }

    public partial class PickupSystem
    {
        const float TiltEnd = 1.15f, ReturnStart = 3.55f, PourDuration = 4.55f;
        float _nextPourUpdate;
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
            _nextPourUpdate = 0;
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

                // Limit network traffic during the stream but publish each landing at the end.
                int delta = FuelFlow.Delivered(time, _pourAmount) - _transferred;
                if (time < _nextPourUpdate && time < FuelFlow.Stop + FuelFlow.Flight) delta = 0;
                if (delta > 0)
                {
                    _nextPourUpdate = time + .1f;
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
            _pourPose.Apply(filler.transform, time, TiltEnd, ReturnStart, PourDuration);
        }
    }
}
