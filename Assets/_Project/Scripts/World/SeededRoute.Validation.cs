using System.Collections.Generic;
using GraveRobbers.Interaction;
using UnityEngine;

namespace GraveRobbers.World
{
    public sealed partial class SeededRoute
    {
        readonly Dictionary<int, RouteLayout[]> _regions = new();
        RouteReport _report;
        int _nextSection;
        bool _blocked;

        RouteReport BeginValidation(int seed)
        {
            var report = new RouteReport();
            var truck = GameObject.Find("pickup");
            var tank = truck ? truck.GetComponentInChildren<FuelFiller>(true) : null;
            if (!tank || !Configured() || seed <= 0)
            {
                report.Error = "Check pickup/FuelFiller, route materials, biomes and positive seed";
                return report;
            }
            // The Prototype spawn is 29 m behind the route. Keep the plan identical
            // on resume, late join and preview, regardless of the truck's live pose.
            report.Budget = Mathf.Min(tank.RouteBudget(true) - 32,
                tank.RouteBudget(false) - (RouteLayout.End - RouteLayout.Station));
            report.Mix(seed);
            foreach (var biome in biomes)
            {
                report.Mix(biome.curves.GetHashCode());
                report.Mix(biome.grades.GetHashCode());
            }
            return report;
        }

        public RouteReport ValidateSeed(int seed, int loop = 1)
        {
            var report = BeginValidation(seed);
            if (loop < 1 || loop > int.MaxValue / RouteSection.PerLoop) report.Error = "Invalid loop";
            if (report.Error != null) return report;
            var layouts = new RouteLayout[RouteSection.PerBiome];
            int end = loop * RouteSection.PerLoop;
            for (int i = end - RouteSection.PerLoop; i < end; i += RouteSection.PerBiome)
                if (!RouteGraph.Region(seed, i, biomes, report, layouts)) break;
            return report;
        }

        void ResetPlan()
        {
            _regions.Clear();
            _report = null;
            _blocked = false;
        }

        bool Block(string reason)
        {
            if (!_blocked) Debug.LogError($"[Route] Seed {Seed} blocked. {reason}", this);
            _blocked = true;
            return false;
        }

        bool Prepare(int seed, int loop)
        {
            if (_blocked) return false;
            if (_report == null)
            {
                _report = BeginValidation(seed);
                if (_report.Error != null) return Block(_report.Error);
                _nextSection = Application.isPlaying ? _origin.Value : previewRegion * RouteSection.PerBiome;
            }
            int end = Application.isPlaying ? loop * RouteSection.PerLoop : (previewRegion + 1) * RouteSection.PerBiome;
            while (_nextSection < end)
            {
                var layouts = new RouteLayout[RouteSection.PerBiome];
                if (!RouteGraph.Region(seed, _nextSection, biomes, _report, layouts)) return Block(_report.Error);
                _regions.Add(_nextSection / RouteSection.PerBiome, layouts);
                _nextSection += RouteSection.PerBiome;
            }
            if (!Application.isPlaying) return true;
            ulong stamp = ((ulong)loop << 32) | _report.Signature;
            if (IsServer)
            {
                if (_planStamp.Value != stamp) _planStamp.Value = stamp;
                return true;
            }
            if ((_planStamp.Value >> 32) != (uint)loop) return false;
            return _planStamp.Value == stamp || Block("Host and client route plans differ");
        }
    }
}
