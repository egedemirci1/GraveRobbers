using GraveRobbers.World;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    /// <summary>
    /// Server-spawns loot when the session starts.
    /// Prefabs must already be on the NetworkManager NetworkPrefabsList (setup menu).
    /// </summary>
    public class LootSpawner : MonoBehaviour
    {
        [SerializeField] GameObject[] lootPrefabs;
        [SerializeField] Vector3[] spawnPositions;

        NetworkManager _nm;
        MeleeRange _melee;

        void Awake()
        {
            if (gameObject.scene.name!=GameScenes.Gameplay) return;
            var manager = FindAnyObjectByType<NetworkManager>();
            if (!manager) return;
            _melee = manager.gameObject.AddComponent<MeleeRange>();
            _melee.Register(manager);
        }

        void Start()
        {
            _nm = FindAnyObjectByType<NetworkManager>();
            if (_nm == null)
            {
                Debug.LogError("LootSpawner: NetworkManager not found.");
                return;
            }

            _nm.OnServerStarted += SpawnAll;
            if (_nm.IsServer) SpawnAll();
        }

        void OnDestroy()
        {
            if (_nm != null)
                _nm.OnServerStarted -= SpawnAll;
        }

        void SpawnAll()
        {
            if (_nm == null || !_nm.IsServer)
                return;

            if (lootPrefabs == null || lootPrefabs.Length == 0 || spawnPositions == null)
                return;

            // Slot zero keeps the original prop beside the fuel can.
            var samples = new GameObject[spawnPositions.Length];
            var route = SeededRoute.Current;
            bool useRacks = gameObject.scene.name == GameScenes.Gameplay && route && route.gameObject.scene == gameObject.scene;
            if (useRacks)
            {
                DepartureYard.StockEquipment(route.transform);
                foreach (var entry in _nm.NetworkConfig.Prefabs.Prefabs)
                {
                    if (!entry.Prefab || !entry.Prefab.TryGetComponent<RouteMapProp>(out _)) continue;
                    var map = Instantiate(entry.Prefab);
                    DepartureYard.StockMap(route.transform, map.GetComponent<LootItem>());
                    map.GetComponent<NetworkObject>().Spawn(true);
                    break;
                }
                foreach (var entry in _nm.NetworkConfig.Prefabs.Prefabs)
                {
                    if (!entry.Prefab || !entry.Prefab.TryGetComponent<BandageRoll>(out _)) continue;
                    for (int i = 0; i < 4; i++)
                    {
                        var roll = Instantiate(entry.Prefab);
                        DepartureYard.StockBandage(route.transform, roll.GetComponent<LootItem>(), i);
                        roll.GetComponent<NetworkObject>().Spawn(true);
                    }
                    break;
                }
                foreach (var entry in _nm.NetworkConfig.Prefabs.Prefabs)
                {
                    if (!entry.Prefab || !entry.Prefab.TryGetComponent<AntisepticBottle>(out _)) continue;
                    for (int i=0;i<2;i++)
                    {
                        var bottle = Instantiate(entry.Prefab);
                        DepartureYard.StockAntiseptic(route.transform,bottle.GetComponent<LootItem>(),i);
                        bottle.GetComponent<NetworkObject>().Spawn(true);
                    }
                    break;
                }
                foreach (var entry in _nm.NetworkConfig.Prefabs.Prefabs)
                {
                    if (!entry.Prefab || !entry.Prefab.TryGetComponent<SutureKit>(out _)) continue;
                    var kit = Instantiate(entry.Prefab);
                    DepartureYard.StockSuture(route.transform,kit.GetComponent<LootItem>());
                    kit.GetComponent<NetworkObject>().Spawn(true);
                    break;
                }
                foreach (var entry in _nm.NetworkConfig.Prefabs.Prefabs)
                {
                    if (!entry.Prefab || !entry.Prefab.TryGetComponent<Injector>(out _)) continue;
                    var syringe = Instantiate(entry.Prefab);
                    DepartureYard.StockInjector(route.transform,syringe.GetComponent<LootItem>());
                    syringe.GetComponent<NetworkObject>().Spawn(true);
                    break;
                }
                foreach (var entry in _nm.NetworkConfig.Prefabs.Prefabs)
                {
                    if (!entry.Prefab || !entry.Prefab.TryGetComponent<Painkiller>(out _)) continue;
                    var pills = Instantiate(entry.Prefab);
                    DepartureYard.StockPainkiller(route.transform,pills.GetComponent<LootItem>());
                    pills.GetComponent<NetworkObject>().Spawn(true);
                    break;
                }
                _melee.Stock(route.transform);
            }
            if (gameObject.scene.name == GameScenes.Gameplay)
            {
                foreach (var entry in _nm.NetworkConfig.Prefabs.Prefabs)
                {
                    if (!entry.Prefab || !entry.Prefab.TryGetComponent(out Heirloom item)) continue;
                    int slot = item.PrototypeSlot;
                    if (slot > 0 && slot < samples.Length) samples[slot] = entry.Prefab;
                }
            }
            for (int i = 0; i < spawnPositions.Length; i++)
            {
                GameObject prefab = lootPrefabs[i % lootPrefabs.Length];
                if (prefab == null)
                    continue;
                if (samples[i] && prefab.name is "Loot_Small" or "Loot_Medium" or "Loot_Large")
                    prefab = samples[i];

                GameObject instance = Instantiate(prefab, spawnPositions[i], Quaternion.identity);
                var netObj = instance.GetComponent<NetworkObject>();
                if (netObj == null)
                {
                    Destroy(instance);
                    continue;
                }

                if (useRacks && instance.TryGetComponent(out LootItem loot))
                    DepartureYard.StockSample(route.transform, loot, i);
                netObj.Spawn(true);
            }
            if (useRacks) route.RestoreStationItems(_melee.Session);
        }

#if UNITY_EDITOR
        public void EditorConfigure(GameObject[] prefabs, Vector3[] positions)
        {
            lootPrefabs = prefabs;
            spawnPositions = positions;
        }
#endif
    }
}
