using UnityEngine;

namespace GraveRobbers.World
{
    public sealed class RouteReport
    {
        public string Error;
        public int Retried, Fallbacks, Forks;
        public float MinWidth = 2 * RouteLayout.HalfWidth, MaxGrade, MinRadius = float.PositiveInfinity;
        public float Longest, Budget;
        public uint Signature = 2166136261u;

        internal void Mix(int value) => Signature = unchecked((Signature ^ (uint)value) * 16777619u);
    }

    // Each section has one entrance and one exit. Parallel edges rejoin before
    // any stop, so summing the longer edge covers every combination of forks.
    internal static class RouteGraph
    {
        public const int Fallback = 4;
        const float Width = 2 * RouteLayout.HalfWidth;

        struct Edge
        {
            public float Length, MaxSlope, MaxCurvature, MaxGrade;
        }

        static bool Trace(RouteLayout road, int side, out Edge edge)
        {
            edge = default;
            float x = road.Lane(0, side), y = road.LaneHeight(0, side);
            if (x != 0 || y != 0) return false;
            float previous = 0;
            for (int z = 1; z <= RouteLayout.End; z++)
            {
                float nx = road.Lane(z, side), ny = road.LaneHeight(z, side);
                float dx = nx - x, dy = ny - y;
                if ((z == 1 || z == RouteLayout.End) && (dx != 0 || dy != 0)) return false;
                float run = Mathf.Sqrt(1 + dx * dx);
                float grade = Mathf.Abs(dy) / run;
                if (!(Width >= 6 * run && grade <= .12f && Mathf.Abs(nx) < 115)) return false;
                // Circumcircle through consecutive horizontal samples one metre apart in Z.
                float sum = previous + dx;
                float curvature = 2 * Mathf.Abs(dx - previous) /
                    (run * Mathf.Sqrt((1 + previous * previous) * (4 + sum * sum)));
                if (curvature > .05f) return false;
                edge.MaxSlope = Mathf.Max(edge.MaxSlope, run);
                edge.MaxCurvature = Mathf.Max(edge.MaxCurvature, curvature);
                edge.MaxGrade = Mathf.Max(edge.MaxGrade, grade);
                if (!road.Section.HasStation || z <= RouteLayout.Station)
                    edge.Length += Mathf.Sqrt(run * run + dy * dy);
                previous = dx;
                x = nx;
                y = ny;
            }
            return Mathf.Abs(x) < .0001f && y == 0;
        }

        static bool Accessible(RouteLayout road)
        {
            var s = road.Section;
            if (s.Fork)
            {
                if (Mathf.Abs(road.SiteX)>110) return false;
                float floor = road.LaneHeight(RouteLayout.SiteZ,road.SiteSide);
                for (int z=RouteLayout.SiteZ-8;z<=RouteLayout.SiteZ+8;z++)
                {
                    if (road.Apron(z,road.SiteSide)<7) return false;
                    for (int i=-14;i<=5;i++)
                        if (Mathf.Abs(road.Ground(road.SiteX+i*road.SiteSide,z)-floor)>.02f)
                            return false;
                }
            }
            if (!s.HasStation && !s.HasCemetery) return true;
            int center = s.HasStation ? RouteLayout.Station : RouteLayout.Cemetery;
            int side = s.HasStation ? 1 : -1;
            for (int z = center - 6; z <= center + 6; z++)
            {
                if (road.Apron(z, side) < 10 || Mathf.Abs(road.Spine(z)) > .01f) return false;
                for (int x = 0; x <= 12; x += 2)
                    if (Mathf.Abs(road.Ground(side * x, z)) > .01f) return false;
            }
            return true;
        }

        static void Record(RouteReport report, Edge edge)
        {
            report.MinWidth = Mathf.Min(report.MinWidth, Width / edge.MaxSlope);
            report.MaxGrade = Mathf.Max(report.MaxGrade, edge.MaxGrade);
            if (edge.MaxCurvature > 0)
                report.MinRadius = Mathf.Min(report.MinRadius, 1 / edge.MaxCurvature);
        }

        public static bool Region(int seed, int start, BiomeData[] biomes, RouteReport report,
            RouteLayout[] result, bool safe = false)
        {
            // Allow 12 m each way at both cemeteries and at the service area.
            float length = 72;
            var metrics = new RouteReport();
            for (int i = 0; i < RouteSection.PerBiome; i++)
            {
                for (int attempt = safe ? Fallback : 0; ; attempt++)
                {
                    if (attempt > Fallback)
                    {
                        report.Error = $"Section {start + i} failed geometry or stop access even in fallback";
                        return false;
                    }
                    var section = new RouteSection(seed, start + i, biomes, attempt);
                    var road = new RouteLayout(section, attempt);
                    if (!Trace(road, -1, out var left)) continue;
                    Edge right = left;
                    if (section.Fork && !Trace(road, 1, out right)) continue;
                    if (!Accessible(road)) continue;
                    result[i] = road;
                    length += Mathf.Max(left.Length, right.Length);
                    Record(metrics, left);
                    Record(metrics, right);
                    if (attempt != 0) metrics.Retried++;
                    if (attempt == Fallback) metrics.Fallbacks++;
                    if (section.Fork) metrics.Forks++;
                    metrics.Mix(section.Index);
                    metrics.Mix(section.Seed);
                    metrics.Mix((int)section.Biome.kind);
                    metrics.Mix(section.Biome.trees);
                    metrics.Mix(section.Fork ? 1 : 0);
                    if (section.Fork)
                    {
                        metrics.Mix(Mathf.RoundToInt(road.SiteX*100));
                        metrics.Mix(road.Workshop ? 1 : 0);
                    }
                    metrics.Mix(attempt);
                    metrics.Mix(Mathf.RoundToInt(left.Length * 100));
                    metrics.Mix(Mathf.RoundToInt(right.Length * 100));
                    break;
                }
            }
            if (!(length <= report.Budget))
            {
                if (!safe) return Region(seed, start, biomes, report, result, true);
                report.Error = $"Region {start / 4} needs {length:F1} m, budget {report.Budget:F1} m";
                return false;
            }
            report.Mix((int)metrics.Signature);
            report.Longest = Mathf.Max(length, report.Longest);
            report.MinWidth = Mathf.Min(metrics.MinWidth, report.MinWidth);
            report.MaxGrade = Mathf.Max(metrics.MaxGrade, report.MaxGrade);
            report.MinRadius = Mathf.Min(metrics.MinRadius, report.MinRadius);
            report.Retried += metrics.Retried;
            report.Fallbacks += metrics.Fallbacks;
            report.Forks += metrics.Forks;
            return true;
        }
    }
}
