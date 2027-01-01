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

    // Only called when the catalogue lacks an authored sprite for this stage.
    internal static Sprite DrawMissing(string id, VisualCatalog.Stage stage)
    {
        var pixels = new Color32[64 * 64];
        Color outline = MenuCanvas.Rgb(0x503549), green = MenuCanvas.Rgb(0x4F9674);
        Color mint = MenuCanvas.Rgb(0xCBE3D0), cream = MenuCanvas.Rgb(0xF6E7C8);
        Color fruit = MenuCanvas.Rgb(id switch
        {
            "rice" or "garlic" => 0xF6E7C8,
            "corn" or "lemon" or "plantain" => 0xF5CC55,
            "beans" or "beet" => 0x8E3B52,
            "blackberry" => 0x675080,
            "coffee" or "pepper" => 0xCC576A,
            "sweet_potato" or "lentil" => 0xE69A60,
            "potato" or "cassava" => 0xCC976D,
            "cilantro" or "lettuce" or "sugarcane" => 0xA3CA66,
            _ => 0x68AD80
        });
        void Oval(int cx, int cy, int rx, int ry, Color color)
        {
            for (int y = -ry; y <= ry; y++)
            for (int x = -rx; x <= rx; x++)
            {
                float d = x*x / (float)(rx*rx) + y*y / (float)(ry*ry);
                if (d > 1) continue;
                var c = d > .78f ? outline : x + y > 0 ? color : Color.Lerp(color, outline, .18f);
                int n = ((cy + y) * 64 + cx + x) * 2;
                pixels[n] = pixels[n + 1] = pixels[n + 64] = pixels[n + 65] = c;
            }
        }
        if (stage == VisualCatalog.Stage.Semilla)
        {
            Oval(14, 15, 5, 3, fruit);
            Oval(19, 18, 3, 4, cream);
        }
        else
        {
            bool grown = stage == VisualCatalog.Stage.Maduro;
            int stem = grown ? 16 : 11;
            Oval(16, stem, 2, 9, green);
            Oval(11, stem + 4, 6, 4, green);
            Oval(21, stem + 6, 6, 4, mint);
            if (grown)
            {
                switch (id)
                {
                    case "rice": case "corn": case "sugarcane":
                        for (int x = 9; x <= 23; x += 7)
                        {
                            Oval(x, 13, 2, 10, green);
                            Oval(x, x == 16 ? 21 : 17, id == "corn" ? 4 : 2, 8, fruit);
                            for (int y = 14; y <= 22; y += 4) Oval(x, y, 1, 1, cream);
                        }
                        break;
                    case "cilantro": case "lettuce": case "mint":
                        int size = id == "lettuce" ? 8 : id == "mint" ? 6 : 4;
                        Oval(10, 13, size, 7, fruit);
                        Oval(21, 14, size, 8, green);
                        Oval(16, 10, size, 7, fruit);
                        break;
                    case "coffee": case "beans": case "blackberry": case "lentil": case "pigeon_pea":
                        for (int x = 9; x <= 22; x += 6)
                        for (int y = 0; y < 2; y++)
                            Oval(x + y * 3, 15 - y * 6, 4, id == "beans" ? 5 : 4, fruit);
                        break;
                    case "cassava": case "plantain": case "cucumber":
                        Oval(11, 13, 4, 10, fruit);
                        Oval(19, 12, 4, 9, fruit);
                        break;
                    default:
                        Oval(16, 12, id == "sweet_potato" ? 11 : 9, id == "pepper" ? 10 : 8, fruit);
                        Oval(13, 15, 2, 2, cream);
                        if (id == "avocado") Oval(16, 10, 4, 4, MenuCanvas.Rgb(0x99604A));
                        break;
                }
            }
        }

        var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite image = Sprite.Create(texture, new Rect(0, 0, 64, 64), Vector2.one * .5f, 64, 0,
            SpriteMeshType.FullRect);
        image.name = $"{id}_{stage}";
        image.hideFlags = HideFlags.HideAndDontSave;
        return image;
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
