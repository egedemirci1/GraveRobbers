using System.Collections.Generic;
using GraveRobbers.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.World
{
    public sealed partial class SeededRoute
    {
        internal readonly HashSet<CemeteryZombie> ActiveZombies = new();
        readonly HashSet<int> _medicalLootSections = new();

        // Each pair gives a distance along this section and the side of the road.
        // Keep the first bend clear of the starting yard and both service areas.
        static readonly (int z,int side)[] NightEncounters = { (260,1) };
        static readonly (int z,int side,bool forest)[] Encounters =
        {
            (10, 1, false), (24, -1, false), (47, 1, true), (92, -1, true),
            (135, 1, false), (202, -1, false), (218, 1, true), (302, -1, false),
            (411, 1, true), (493, -1, false)
        };

        void Awake() => RoadZombies = new NetworkList<ZombieState>();

        internal void AlertZombies(Vector3 source, float range)
        {
            if (!IsServer) return;
            foreach (var zombie in ActiveZombies)
                if (zombie && zombie.isActiveAndEnabled) zombie.Hear(source,range);
        }

        internal void HitCabin(Vector3 point)
        {
            if (IsServer && IsSpawned) CabinHitClientRpc(point);
        }

        [ClientRpc(Delivery = RpcDelivery.Unreliable)]
        void CabinHitClientRpc(Vector3 point)
        {
            var truck = Interaction.PickupVehicle.Current;
            if (!truck) return;
            if (!truck.TryGetComponent(out Interaction.PickupEngineAudio audio))
                audio = truck.gameObject.AddComponent<Interaction.PickupEngineAudio>();
            audio.CabinStrike(point);
        }

        internal void SendParkedTruckPose(Vector3 position, Quaternion rotation, float spin)
        {
            if (IsServer) ParkedTruckPoseClientRpc(position, rotation, spin);
        }

        [ClientRpc]
        void ParkedTruckPoseClientRpc(Vector3 position, Quaternion rotation, float spin)
        {
            if (!IsServer) PickupVehicle.Current?.ApplyRemote(position, rotation, 0f, spin);
        }

        void PopulateRoad(RouteBuilder builder, Transform chunk, int section)
        {
            if (section == FirstGraveSection)
                CemeteryZombie.Create(this,chunk,surfaceTemplate,new Vector3(-32,0,RouteLayout.Cemetery+3),90,section:section);

            // Keep each loop's normal and night slots together. Extending the road
            // must not move live hunters into the next loop's normal encounters.
            int loopStart = Mathf.Max(_origin.Value, section / RouteSection.PerLoop * RouteSection.PerLoop);
            int loopEnd = (section / RouteSection.PerLoop + 1) * RouteSection.PerLoop;
            int slotsPerSection = Encounters.Length + NightEncounters.Length;
            int block = (loopStart - _origin.Value) * slotsPerSection;
            int offset = block + (section - loopStart) * Encounters.Length;
            int nightOffset = block + (loopEnd - loopStart) * Encounters.Length
                + (section - loopStart) * NightEncounters.Length;
            if (IsServer)
            {
                int allSlots = (loopEnd - _origin.Value) * slotsPerSection;
                while (RoadZombies.Count < allSlots) RoadZombies.Add(default);
            }

            var layout = _regions[section / RouteSection.PerBiome][section % RouteSection.PerBiome];
            var terrain = chunk.Find("Driveable terrain").GetComponent<MeshCollider>();
            var props = chunk.Find("Forest and blockout").GetComponent<MeshCollider>();
            PopulateMedicalLoot(builder,chunk,section,layout,terrain,props);
            for (int i=0;i<Encounters.Length;i++)
            {
                var (z,side,forest) = Encounters[i];
                float x = layout.Lane(z,side)+side*6.25f;
                Vector3 local = builder.SurfaceAt(x,z);
                if (forest)
                {
                    local = ForestSpot(local,side);
                    side = local.x < layout.Spine(local.z) ? -1 : 1;
                }
                if (!ClearSpot(local)) local = builder.SurfaceAt(x,z);
                CemeteryZombie.Create(this,chunk,surfaceTemplate,local,-side*116f,offset+i,forest,section);
            }
            for (int i=0;i<NightEncounters.Length;i++)
            {
                var (z,side) = NightEncounters[i];
                Vector3 local = builder.SurfaceAt(layout.Lane(z,side)+side*6.5f,z);
                if (ClearSpot(local))
                    CemeteryZombie.Create(this,chunk,surfaceTemplate,local,-side*116f,nightOffset+i,false,section,true);
            }

            bool ClearSpot(Vector3 point)
            {
                Vector3 at = chunk.TransformPoint(point);
                var ray = new Ray(at+Vector3.up*2.2f,Vector3.down);
                return terrain.Raycast(ray,out var hit,2.4f) && hit.normal.y > .8f &&
                    !props.Raycast(ray,out _,2.1f);
            }


            Vector3 ForestSpot(Vector3 fallback, int preferred)
            {
                Vector3 best = fallback;
                float score = float.MaxValue;
                foreach (Vector3 tree in builder.TreeBases)
                {
                    float dz = Mathf.Abs(tree.z-fallback.z);
                    if (dz > 20) continue;
                    int side = tree.x < layout.Spine(tree.z) ? -1 : 1;
                    float lane = layout.Lane(tree.z,side);
                    float distance = (tree.x-lane)*side;
                    if (distance < 11 || distance > 25) continue;
                    // Stand on the road-facing side of the tree, clear of the lower branches.
                    Vector3 point = builder.SurfaceAt(tree.x-side*3.8f,tree.z);
                    float cost = dz + 2*Mathf.Abs(distance-17) + (side == preferred ? 0 : 6);
                    if (cost >= score || !ClearSpot(point)) continue;
                    bool blocked = false;
                    foreach (var other in builder.TreeBases)
                    {
                        if ((other-point).sqrMagnitude >= 3.6f*3.6f) continue;
                        blocked = true;
                        break;
                    }
                    if (blocked) continue;
                    best = point;
                    score = cost;
                }
                if (score < float.MaxValue) return best;
                return builder.SurfaceAt(fallback.x+preferred*6.5f,fallback.z);
            }
        }
        void PopulateMedicalLoot(RouteBuilder builder,Transform chunk,int section,RouteLayout layout,
            MeshCollider terrain,MeshCollider props)
        {
            if (!IsServer || !layout.Section.HasCemetery || _medicalLootSections.Contains(section)) return;
            int kind = (section/2)%5;
            GameObject prefab = null;
            foreach (var entry in NetworkManager.NetworkConfig.Prefabs.Prefabs)
            {
                if (!entry.Prefab) continue;
                bool matches = kind switch
                {
                    0 => entry.Prefab.TryGetComponent<BandageRoll>(out _),
                    1 => entry.Prefab.TryGetComponent<AntisepticBottle>(out _),
                    2 => entry.Prefab.TryGetComponent<SutureKit>(out _),
                    3 => entry.Prefab.TryGetComponent<Injector>(out _),
                    _ => entry.Prefab.TryGetComponent<Painkiller>(out _)
                };
                if (matches) { prefab = entry.Prefab; break; }
            }
            if (!prefab || !TryMedicalPosition(builder,chunk,layout,terrain,props,out Vector3 point)) return;
            var instance = Instantiate(prefab);
            var item = instance.GetComponent<LootItem>();
            var network = instance.GetComponent<NetworkObject>();
            var box = instance.GetComponent<BoxCollider>();
            if (!item || !network || !box) { Destroy(instance); return; }
            float bottom = box.center.y-box.size.y*.5f;
            var rotation = Quaternion.Euler(0,chunk.eulerAngles.y,0);
            item.PlaceAt(point+Vector3.up*(-bottom),rotation);
            network.Spawn(true);
            _medicalLootSections.Add(section);
        }

        static bool TryMedicalPosition(RouteBuilder builder,Transform chunk,RouteLayout layout,
            MeshCollider terrain,MeshCollider props,out Vector3 position)
        {
            int[] rows = { 342,352,332,362,320 };
            float[] offsets = { 8.5f,10.5f,12.5f };
            foreach (int z in rows)
            foreach (int side in new[] { -1,1 })
            foreach (float offset in offsets)
            {
                Vector3 local = builder.SurfaceAt(layout.Lane(z,side)+side*offset,z);
                Vector3 at = chunk.TransformPoint(local)+Vector3.up*1.8f;
                var ray = new Ray(at,Vector3.down);
                if (!terrain.Raycast(ray,out var hit,2.1f) || hit.normal.y < .75f || props.Raycast(ray,out _,1.7f)) continue;
                position = hit.point;
                return true;
            }
            position = default;
            return false;
        }


    }
}
