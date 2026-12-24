using GraveRobbers.Interaction;
using UnityEngine;

namespace GraveRobbers.World
{
    public sealed partial class SeededRoute
    {
        byte _storyLampStage;
        float _storyLampPulseAt = -1;

        enum WatchState : byte { Unfound, Missing, Sold, Present }

        WatchState LocateWatch(bool silver)
        {
            int plot = silver ? 2 : 0;
            if ((soldPlots & (1 << plot)) != 0) return WatchState.Sold;
            if (!Done(silver)) return WatchState.Unfound;
            var reference = silver ? silverWatch.Value : oldWatch.Value;
            if (!reference.TryGet(out var net, NetworkManager) || !net || !net.IsSpawned ||
                !net.TryGetComponent<LootItem>(out var watch) || watch.RewardPlot != plot)
                return WatchState.Missing;

            if (!watch.IsHeld.Value)
            {
                var center = watch.CarryBox ? watch.CarryBox.bounds.center : watch.transform.position;
                return CargoBed.Contains(center) ? WatchState.Present : WatchState.Missing;
            }

            if (!NetworkManager.ConnectedClients.TryGetValue(watch.HeldByClientId.Value, out var owner) ||
                !owner.PlayerObject || !owner.PlayerObject.TryGetComponent<PickupSystem>(out var player) ||
                player.IsDead || (player.LeftHeldItem != watch && player.RightHeldItem != watch))
                return WatchState.Missing;
            return (player.transform.position - PickupVehicle.Current.transform.position).sqrMagnitude <= 36f
                ? WatchState.Present : WatchState.Missing;
        }

        // Freeze both outcomes in the existing replicated byte when the driver confirms.
        byte ResolveEnding() => (byte)((int)LocateWatch(false) | ((int)LocateWatch(true) << 2));

        bool SilentEnding => _ending.Value == 15;
        internal string EndingTitle => SilentEnding ? "SON DURAK   /   SESSİZLİK" : "SON DURAK   /   GECE HATTI";
        internal string EndingText => SilentEnding
            ? "İki saat birlikte vurdu. Çan sustu."
            : "Saatler buluşmadı. Santral yine arıyor.";

        static string Status(WatchState state) => state switch
        {
            WatchState.Present => "yanınızda",
            WatchState.Sold => "satıldı",
            WatchState.Missing => "yanınızda değil",
            _ => "bulunmadı"
        };

        internal string EndingDetails =>
            $"Kararmış saat — {Status((WatchState)(_ending.Value & 3))}    Gümüş saat — {Status((WatchState)(_ending.Value >> 2))}";

        void TickStoryWorld()
        {
            if (!_yardLamp || !PickupVehicle.Current) return;
            byte stage = (byte)((Done(false) ? 1 : 0) | (Done(true) ? 2 : 0));
            Vector3 vehicle = transform.InverseTransformPoint(PickupVehicle.Current.transform.position);
            if (stage > _storyLampStage && Mathf.Abs(vehicle.z) < 18)
            {
                _storyLampStage = stage;
                _storyLampPulseAt = Time.time;
            }
            if (_storyLampStage == 0) return;

            float age = _storyLampPulseAt < 0 ? 10 : Time.time-_storyLampPulseAt;
            float flash = age < 3.2f ? (Mathf.Sin(age*8.2f)>-.12f ? 1.8f : .16f) : .52f;
            Color amber = new(.68f,.32f,.09f);
            Color cold = new(.12f,.42f,.58f);
            Color tint = (_storyLampStage & 2) != 0
                ? Color.Lerp(amber,cold,.5f+.5f*Mathf.Sin(age*2.4f)) : amber;
            _yardLamp.SetColor("_EmissionColor",tint*flash);
        }
    }
}
