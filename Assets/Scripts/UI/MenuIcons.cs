using System.Collections.Generic;
using UnityEngine;

// Pixel drawings use a shared palette, read left to right from the top row.
internal sealed class MenuIcons : System.IDisposable
{
    internal enum Kind
    {
        Heart, Bag, Hat, Calendar, Save, Load, Exit, Coin, Gloves, Basket,
        Flower, Leaves, Bolt, Moon, Drop, Flame, Shovel, Axe, Pliers, Wood, Seed
    }

    private const int Size = 16;
    private readonly Dictionary<Kind, Sprite> sprites = new();

    private static readonly Dictionary<char, Color32> Palette = new()
    {
        ['.'] = new(0, 0, 0, 0),
        ['#'] = new(88, 57, 81, 255),
        ['w'] = new(255, 253, 231, 255),
        ['c'] = new(247, 217, 180, 255),
        ['p'] = new(255, 168, 187, 255),
        ['r'] = new(240, 105, 126, 255),
        ['d'] = new(173, 65, 97, 255),
        ['y'] = new(255, 220, 88, 255),
        ['a'] = new(250, 167, 74, 255),
        ['t'] = new(202, 120, 72, 255),
        ['b'] = new(135, 77, 78, 255),
        ['l'] = new(222, 200, 255, 255),
        ['v'] = new(175, 143, 210, 255),
        ['u'] = new(130, 94, 161, 255),
        ['m'] = new(164, 233, 176, 255),
        ['q'] = new(109, 194, 142, 255),
        ['g'] = new(74, 151, 120, 255),
        ['k'] = new(52, 112, 96, 255),
        ['s'] = new(138, 219, 248, 255),
        ['n'] = new(83, 151, 203, 255)
    };

    public Sprite Get(Kind kind)
    {
        if (sprites.TryGetValue(kind, out var sprite) && sprite != null)
            return sprite;

        string rows = Drawing(kind);
        var pixels = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
            pixels[(Size - y - 1) * Size + x] = Palette[rows[y * Size + x]];

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = $"Menu_{kind}", filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(.5f, .5f),
            Size, 0, SpriteMeshType.FullRect, Vector4.zero, false);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        sprites[kind] = sprite;
        return sprite;
    }

    public void Dispose()
    {
        foreach (var sprite in sprites.Values)
        {
            if (sprite == null) continue;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }
        sprites.Clear();
    }

    private static string Drawing(Kind kind) => kind switch
    {
        Kind.Heart =>
            "................" +
            "................" +
            "...####..####..." +
            "..#pppp##pppp#.." +
            ".#pwwppppppppr#." +
            ".#pwrppppppprr#." +
            ".#ppppppppprrr#." +
            ".#prpppppprrrd#." +
            "..#rppppprrrd#.." +
            "...#rppprrrd#..." +
            "....#rrrrrd#...." +
            ".....#rrrd#....." +
            "......#rd#......" +
            ".......##......." +
            "................" +
            "................",
        Kind.Bag =>
            "................" +
            ".....######....." +
            "....#taaaat#...." +
            "....#t####t#...." +
            "...##########..." +
            "..#yyyyyyyaat#.." +
            "..#ywyyaaaaat#.." +
            ".##yaaaaaaatt##." +
            "#at##aa##tt##ta#" +
            "#ytbt##yy##tbty#" +
            "#ytbaaa##aattby#" +
            "#atba#yyyy#ttba#" +
            "#ttba#yaaa#ttbt#" +
            ".##btttttttbb##." +
            "...##########..." +
            "................",
        Kind.Hat =>
            "................" +
            "................" +
            ".....######....." +
            "....#wyyyyy#...." +
            "...#wyayyaya#..." +
            "...#yyayyyaa#..." +
            "...#yaayayaa#..." +
            "..##rrrppprr##.." +
            ".#yy#dddrrd#ya#." +
            "#wyya######yaaa#" +
            "#yyyyaayyaaayyt#" +
            ".#aayyyyyyaaab#." +
            "..##aaattttb##.." +
            "....########...." +
            "................" +
            "................",
        Kind.Calendar =>
            "................" +
            "...##......##..." +
            "..#tt#....#tt#.." +
            "###yy######yy###" +
            "#rp##rppppr##pr#" +
            "#rppppppppppppr#" +
            "#dddddddddddddd#" +
            "#wwwwwwwwwwwwwc#" +
            "#wvvwvvwwrrwrrc#" +
            "#wllwllwrrrrrrc#" +
            "#wwwwwwwwrrrrwc#" +
            "#wvvwvvwwwrrwwc#" +
            "#wllwllwwwwwwwc#" +
            "#cccccccccccccb#" +
            "################" +
            "................",
        Kind.Save =>
            "................" +
            ".#############.." +
            "#ll#cccccc#lv#.." +
            "#lv#www#bb#lvv#." +
            "#lv#www#bb#lvv#." +
            "#lv#cccccc#lvu#." +
            "#lvv######vvvu#." +
            "#lvvvvvvvvvvvu#." +
            "#lv########vvu#." +
            "#lv#wwwwww#vvu#." +
            "#lv#cbbbbc#vvu#." +
            "#lv#wwwwww#vvu#." +
            "#lv#cbbbbc#vvu#." +
            "#uv#cccccc#uuu#." +
            ".#############.." +
            "................",
        Kind.Load =>
            "......####......" +
            "......#mm#......" +
            "......#wm#......" +
            "......#wm#......" +
            "...####wm####..." +
            "...#mwwmmmmg#..." +
            "....#wmmmmg#...." +
            ".....#mmmg#....." +
            "......#mg#......" +
            ".###...##...###." +
            "#yya#......#yaa#" +
            "#aya########yaa#" +
            "#tyyyyyyyyyyaat#" +
            ".#ttttttttttbb#." +
            "..############.." +
            "................",
        Kind.Exit =>
            "................" +
            "..#########....." +
            ".#ayyyyyaat#...." +
            ".#yatttttbt#...." +
            ".#yatyyttbt#...." +
            ".#yatyyttb###..." +
            ".#yatttttb#rp#.." +
            ".#ya#####b#rrr#." +
            ".#ya#pprrrprrrr#" +
            ".#ya#rrrrrrrrd#." +
            ".#ya#####b#rd#.." +
            ".#yatyyttb###..." +
            ".#yatttttbt#...." +
            "#yyyyyyyyyat#..." +
            "#############..." +
            "................",
        Kind.Coin =>
            "................" +
            ".....######....." +
            "...##wyyyyy##..." +
            "..#wwayyyyaaa#.." +
            ".#wyatttttaya#.." +
            ".#yatyyyyytayt#." +
            "#wytaywwyyatytb#" +
            "#yataywyyaatytb#" +
            "#yatayyyyyatytb#" +
            "#yatayyyyaatytb#" +
            "#yaytaaaaataytb#" +
            ".#yaytttttyatb#." +
            ".#aayyyyyyatb#.." +
            "..##aaaaattb#..." +
            "....########...." +
            "................",
        Kind.Shovel =>
            "..........###..." +
            ".........#ppp#.." +
            "........#pr##p#." +
            "........#p#..#r#" +
            ".........#p##r#." +
            "........#at#r#.." +
            ".......#at###..." +
            "....###at#......" +
            "...#ws#t#......." +
            "..#wwsn##......." +
            ".#wwssnn#......." +
            ".#wssnn#........" +
            ".#ssnn#........." +
            ".#snn#.........." +
            ".####..........." +
            "................",
        Kind.Axe =>
            ".........###...." +
            "........#at#...." +
            "......##act##..." +
            ".....#ss#t#sw#.." +
            ".....#ns#bsssw#." +
            "......##snnssw#." +
            ".......#nnnssw#." +
            "......#at#nnsw#." +
            ".....#at#.#ns#.." +
            "....#at#..###..." +
            "...#at#........." +
            "..#at#.........." +
            ".#at#..........." +
            "#pr#............" +
            "#rd#............" +
            ".##.............",
        Kind.Pliers =>
            "....##....##...." +
            "...#sw#..#ws#..." +
            "...#ss#..#ss#..." +
            "...#sn#..#ns#..." +
            "...#sn####ns#..." +
            "....#nssssn#...." +
            ".....#nyan#....." +
            ".....#nann#....." +
            "....#rn##nr#...." +
            "...#pr#..#rp#..." +
            "...#rd#..#dr#..." +
            "..#pr#....#rp#.." +
            "..#rd#....#dr#.." +
            "..#rd#....#dr#.." +
            "...##......##..." +
            "................",
        Kind.Wood =>
            "................" +
            ".........####..." +
            ".......##caat#.." +
            "......#catbbat#." +
            ".....#aabtttat#." +
            "....#atbbaatbtt#" +
            "...#####atbbtbt#" +
            "..#ccccct#ttbtb#" +
            ".#ctattca#tbtb#." +
            ".#ctcctca#btb#.." +
            ".#catccta#bb#..." +
            ".#actttat#b#...." +
            ".#tacccat##....." +
            "..#taaat#......." +
            "...#####........" +
            "................",
        Kind.Seed =>
            "....##.##.##...." +
            "...#wc#cw#cc#..." +
            "....#cwccaa#...." +
            ".....######....." +
            "....#dprrrd##..." +
            "....##dddd#dr#.." +
            "...#wcccccc##..." +
            "..#wgggwwcca#..." +
            "..#wgmmgwgga#..." +
            ".#wcwggggmmga#.." +
            ".#wcwcwgggcaa#.." +
            ".#ccwcwgwccaa#.." +
            ".#acwcwgcccat#.." +
            "..#acacccaat#..." +
            "...#########...." +
            "................",
        Kind.Gloves =>
            "................" +
            "....##.........." +
            "..##mm###......." +
            ".#mmwm#mm#......" +
            ".#wmwm#mg#..##.." +
            ".#wmwm#mg###mm#." +
            ".#wmmmmmgg#wm#.." +
            ".#mmmmmmmmmmg#.." +
            ".#gmmmmmmmmg#..." +
            "..#gmmmmmmg#...." +
            "...#ggmmmg#....." +
            "..#########....." +
            "..#ppprprr#....." +
            "..#rrrrrrd#....." +
            "..#########....." +
            "................",
        Kind.Basket =>
            ".....######....." +
            "....#taaaat#...." +
            "...#at####ta#..." +
            "..#at#....#ta#.." +
            "..#at#....#ta#.." +
            "..#at#....#ta#.." +
            ".##############." +
            "#wyyaayyaayyaaa#" +
            "#taayyaayyaayyt#" +
            ".##############." +
            ".#ayatyayatyat#." +
            "..#tatayatayt#.." +
            "..#ayatyyatat#.." +
            "...#tttttttb#..." +
            "....########...." +
            "................",
        Kind.Flower =>
            "......####......" +
            ".....#pwwp#....." +
            "....#pwpwpp#...." +
            "..###pwpwpr###.." +
            ".#pwwppppprpwp#." +
            "#pwpwppddpwpwpp#" +
            "#pwpppdyydppppr#" +
            "#ppppdywwydpppr#" +
            "#rpppdyyyadpprr#" +
            ".#rrppdaadpprr#." +
            "..#prrpddprrr#.." +
            "..#ppppprpppr#.." +
            "..#rppprrpprr#.." +
            "...#rrr##rrr#..." +
            "....###..###...." +
            "................",
        Kind.Leaves =>
            ".........######." +
            "........#mmmmm#." +
            ".......#mwmmmg#." +
            ".......#mmmgmg#." +
            ".####..#mmgmg#.." +
            ".#mmm#.#ggmg#..." +
            ".#wmqm#kg###...." +
            ".#mqmq#k#......." +
            "..#mqg##..#####." +
            "...#gg#..#mmmm#." +
            "....##k##mmqmg#." +
            ".....#k#mmqmg#.." +
            "....#kkggggg#..." +
            "...#kk######...." +
            "...##..........." +
            "................",
        Kind.Bolt =>
            "................" +
            "........####...." +
            ".......#wya#...." +
            "......#wya#....." +
            ".....#wyy#......" +
            "....#wyy#......." +
            "...#wyyy#####..." +
            "..#wyyyyyyya#..." +
            "..#aaaaayya#...." +
            "...####yya#....." +
            "......#ya#......" +
            ".....#ya#......." +
            "....#ya#........" +
            "...#ya#........." +
            "...##..........." +
            "................",
        Kind.Moon =>
            "................" +
            "......####......" +
            "....##lwv#......" +
            "...#lllv#......." +
            "..#lllv#....y..." +
            ".#lwllv#...ywy.." +
            ".#lllvv#....y..." +
            "#llllvv#........" +
            "#lllvvvv#.....#." +
            "#lllvvvvu#####l#" +
            ".#lllvvvvvvvvvu#" +
            ".#vlllvvvvvvvu#." +
            "..#vvvvvvvvuu#.." +
            "...##uuuuuu##..." +
            ".....######....." +
            "................",
        Kind.Drop =>
            "................" +
            ".......##......." +
            "......#ww#......" +
            "......#ws#......" +
            ".....#wsss#....." +
            "....#wssssn#...." +
            "....#sssssnn#..." +
            "...#swssssssn#.." +
            "..#swwssssssn#.." +
            "..#swssssssnn#.." +
            "..#sssssssnnn#.." +
            "..#nsssssnnnb#.." +
            "...#nnnnnnnb#..." +
            "....##bbbb##...." +
            "......####......" +
            "................",
        Kind.Flame =>
            "................" +
            ".......##......." +
            "......#yr#......" +
            "......#yrd#....." +
            "..#..#yyrd#....." +
            ".#r##yyrrd#..#.." +
            ".#ryyyyrprd##r#." +
            ".#ryyyrrprrrrd#." +
            "#ryyrryyrprrrd#." +
            "#ryrrywyyrprrd#." +
            "#rrrywwyyrprd#.." +
            ".#rdywwwyrrdd#.." +
            "..#dryyyaard#..." +
            "...##rraar##...." +
            ".....#####......" +
            "................",
        _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
    };
}
