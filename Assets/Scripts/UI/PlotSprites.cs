using System.Collections.Generic;
using UnityEngine;

// Temporary pixel art for crops without authored sprites.
internal static class PlotSprites
{
    private const string Keys = ".#glrpbsyw";
    private static readonly string[] Palette = {
        "00000000", "432E46FF", "38845AFF", "A6D954FF", "DB495AFF",
        "FF967CFF", "94553FFF", "52BEF2FF", "FFD054FF", "FFF0C6FF"
    };
    private static readonly string[] Soil = {
        "....########....",
        "..##ppbbbbpp##..",
        ".#pbbbbbbbbbbp#.",
        "#pbbb##bbbbbbbb#",
        "#bbbbbbbbbb##bb#",
        ".##############."
    };
    private static readonly string[] Seed = {
        ".......###......",
        "......#wy#......",
        "......#y#......."
    };
    private static readonly string[] Sprout = {
        "..........####..",
        ".........#llg#..",
        "...####.#llgg#..",
        "...#llg##gg##...",
        "....#lgg#g#.....",
        ".....###g#......",
        ".......#g#......"
    };
    private static readonly string[] Mature = {
        ".......##.......",
        "..####.#g#.###..",
        "..#llg##g##ll#..",
        "...#gggggggg#...",
        "....##gggg##....",
        "...#pp#gg#rr#...",
        "..#pwwp##prrr#..",
        "..#pwprprrrrr#..",
        "..#pprrrrrrrr#..",
        "...#rrrrrrrr#...",
        "....########...."
    };
    private static readonly Dictionary<(VisualCatalog.Stage, bool, CropQuality), Sprite> Cache = new();

    public static Sprite Get(VisualCatalog.Stage stage, bool wet, CropQuality quality)
    {
        var key = (stage, wet, quality);
        if (Cache.TryGetValue(key, out var sprite) && sprite != null)
            return sprite;

        sprite = DrawCrop(stage, wet, quality, true);
        Cache[key] = sprite;
        return sprite;
    }

    internal static Sprite DrawCrop(VisualCatalog.Stage stage, bool wet, CropQuality quality, bool soil)
    {
        var pixels = new Color32[16 * 18];
        var colors = new Color32[Palette.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            ColorUtility.TryParseHtmlString("#" + Palette[i], out var color);
            colors[i] = color;
        }
        void Draw(string[] rows, int bottom)
        {
            for (int row = 0; row < rows.Length; row++)
            for (int x = 0; x < rows[row].Length; x++)
            {
                char c = rows[row][x];
                if (c == '.') continue;
                if (wet && rows == Soil)
                    c = c == 'p' ? 's' : c == 'b' ? '#' : c;
                pixels[(bottom + rows.Length - row - 1) * 16 + x] = colors[Keys.IndexOf(c)];
            }
        }
        if (soil) Draw(Soil, 0);
        Draw(stage == VisualCatalog.Stage.Semilla ? Seed :
             stage == VisualCatalog.Stage.Brote ? Sprout : Mature, 4);
        if (quality != CropQuality.Normal)
            Draw(quality == CropQuality.Oro ? new[] { ".y.", "ywy", ".y." } :
                new[] { ".w.", "www", ".w." }, 14);

        return Create(pixels);
    }

    public static Sprite Create(Color32[] pixels)
    {
        var texture = new Texture2D(16, 18, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 18), new Vector2(.5f, 6f / 18), 16);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
