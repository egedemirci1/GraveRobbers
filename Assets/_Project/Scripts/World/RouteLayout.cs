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

        public RouteLayout(RouteSection section)
        {
            _section = section;
            var rng = new Stream(section.Seed);
            float difficulty = Mathf.Min(1.2f, 1 + (section.Loop - 1) * .05f);
            _bend = rng.Range(11, 21) * section.Biome.curves * difficulty;
            _sweep = rng.Range(8, 17) * section.Biome.curves;
            _crest = rng.Range(3, 6) * section.Biome.grades;
            _side = rng.Range(0, 1) < .5f ? -1 : 1;
            _longWay = rng.Range(43, 60);
            _exit = section.HasStation ? 0 : rng.Range(-18, 18);
        }

        static float Ease(float z, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, z));

        public float Spine(float z) =>
            _side * (_bend * Ease(z, 8, 65) - (_bend + _sweep) * Ease(z, 65, 139)
            + _sweep * Ease(z, 285, 344)) + _exit * (Ease(z, 396, 458) - Ease(z, 458, 535))
            + (_section.Fork ? 0 : _side * _bend * (Ease(z, 140, 218) - Ease(z, 218, 285)));

        public float Height(float z) => _crest * (Ease(z, 14, 100) - Ease(z, 255, 344))
            + (_section.HasStation ? 0 : 3 * (Ease(z, 396, 458) - Ease(z, 458, 535)));

        public float Lane(float z, int side)
        {
            if (!_section.Fork) return Spine(z);
            float split = Ease(z, 116, 204) * (1 - Ease(z, 211, 299));
            return Spine(z) + side * split * (side == _side ? _longWay : 15f);
        }

        public float LaneHeight(float z, int side) => Height(z) + (side == _side ? 6f : -2f) * Mathf.Min(1.2f, _section.Biome.grades)
            * Ease(z, 147, 205) * (1 - Ease(z, 211, 268));

        public float Apron(float z, int side)
        {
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
            return y + Ease(clear, 3, 37) * hills * Ease(z, 0, 32) * Ease(z, End, End - 32)
                * Ease(pad, 18, 38);
        }
    }
}
