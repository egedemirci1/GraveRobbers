using GraveRobbers.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.World
{
    public sealed partial class SeededRoute
    {
        const string SavedJobs = "GraveRobbers.Route.v1.Jobs";
        bool freshTrip;
        internal bool StartsOnFoot => freshTrip;

        internal enum Step { Travel, Dig, Coffin, Chest, Opening, Collect, Done }

        void ResetJobs(bool resume)
        {
            freshTrip = !resume;
            completedJobs.Value = resume ? (byte)(PlayerPrefs.GetInt(SavedJobs,0)&3) : (byte)0;
            oldWatch.Value = silverWatch.Value = default;
        }

        internal void RegisterWatch(int plot, NetworkObject watch)
        {
            if (!IsServer || !watch || !watch.IsSpawned) return;
            if (watch.TryGetComponent<LootItem>(out var loot)) loot.RewardPlot = plot;
            if (plot == 0) oldWatch.Value = watch;
            if (plot == 2) silverWatch.Value = watch;
        }

        // Match the actual payout, never a similar watch from the departure racks.
        internal void CollectWatch(NetworkObject item)
        {
            if (!IsServer || !item || !item.IsSpawned) return;
            if (oldWatch.Value.TryGet(out var first,NetworkManager) && first == item)
                completedJobs.Value |= 1;
            if (silverWatch.Value.TryGet(out var second,NetworkManager) && second == item)
                completedJobs.Value |= 2;
        }

        internal bool Done(bool side) => (completedJobs.Value & (side ? 2 : 1)) != 0;

        internal Step Objective(bool side,Vector3 player,out Vector3 goal,out int hits)
        {
            int plot = side ? 2 : 0;
            hits = GraveHits(plot);
            goal = transform.TransformPoint(Vector3.forward*RouteLayout.End + GravePit.Center(plot));
            if (Done(side)) return Step.Done;
            var reference = side ? silverWatch.Value : oldWatch.Value;
            if (reference.TryGet(out var item,NetworkManager) && item && item.TryGetComponent<LootItem>(out _))
            {
                goal = item.transform.position;
                return Step.Collect;
            }
            if (Vector3.Distance(player,goal)>36f) return Step.Travel;
            if (hits < DigSite.RequiredHits) return Step.Dig;
            if (!NetworkManager.TryGetComponent<MeleeRange>(out var range) || !range.Session ||
                !range.Session.IsSpawned || range.Session.Opened(plot)==0) return Step.Coffin;
            return range.Session.Started(plot)>0 ? Step.Opening : Step.Chest;
        }

        internal RouteLayout MapSection(int offset)
        {
            int index = _origin.Value+offset;
            return _regions.TryGetValue(index/RouteSection.PerBiome,out var layouts)
                ? layouts[index%RouteSection.PerBiome] : null;
        }
    }
}
