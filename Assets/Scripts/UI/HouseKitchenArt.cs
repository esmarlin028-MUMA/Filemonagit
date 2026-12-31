using UnityEngine;

// Small pixel icons, in the same style as MenuIcons. All four recipes share the same plate.
internal sealed class HouseKitchenArt : System.IDisposable
{
    private const string Plate =
        "..##wwwwwwwwwwww##.." +
        ".#wwwwwwwwwwwwwwww#." +
        "#wwccwwwwwwwwwwccww#" +
        "#wwwccccccccccccwww#" +
        ".#sswwwwwwwwwwwwss#." +
        "..##ssssssssssss##.." +
        "....############...." +
        "...................." +
        "....................";

    private static readonly string[] Drawings =
    {
        "...................." +
        ".........##........." +
        "......##.#g#.##....." +
        "......#q#gq##q#....." +
        ".....##gqqqqgg#....." +
        "....#rrrgqgqgrr#...." +
        "...#rpwprrgrrrrd#..." +
        "...#rwwrrrrrrrrd#..." +
        "...#rprrryrryrdd#..." +
        "...#drrrrrrrrddd#..." +
        "....#dddddddddd#...." + Plate,

        "...................." +
        ".....##......##....." +
        ".....#g#....#g#....." +
        "....##qq####qq##...." +
        "...#rpgrrdrrrgpr#..." +
        "...#rrdyrrrrydrr#..." +
        "..#wwrrwwwrwwwrrw#.." +
        "..#ywwwwwwwwwwwwy#.." +
        "..#ayyyyyyyyyyyya#.." +
        "..#awwwwwwwwwwwwa#.." +
        "...#aaaaaaaaaaaa#..." + Plate,

        "...................." +
        "...............##..." +
        "..............#qg#.." +
        "...........###gg#..." +
        ".........##vgqgq#..." +
        "......###ryavgg#...." +
        "....##vygyryvv#....." +
        "...#vwyrygyvvb#....." +
        "..#vwyryyvvbb#......" +
        "..#vwwvvvbbb#......." +
        "...#bbbbbbb#........" + Plate,

        "...................." +
        "...................." +
        ".....######........." +
        "....#qqmmgg###......" +
        "...#qqggqgqqgg###..." +
        "..#qqgqqgqqggqqgg#.." +
        "..#qggggqqgqqgqqg#.." +
        "..#gqyayqgqggggqg#.." +
        "..#gyaryqgyyayqg#..." +
        "...#gyygqgyaryqg#..." +
        "....####qggyygg#...." + Plate
    };

    private readonly Sprite[] dishes = new Sprite[Drawings.Length];
    public Sprite Dish(int i) => dishes[i] ??= Create(20, 20, Drawings[i]);

    public readonly Sprite Knife = Create(12, 18,
        ".....###...." +
        "....#aaa#..." +
        "....#awa#..." +
        "....#aaa#..." +
        "....#awa#..." +
        "....#aaa#..." +
        "...######..." +
        "..#cswww#..." +
        "..#cswww#..." +
        "..#cswww#..." +
        "..#cswww#..." +
        "..#cswww#..." +
        "..#cswww#..." +
        "...#swww#..." +
        "...#csww#..." +
        "....#csw#..." +
        ".....#sw#..." +
        "......###...");

    private static Sprite Create(int width, int height, string rows)
    {
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            pixels[(height - 1 - y) * width + x] = rows[y * width + x] switch
            {
                '#' => MenuCanvas.Ink, 's' => MenuCanvas.Rgb(0xA3CFDB), 'w' => MenuCanvas.Rgb(0xFFFDF0),
                'c' => MenuCanvas.Rgb(0xE9CDC0), 'y' => MenuCanvas.Rgb(0xFFD168), 'a' => MenuCanvas.Rgb(0xDA8854),
                'r' => MenuCanvas.Rgb(0xEC627A), 'd' => MenuCanvas.Berry, 'p' => MenuCanvas.Blush,
                'v' => MenuCanvas.Rgb(0xAB86CF), 'b' => MenuCanvas.Rgb(0x735081), 'm' => MenuCanvas.Mint,
                'q' => MenuCanvas.Rgb(0x99D29D), 'g' => MenuCanvas.Sage, _ => Color.clear
            };
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, 20, 0,
            SpriteMeshType.FullRect);
    }

    public void Dispose()
    {
        foreach (var sprite in dishes)
        {
            if (!sprite) continue;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }
        Object.Destroy(Knife.texture);
        Object.Destroy(Knife);
    }
}
