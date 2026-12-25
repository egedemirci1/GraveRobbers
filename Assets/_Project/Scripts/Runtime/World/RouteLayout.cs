using UnityEngine;

namespace GraveRobbers.World
{
    // Local +Z follows the truck's departure direction. Both branches share the
    // same cross section at the junctions, so there are no overlapping roads.
    internal sealed class RouteLayout
    {
        public const int Cemetery = 370, Station = 480, End = 540;
        public const float HalfWidth = 4.2f;
        readonly float _bend, _sweep, _crest, _side, _longWay, _exit;
        readonly RouteSection _section;

        internal struct Stream
        {
            uint _state;
            public Stream(int seed) => _state = unchecked((uint)seed);
            public float Range(float min, float max)
            {
                _state = unchecked(_state * 1664525u + 1013904223u);
                return Mathf.Lerp(min, max, (_state >> 8) / 16777216f);
            }
        }

        public RouteSection Section => _section;
        readonly float _rise;
        internal const int SiteZ = 208;
        internal int SiteSide => _side > 0 ? 1 : -1;
        internal float SiteX => Lane(SiteZ,SiteSide) + SiteSide*15;
        internal readonly bool Workshop;

        internal bool InYard(float x,float z) => _section.Fork &&
            Mathf.Abs(z-SiteZ)<17 && Mathf.Abs(x-SiteX)<15;

        public RouteLayout(RouteSection section, int attempt)
        {
            _section = section;
            var rng = new Stream(section.Seed ^ 0x51C193);
            var buildings = new Stream(section.Seed ^ 0x2B87F1);
            Workshop = buildings.Range(0,1) < .5f;
            float difficulty = Mathf.Min(1.2f, 1 + (section.Loop - 1) * .05f);
            bool safe = attempt == RouteGraph.Fallback;
            float factor = Mathf.Pow(.88f, attempt);
            _bend = safe ? 8 : rng.Range(11, 21) * section.Biome.curves * difficulty * factor;
            _sweep = safe ? 7 : rng.Range(8, 17) * section.Biome.curves * factor;
            _crest = safe ? 2 : rng.Range(3, 6) * section.Biome.grades * factor;
            _side = rng.Range(0, 1) < .5f ? -1 : 1;
            _longWay = safe ? 32 : rng.Range(48, 60) * Mathf.Max(.75f, factor);
            _exit = section.HasStation || safe ? 0 : rng.Range(-18, 18);
            _rise = safe ? 2 : Mathf.Min(4.45f, 4.1f * section.Biome.grades) * factor;
        }

        static float Ease(float z, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, z));

        // Mesh rows and validation share the same one-metre samples.
        readonly struct Profile
        {
            public readonly float Bend, Sweep, Return, Exit, Solo, Crest, Split, Rise;
            public Profile(float z)
            {
                Bend = Ease(z, 8, 65);
                Sweep = Ease(z, 65, 139);
                Return = Ease(z, 285, 344);
                Exit = Ease(z, 396, 458) - Ease(z, 458, 535);
                Solo = Ease(z, 140, 218) - Ease(z, 218, 285);
                Crest = Ease(z, 14, 100) - Ease(z, 255, 344);
                Split = Ease(z, 110, 197) * (1 - Ease(z, 219, 306));
                Rise = Ease(z, 147, 197) * (1 - Ease(z, 219, 269));
            }
        }

        static readonly Profile[] Rows = new Profile[End + 1];
        static RouteLayout()
        {
            for (int i = 0; i <= End; i++) Rows[i] = new Profile(i);
        }

        static Profile At(float z) => z == (int)z && z >= 0 && z <= End ? Rows[(int)z] : new Profile(z);
        float Spine(in Profile row) =>
            _side * (_bend * row.Bend - (_bend + _sweep) * row.Sweep + _sweep * row.Return)
            + _exit * row.Exit + (_section.Fork ? 0 : _side * _bend * row.Solo);
        float Height(in Profile row) => _crest * row.Crest + (_section.HasStation ? 0 : 3 * row.Exit);
        public float Spine(float z) => Spine(At(z));
        public float Height(float z) => Height(At(z));

        public float Lane(float z, int side)
        {
            var row = At(z);
            return Spine(row) + (!_section.Fork ? 0 : side * row.Split * (side == _side ? _longWay : 15f));
        }

        public float LaneHeight(float z, int side)
        {
            var row = At(z);
            return Height(row) + (!_section.Fork ? 0 : (side == _side ? _rise : -_rise * .35f) * row.Rise);
        }

        public float Apron(float z, int side)
        {
            if (_section.Fork && side==SiteSide && z>=180 && z<=236)
                return 8*Ease(z,180,198)*(1-Ease(z,218,236));
            if (side < 0)
                return _section.HasCemetery ? 11 * Ease(z, 339, 355) * (1 - Ease(z, 385, 401)) : 0;
            return _section.HasStation ? 18 * Ease(z, 450, 467) * (1 - Ease(z, 506, 535)) : 0;
        }

        public float Ground(float x, float z)
        {
            float left = Lane(z, -1), right = Lane(z, 1);
            float y = right - left <= 2 * HalfWidth ? Height(z) :
                Mathf.Lerp(LaneHeight(z, -1), LaneHeight(z, 1),
                    Mathf.InverseLerp(left + HalfWidth, right - HalfWidth, x));
            float clear = Mathf.Min(Mathf.Abs(x - left), Mathf.Abs(x - right)) - HalfWidth;
            if (x < left) clear -= Apron(z, -1);
            if (x > right) clear -= Apron(z, 1);
            float hills = 5 + 2.4f * Mathf.Sin(x * .13f + z * .061f) + 2 * Mathf.Cos(z * .09f);
            float pad = x < left ? (_section.HasCemetery ? Mathf.Abs(z - Cemetery) : 50) :
                (_section.HasStation ? Mathf.Abs(z - Station) : 50);
            if (_section.Biome.kind == BiomeKind.Highlands)
                hills = x * _side > 0 ? hills * 3.6f + 9 : -12 + hills;
            if (_section.Biome.kind == BiomeKind.Farmland) hills *= .16f;
            if (_section.Fork && (x-Spine(z))*SiteSide>0)
                hills *= Ease(Mathf.Abs(z-SiteZ),12,30);
            return y + Ease(clear, 3, 37) * hills * Ease(z, 0, 32) * Ease(z, End, End - 32)
                * Ease(pad, 18, 38);
        }
    }
}
