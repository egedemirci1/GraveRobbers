using GraveRobbers.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        enum StopAction : byte { Refuel, Continue, Finish }
        int _region = -1;
        float _regionUntil, _confirmUntil;
        string _regionName, _regionInfo;

        bool ShowRouteInfo()
        {
            var route = SeededRoute.Current;
            if (!route || !route.IsSpawned || route.Seed == 0) return false;
            if (route.Failed)
            {
                _prompt.Show("EKİP DÜŞTÜ", null, "Görev başarısız · Ana menüye dönülüyor…");
                return true;
            }
            if (route.Finished)
            {
                _prompt.Show("YOLCULUK TAMAMLANDI", null, $"Döngü {route.Loop}   ·   Ana menüye dönülüyor…");
                return true;
            }
            if (SeatedIndex < 0 || !PickupVehicle.Current) return false;
            var position = PickupVehicle.Current.transform.position;
            int index = route.SectionAt(position);
            int region = index / RouteSection.PerBiome;
            if (region != _region)
            {
                _region = region;
                _regionName = route.Title(index);
                _regionInfo = $"Döngü {index / RouteSection.PerLoop + 1}   ·   Bölge {region % 5 + 1} / 5";
                _regionUntil = Time.unscaledTime + 3f;
            }
            if (_driving && route.AtStation(out bool final))
            {
                var tank = FuelFiller.Current;
                if (!tank) return false;
                var kb = Keyboard.current;
                bool full = tank.Millilitres == tank.CapacityMl;
                bool stopped = PickupVehicle.Current.GetComponent<Rigidbody>().linearVelocity.sqrMagnitude < .64f;
                string title = final ? "DÖNGÜ SONU" : "YAKIT İSTASYONU";
                if (!stopped)
                {
                    _prompt.Show(title, null, "İkmal için dur");
                    return true;
                }
                if (final && kb != null && kb.nKey.wasPressedThisFrame)
                {
                    if (route.Done(false))
                    {
                        if (Time.unscaledTime < _confirmUntil) RequestStopServerRpc(StopAction.Finish, route.Loop);
                        else _confirmUntil = Time.unscaledTime + 3f;
                    }
                }
                else if (final && kb != null && kb.yKey.wasPressedThisFrame)
                    RequestStopServerRpc(StopAction.Continue, route.Loop);
                else if (kb != null && kb.fKey.wasPressedThisFrame)
                    RequestStopServerRpc(StopAction.Refuel, route.Loop);
                string reading = final ? !route.Done(false) ? "Y · Devam et    M · Kayıp Saat rotası" : Time.unscaledTime < _confirmUntil ?
                    "N  ·  Ekip için bitirmeyi onayla" : "Y  ·  Devam et      N  ·  Bitir" :
                    $"Depo   {tank.Millilitres / 1000f:0.#} / {tank.CapacityMl / 1000} L";
                if (final && !route.Done(false)) title = "FİNAL İÇİN KAYIP SAAT GEREKLİ";
                else if (final && Time.unscaledTime < _confirmUntil)
                    title = "İKİ SAAT DE YANINIZDA MI?";
                _prompt.Show(title, "F", full ? "Kaydet" : "Doldur ve kaydet",
                    null, reading, tank.Fraction);
                return true;
            }
            if (Time.unscaledTime >= _regionUntil) return false;
            _prompt.Show(_regionName, null, _regionInfo);
            return true;
        }

        [ServerRpc]
        void RequestStopServerRpc(StopAction action, int loop)
        {
            var route = SeededRoute.Current;
            var seats = VehicleSeatRig.Seats;
            if (!route || loop != route.Loop || InTransit || _leaving >= 0 || seats == null ||
                SeatedIndex < 0 || SeatedIndex >= seats.Length || !seats[SeatedIndex].IsDriverSeat ||
                VehicleSeatRig.IndexOf(OwnerClientId) != SeatedIndex ||
                !route.AtStation(out bool final) || !_trackingFuel || _driveSpeed > 1.5f) return;
            var tank = FuelFiller.Current;
            if (!tank || tank.Pourer) return;
            if (action == StopAction.Refuel || (final && action == StopAction.Continue))
            {
                if (tank.Millilitres < tank.CapacityMl)
                {
                    tank.SetState(false, tank.CapacityMl, false);
                    ApplyFillerClientRpc(false, tank.Millilitres, false);
                }
                route.SaveStation();
            }
            if (final && (action == StopAction.Continue || action == StopAction.Finish))
                route.Decide(action == StopAction.Continue);
        }
    }
}
