using System;
using System.Collections.Generic;
using GraveRobbers.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class LootItem
    {
        internal string StationSlot;
        internal int RewardPlot = -1;
    }

    public sealed partial class MeleeSession
    {
        internal void RestorePlots(int mask, int covers, int skills)
        {
            if (!IsServer) return;
            for (int i=0; i<paid.Length; i++)
            {
                paid[i] = (mask & (1 << i)) != 0;
                if (paid[i] || (covers & (1 << i)) != 0) Cover(i).Value = .001;
                if (paid[i]) Chest(i).Value = .001;
            }
            seal.Value = paid[0];
            unlocked.Value = paid[1] || (skills & 1) != 0;
            lunge.Value = paid[2] || (skills & 2) != 0;
            if ((skills & 4) != 0) yardAxe.Value = .001;
            if ((skills & 8) != 0) yardSword.Value = .001;
            quake.Value = paid[3];
            harvest.Value = paid[4];
            extraPaid.Value = paid[5];
        }

        internal bool RewardIssued(int i) => paid[i];
        internal int StationSkills => (Unlocked ? 1 : 0) | (LungeUnlocked ? 2 : 0) |
            (Unlocked && YardStart(1)>0 ? 4 : 0) | (LungeUnlocked && YardStart(2)>0 ? 8 : 0);
    }
}

namespace GraveRobbers.World
{
    public sealed partial class SeededRoute
    {
        const string CargoKey = "GraveRobbers.Route.v2.Cargo";
        const int GeneratorVersion = 1;
        readonly HashSet<string> soldSlots = new();
        StationData pendingStation;
        int soldPlots;

        [Serializable]
        sealed class StationData
        {
            public int version, seed, region, tank, paid, covers, sold, skills;
            public int[] hits = new int[GravePit.Count];
            public List<string> removed = new();
            public List<Load> cargo = new();
        }

        [Serializable]
        sealed class Load
        {
            public string slot;
            public uint prefab;
            public int plot, fuel, magazine, reserve;
            public Vector3 position;
            public Quaternion rotation;
        }

        internal bool TryRecordSale(LootItem item, int amount)
        {
            if (!IsServer || Finished || Failed || !item || !item.IsSpawned || amount <= 0 ||
                item.RewardPlot < -1 || item.RewardPlot >= GravePit.Count) return false;
            int bit = item.RewardPlot < 0 ? 0 : 1 << item.RewardPlot;
            if ((soldPlots & bit) != 0 || soldSlots.Contains(item.StationSlot)) return false;
            if (!string.IsNullOrEmpty(item.StationSlot)) soldSlots.Add(item.StationSlot);
            soldPlots |= bit;
            _teamFunds.Value = (int)Math.Min(int.MaxValue, (long)_teamFunds.Value + amount);
            return true;
        }

        void SaveStationItems(int region)
        {
            var truck = PickupVehicle.Current.transform;
            var data = new StationData
            {
                version = GeneratorVersion, seed = Seed, region = region,
                tank = FuelFiller.Current.Millilitres, sold = soldPlots
            };
            data.removed.AddRange(soldSlots);
            var session = NetworkManager.GetComponent<MeleeRange>()?.Session;
            if (session && session.IsSpawned) data.skills = session.StationSkills;
            for (int i=0; i<GravePit.Count; i++)
            {
                data.hits[i] = GraveHits(i);
                if (!session || !session.IsSpawned) continue;
                if (session.Opened(i) != 0) data.covers |= 1 << i;
                if (session.RewardIssued(i)) data.paid |= 1 << i;
            }
            foreach (var net in NetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (!net.TryGetComponent<LootItem>(out var item) || item.Armed) continue;
                var center = item.CarryBox ? item.CarryBox.bounds.center : item.transform.position;
                if (item.IsHeld.Value || !CargoBed.Contains(center))
                {
                    // An unclaimed payout stays available in its chest in the next region.
                    if (item.RewardPlot >= 0) data.paid &= ~(1 << item.RewardPlot);
                    continue;
                }
                data.cargo.Add(new Load
                {
                    slot = item.StationSlot, prefab = net.PrefabIdHash, plot = item.RewardPlot,
                    position = truck.InverseTransformPoint(item.transform.position),
                    rotation = Quaternion.Inverse(truck.rotation) * item.transform.rotation,
                    fuel = item.FuelMillilitres.Value, magazine = item.MagazineAmmo.Value,
                    reserve = item.ReserveAmmo.Value
                });
            }
            PlayerPrefs.SetString(CargoKey, JsonUtility.ToJson(data));
        }

        void ReadStationItems(bool resume, int seed, int region)
        {
            pendingStation = null;
            soldSlots.Clear();
            soldPlots = 0;
            if (!resume) return;
            var data = new StationData();
            if (PlayerPrefs.HasKey(CargoKey))
            {
                try
                {
                    var saved = JsonUtility.FromJson<StationData>(PlayerPrefs.GetString(CargoKey));
                    if (saved != null && saved.version == GeneratorVersion && saved.seed == seed &&
                        saved.region == region && saved.hits?.Length == GravePit.Count &&
                        saved.removed != null && saved.cargo != null) data = saved;
                    else Debug.LogWarning("İstasyon yükü bu rota sürümüyle eşleşmiyor.");
                }
                catch (ArgumentException error) { Debug.LogWarning(error.Message); }
            }
            soldSlots.UnionWith(data.removed);
            soldPlots = data.sold;
            data.paid |= soldPlots | (Done(false) ? 1 : 0) | (Done(true) ? 4 : 0);
            for (int i=0; i<GravePit.Count; i++)
            {
                int hits = ((data.paid | data.covers) & (1 << i)) != 0
                    ? DigSite.RequiredHits : Mathf.Clamp(data.hits[i],0,DigSite.RequiredHits);
                if (i == 0) _firstGraveHits.Value = (byte)hits;
                else _otherGraveHits.Value |= (uint)hits << ((i-1)*4);
            }
            pendingStation = data;
            if (data.version == GeneratorVersion && FuelFiller.Current)
                FuelFiller.Current.SetState(false,data.tank,true);
        }

        internal void RestoreStationItems(MeleeSession session)
        {
            var data = pendingStation;
            if (!IsServer || data == null) return;
            pendingStation = null;
            if (session) session.RestorePlots(data.paid,data.covers,data.skills);
            PickupVehicle.Ensure();
            if (!PickupVehicle.Current) return;
            var truck = PickupVehicle.Current.transform;
            var stock = new Dictionary<string,LootItem>();
            foreach (var net in NetworkManager.SpawnManager.SpawnedObjectsList)
                if (net.TryGetComponent<LootItem>(out var item) && !string.IsNullOrEmpty(item.StationSlot))
                    stock[item.StationSlot] = item;
            foreach (string slot in soldSlots)
                if (stock.TryGetValue(slot,out var sold) && sold.TryGetComponent<Heirloom>(out _))
                    sold.NetworkObject.Despawn(true);

            int restoredPlots = soldPlots;
            foreach (var load in data.cargo)
            {
                if (load == null || soldSlots.Contains(load.slot) || load.plot < -1 ||
                    load.plot >= GravePit.Count || (load.plot >= 0 && (restoredPlots & (1 << load.plot)) != 0))
                    continue;
                Vector3 point = truck.TransformPoint(load.position);
                Quaternion rotation = truck.rotation * load.rotation;
                LootItem item = null;
                if (!string.IsNullOrEmpty(load.slot))
                    stock.TryGetValue(load.slot,out item);
                else
                    foreach (var entry in NetworkManager.NetworkConfig.Prefabs.Prefabs)
                    {
                        if (!entry.Prefab || !entry.Prefab.TryGetComponent<LootItem>(out var prefab) ||
                            entry.Prefab.GetComponent<NetworkObject>().PrefabIdHash != load.prefab) continue;
                        item = Instantiate(prefab,point,rotation);
                        item.NetworkObject.Spawn(true);
                        break;
                    }
                if (!item || item.NetworkObject.PrefabIdHash != load.prefab)
                {
                    Debug.LogWarning($"Kasa eşyası bulunamadı ({load.slot}, {load.prefab}).");
                    continue;
                }
                item.PlaceAt(point,rotation);
                item.FuelMillilitres.Value = (ushort)load.fuel;
                item.MagazineAmmo.Value = (ushort)load.magazine;
                item.ReserveAmmo.Value = (ushort)load.reserve;
                if (load.plot >= 0)
                {
                    restoredPlots |= 1 << load.plot;
                    RegisterWatch(load.plot,item.NetworkObject);
                }
            }
        }
    }
}
