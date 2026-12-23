using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.World
{
    public sealed partial class SeededRoute
    {
        internal readonly HashSet<CemeteryZombie> ActiveZombies = new();

        // Each pair gives a distance along this section and the side of the road.
        // Keep the first bend clear of the starting yard and both service areas.
        static readonly (int z, int side, bool forest)[] Encounters =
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

        void PopulateRoad(RouteBuilder builder, Transform chunk, int section)
        {
            if (section == FirstGraveSection)
                CemeteryZombie.Create(this,chunk,surfaceTemplate,new Vector3(-32,0,RouteLayout.Cemetery+3),90);

            int offset = (section-_origin.Value)*Encounters.Length;
            if (IsServer)
                while (RoadZombies.Count < offset+Encounters.Length) RoadZombies.Add(default);

            var layout = _regions[section / RouteSection.PerBiome][section % RouteSection.PerBiome];
            var terrain = chunk.Find("Driveable terrain").GetComponent<MeshCollider>();
            var props = chunk.Find("Forest and blockout").GetComponent<MeshCollider>();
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
                CemeteryZombie.Create(this,chunk,surfaceTemplate,local,-side*116f,offset+i,forest);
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
    }
}
