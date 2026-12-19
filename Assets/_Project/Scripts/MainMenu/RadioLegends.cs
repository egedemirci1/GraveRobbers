using System.Collections.Generic;
using UnityEngine;

namespace GraveRobbers.MainMenu
{
    // Hand-drawn 8 x 12 cells for the four fixed radio legends.
    static class RadioLegends
    {
        public const int Width = 832, Height = 400;
        public const int FirstRow = 116, Pitch = 78;
        static readonly Dictionary<char, byte[]> Glyphs = new()
        {
            ['H'] = new byte[] {195,195,195,195,195,255,255,195,195,195,195,195},
            ['O'] = new byte[] {60,126,231,195,195,195,195,195,195,231,126,60},
            ['S'] = new byte[] {62,127,195,192,224,124,62,7,3,195,254,124},
            ['T'] = new byte[] {255,255,24,24,24,24,24,24,24,24,24,24},
            ['G'] = new byte[] {62,127,227,192,192,207,207,195,195,227,127,62},
            ['A'] = new byte[] {24,60,60,102,102,102,195,255,255,195,195,195},
            ['M'] = new byte[] {195,195,231,231,255,219,219,195,195,195,195,195},
            ['E'] = new byte[] {255,255,192,192,192,252,252,192,192,192,255,255},
            ['J'] = new byte[] {63,63,6,6,6,6,6,6,198,198,124,56},
            ['I'] = new byte[] {126,126,24,24,24,24,24,24,24,24,126,126},
            ['N'] = new byte[] {195,227,227,243,243,219,219,207,207,199,199,195},
            ['Q'] = new byte[] {60,126,231,195,195,195,195,195,211,219,126,63},
            ['U'] = new byte[] {195,195,195,195,195,195,195,195,195,231,126,60}
        };

        public static Texture2D Create(IReadOnlyList<RadioOption> rows)
        {
            var mask = new Texture2D(Width, Height, TextureFormat.R8, true, true)
            {
                name = "Radio lettering", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            var pixels = new byte[Width * Height];
            for (int i = 0; i < rows.Count; i++)
            {
                var title = rows[i].name;
                int center = Height / 2 + FirstRow - Pitch * i;
                for (int j = 0; j < title.Length; j++)
                {
                    if (title[j] == ' ') continue;
                    var glyph = Glyphs[title[j]];
                    int left = 72 + j * 37;
                    for (int y = 0; y < 40; y++)
                    for (int x = 0; x < 28; x++)
                    {
                        int column = x * 8 / 28;
                        if ((glyph[y * 12 / 40] & (128 >> column)) != 0)
                            pixels[(center + 19 - y) * Width + left + x] = 255;
                    }
                }
            }
            mask.SetPixelData(pixels, 0);
            mask.Apply(true, true);
            return mask;
        }
    }
}
