using UnityEngine;

// Una sola hoja de píxeles para los tres cuervos. El pico mira a la derecha.
internal sealed class CrowArt : System.IDisposable
{
    private const int Size = 20;
    private static readonly string[] Drawings =
    {
        "...........####....." +
        ".........##bllb#...." +
        "........#dbbbbbb#..." +
        "........#dbd#w#d#..." +
        ".......##dd#ww##yy#." +
        ".....##bbddd##dd#oo#" +
        "....#bllbbdddddd###." +
        ".###bbbddbddddddd#.." +
        "#ddbdbbdd#dddbbbd#.." +
        ".#ddddd##dddbbbd#..." +
        "..#####ddddd#dd#...." +
        "......########......" +
        "........#...#......." +
        ".......#o..#o......." +
        ".......###.###......",

        ".....####..........." +
        "..###bbdb##........." +
        "##dbllbbddb####....." +
        "#dbbbdddbdddbll#...." +
        ".##ddbdddddbbbbb#..." +
        "..##ddd#ddd#dbbd#..." +
        "...######ddd##dd#..." +
        "......##.#d##w#d#..." +
        "......#..#dd#ww##..." +
        ".....#o..#d#d##dy#.." +
        ".....###.#o####doy#." +
        ".........###..#####.",

        "....##.............." +
        "....#b##..##........" +
        "...##lb####b#......." +
        "...#lbbbd#b#........" +
        "....#llbbdd####....." +
        "....#bbbbdddbll#...." +
        "....#dbbdddbbbbb#..." +
        "..###ddbdddd#w#d#..." +
        "##dbdddbddd#ww##yy#." +
        "#dddddd#dddd##dd#oo#" +
        ".###ddd#ddddddbd###." +
        "...##ddddd#bbbd#...." +
        ".....##########....." +
        "...................." +
        "...................." +
        "...................." +
        "....................",

        "...........####....." +
        ".........##bllb#...." +
        "........#dbbbbbb#..." +
        "........#dbd#w#d#..." +
        "..######ddd#ww##yy#." +
        "##dbbbdddddd##dd#oo#" +
        "#ddddd#bbdddddbd###." +
        ".####dbllbbdbbd#...." +
        "....#dbbbddb###....." +
        "....#dbbdbbd#......." +
        "....#db#dbd##......." +
        "....#d##dd#........." +
        "....##.###..........",

        ".....xxxxxxxxxx....." +
        "...xxxxxxxxxxxxxx..." +
        "..xxxxxxxxxxxxxxxx.." +
        "...xxxxxxxxxxxxxx..." +
        ".....xxxxxxxxxx....."
    };

    private readonly Sprite[] sprites = new Sprite[Drawings.Length];
    private readonly Texture2D atlas;
    internal Sprite Shadow => sprites[4];

    internal CrowArt()
    {
        atlas = new Texture2D(Size * sprites.Length, Size, TextureFormat.RGBA32, false)
        {
            name = "Cuervos", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };

        var pixels = new Color32[atlas.width * atlas.height];
        for (int i = 0; i < sprites.Length; i++)
        {
            string rows = Drawings[i];
            int height = rows.Length / Size;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < Size; x++)
                pixels[(height - 1 - y) * atlas.width + i * Size + x] = rows[y * Size + x] switch
                {
                    '#' => MenuCanvas.Rgb(0x292039), 'd' => MenuCanvas.Rgb(0x393457),
                    'b' => MenuCanvas.Rgb(0x585885), 'l' => MenuCanvas.Rgb(0x9399C9),
                    'w' => MenuCanvas.Rgb(0xFFFBE2), 'y' => MenuCanvas.Rgb(0xFFDC8F),
                    'o' => MenuCanvas.Rgb(0xCB7B59), 'x' => new Color32(55, 41, 82, 85),
                    _ => Color.clear
                };
        }
        atlas.SetPixels32(pixels);
        atlas.Apply(false, true);
        for (int i = 0; i < sprites.Length; i++)
        {
            var rect = new Rect(i * Size, 0, Size, Drawings[i].Length / Size);
            sprites[i] = Sprite.Create(atlas, rect, new Vector2(.5f, i == 4 ? .5f : 0),
                26, 0, SpriteMeshType.FullRect, Vector4.zero, false);
        }
    }

    internal Sprite Frame(bool stealing, float time) => stealing
        ? sprites[time % .65f < .22f ? 1 : 0]
        : sprites[2 + Mathf.FloorToInt(time * 9f) % 2];

    public void Dispose()
    {
        foreach (var sprite in sprites) Object.Destroy(sprite);
        Object.Destroy(atlas);
    }
}
