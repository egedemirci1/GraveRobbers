using UnityEngine;

namespace GraveRobbers.World
{
    public enum BiomeKind { Forest, Farmland, Highlands }

    [CreateAssetMenu(menuName = "Grave Robbers/Route Biome")]
    public sealed class BiomeData : ScriptableObject
    {
        public BiomeKind kind;
        public string title;
        public Color ground, road, shoulder, foliage, secondary;
        [Range(.1f, 2f)] public float curves = 1;
        [Range(.1f, 2f)] public float grades = 1;
        [Range(0, 2400)] public int trees = 900;
        public GameObject cemetery, station;
    }

    internal readonly struct RouteSection
    {
        public const int PerBiome = 4, PerLoop = PerBiome * 5;
        public readonly int Index, Seed;
        public readonly BiomeData Biome;
        public bool HasStation => Index % PerBiome == PerBiome - 1;
        public bool HasCemetery => Index % PerBiome == 1 || Index % PerBiome == 2;
        public bool Fork { get; }
        public int Loop => Index / PerLoop + 1;

        static int Mix(int seed, int index)
        {
            unchecked
            {
                uint x = (uint)seed + 0x9e3779b9u * (uint)(index + 1);
                x = (x ^ (x >> 16)) * 0x7feb352du;
                x = (x ^ (x >> 15)) * 0x846ca68bu;
                return (int)((x ^ (x >> 16)) & 0x7fffffffu);
            }
        }

        public RouteSection(int seed, int index, BiomeData[] biomes, int attempt = 0)
        {
            Index = index;
            Seed = Mix(seed, index);
            int local = index % PerBiome;
            int mask = 1 + Mix(seed, index - local) % 15;
            // Each region opens with a detour and has at least one more before refuelling.
            mask |= 1 | (1 << (1 + Mix(seed, index-local+71)%3));
            Fork = (mask & (1 << local)) != 0;
            if (attempt != 0) Seed = Mix(Seed, attempt);
            int loop = index / PerLoop;
            int first = (Mix(seed, 0) % 3 + loop % 3) % 3;
            int direction = 1 + Mix(seed, loop + 1) % 2;
            // A B C B A visits all three climates and never repeats at the loop seam.
            int step = index / PerBiome % 5;
            Biome = biomes[(first + Mathf.Min(step, 4 - step) * direction) % 3];
        }
    }
}
