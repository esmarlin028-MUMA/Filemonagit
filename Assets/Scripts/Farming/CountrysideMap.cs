using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Coordinates start at the southwest corner. The editor can bake this layout into a scene.
public sealed class CountrysideMap : MonoBehaviour
{
    public const int CurrentLayout = 4;
    internal const int Width = 72;
    internal const int Height = 44;
    private const int TileSize = 64;
    private const float FootOffset = .80f;
    private static readonly Vector2 Spawn = new(8, 12.45f);
    public static readonly Vector2 Well = new(36, 36.5f);
    public static readonly Vector2 Stream = new(6, 1.5f);

    [SerializeField, Min(3f)] private float cameraSize = 5.5f;
    [SerializeField, HideInInspector] private int layoutVersion;
    private readonly List<Object> owned = new();
    private readonly Dictionary<RectInt, Sprite> sprites = new();
    private readonly Dictionary<int, Tile> tiles = new();
    private Texture2D atlas;
    private Camera view;
    private Transform player;
    private SpriteRenderer playerView;
    private HouseRoom house;
    private GameManager game;
    private SpriteRenderer stream;
    private readonly Transform[] ripples = new Transform[8];
    public bool InsideHouse => house != null && house.Inside;
    internal Berta Cow { get; private set; }
    internal GardenGround Garden { get; private set; }
    internal GardenFences Fences { get; private set; }
    private bool overview;
    private Vector2 cameraVelocity;
    private float zoomVelocity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= LoadCountryside;
        SceneManager.sceneLoaded += LoadCountryside;
        LoadCountryside(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void LoadCountryside(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single ||
            (scene.path != "Assets/Filemonasave.unity" && scene.path != "Assets/Scenes/SampleScene.unity"))
            return;

        if (Camera.main == null)
        {
            Debug.LogError("La campiña necesita una Main Camera.");
            return;
        }

        CountrysideMap map = null;
        foreach (var item in scene.GetRootGameObjects())
            if (item.TryGetComponent(out CountrysideMap existing))
            {
                map = existing;
                break;
            }

        if (map != null && map.layoutVersion < CurrentLayout)
        {
            map.gameObject.SetActive(false);
            Destroy(map.gameObject);
            map = null;
        }

        if (map == null)
        {
            var texture = Resources.Load<Texture2D>("Campina");
            if (texture == null || texture.width != 1024 || texture.height != 1024)
            {
                Debug.LogError("La campiña necesita Resources/Campina.png (1024 × 1024).");
                return;
            }
            var root = new GameObject("Campiña", typeof(Grid));
            map = root.AddComponent<CountrysideMap>();
            map.atlas = texture;
            texture.filterMode = FilterMode.Point;
            map.BuildGround();
            map.BuildLandmarks();
        }

        map.view = Camera.main;
        map.view.orthographic = true;
        // El mapa horneado y el generado comparten los mismos elementos interactivos.
        if (!map.atlas) map.atlas = Resources.Load<Texture2D>("Campina");
        var art = new Dictionary<string, Sprite>();
        foreach (var sprite in Resources.LoadAll<Sprite>("Huerta")) art.Add(sprite.name, sprite);
        map.AlignExterior(art);
        map.Fences = new GardenFences(map.transform, art);
        map.Garden = new GardenGround(map.transform, map.Terrain(32), art["CursorPala"], map.Fences);
        map.PlacePlayer();
        // Both the baked and generated maps use the same water surface.
        // Add it after indexing beds to keep previously tilled cells loadable.
        map.BuildWater();
        map.Cow = Berta.Spawn(map.transform, new Vector2(11.6f, 10.4f), map.player.GetComponent<BoxCollider2D>());
        map.house = new HouseRoom(map.transform, map.view, map.owned);
        map.UpdateCamera(true);

        // Only hide the original standalone scenery in the prototype while playing it.
        if (scene.path == "Assets/Filemonasave.unity")
            foreach (var item in scene.GetRootGameObjects())
                if ((item.name == "Cocina" || item.name == "Arbustos") && item.TryGetComponent(out SpriteRenderer old))
                    old.enabled = false;
    }

    internal bool TryVault(Vector2 feet, Vector2Int facing, out Collider2D rail, out Vector2 landing) =>
        Fences.TryVault(feet, facing, out rail, out landing);

    private void AlignExterior(Dictionary<string, Sprite> art)
    {
        foreach (Transform child in transform)
        {
            // Las escenas antiguas traían cercas ya montadas. Las nuevas piezas
            // solo se crean al pagar la obra o restaurar el inventario.
            if (child.name is "Poste" or "Travesaños" or "Valla")
            {
                child.gameObject.SetActive(false);
                continue;
            }
            if (child.name == "Casa")
            {
                // La columna 512 aún contiene flores de la baldosa contigua.
                // Recortar seis píxeles por lado conserva el centro y la puerta.
                child.GetComponent<SpriteRenderer>().sprite = Slice(518, 0, 484, 384);
                continue;
            }
            bool roses = child.name == "Flores";
            if (!roses && child.name != "Arbusto") continue;
            var p = child.localPosition;
            // Separar el follaje de los muros de la casa y ajustar a píxeles completos.
            if (roses && Mathf.Abs(p.y - 13.8f) < .01f)
                p.x = p.x < 8 ? 3.125f : 12.875f;
            p.x = Mathf.Round(p.x * 32) / 32;
            p.y = Mathf.Round(p.y * 32) / 32;
            child.localPosition = p;
            var view = child.GetComponent<SpriteRenderer>();
            view.sprite = art[roses ? "Rosal" : "Mata"];
            var footprint = child.GetComponent<BoxCollider2D>();
            footprint.size = new Vector2(1.48f, .38f);
            footprint.offset = new Vector2(0, .25f);
            footprint.edgeRadius = .08f;
            view.sortingOrder = Depth(p.y + footprint.offset.y);
        }
    }

    private void PlacePlayer()
    {
        var controller = FindFirstObjectByType<PlayerController2D>();
        if (controller == null)
            controller = new GameObject("Player").AddComponent<PlayerController2D>();
        player = controller.transform;
        playerView = controller.GetComponent<SpriteRenderer>();
        var body = controller.GetComponent<Rigidbody2D>();
        body.position = Spawn + Vector2.up * FootOffset;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        if (!controller.TryGetComponent(out BoxCollider2D feet))
            feet = controller.gameObject.AddComponent<BoxCollider2D>();
        feet.offset = Vector2.down * FootOffset;
        feet.size = new Vector2(.48f, .25f);
        feet.edgeRadius = .035f;
    }

    private void LateUpdate()
    {
        if (!player || !view) return;
        if (InsideHouse)
        {
            house.Frame(playerView, (Vector2)player.position - Vector2.up * FootOffset);
            return;
        }
        UpdateWater();
        if (CharacterMenu.BlocksGameplay) return;
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            overview = !overview;

        Vector2 feet = (Vector2)player.position - Vector2.up * FootOffset;
        playerView.sortingOrder = Depth(feet.y);
        UpdateCamera(false);
    }

    internal bool ContainsPlayer(Vector2 position)
    {
        float y = position.y - FootOffset;
        return position.x >= 0 && position.x <= Width && y >= 0 && y <= Height - 1.5f ||
               HouseRoom.Contains(new Vector2(position.x, y));
    }

    internal void WalkThroughDoor(Vector2 outside)
    {
        Vector2 feet = InsideHouse ? outside + Vector2.down * .85f : HouseRoom.Entrance;
        var body = player.GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.zero;
        body.position = feet + Vector2.up * FootOffset;
        player.position = body.position;
        SnapCamera();
    }

    internal void SnapCamera()
    {
        overview = false;
        cameraVelocity = Vector2.zero;
        zoomVelocity = 0;
        Vector2 feet = (Vector2)player.position - Vector2.up * FootOffset;
        house.SetInside(HouseRoom.Contains(feet));
        // Una posición válida en la versión anterior puede solaparse ahora
        // con un mueble o con un obstáculo de la campiña.
        Physics2D.SyncTransforms();
        var feetBox = player.GetComponent<BoxCollider2D>();
        var overlaps = new Collider2D[2];
        if (!InsideHouse && Cow) Cow.ClearRestoredFences(overlaps);
        bool Clear(Vector2 p)
        {
            int count = Physics2D.OverlapBox(p, feetBox.size + Vector2.one * (2 * feetBox.edgeRadius),
                0f, default(ContactFilter2D), overlaps);
            return count == 0 || (count == 1 && overlaps[0] == feetBox);
        }
        if (!Clear(feet))
        {
            Vector2 safe = InsideHouse ? HouseRoom.Entrance : Spawn;
            if (!InsideHouse)
            {
                float best = float.PositiveInfinity;
                for (int y = 0; y < Height - 2; y++)
                for (int x = 0; x < Width; x++)
                {
                    Vector2 candidate = new(x + .5f, y + .5f);
                    float distance = (candidate - feet).sqrMagnitude;
                    if (distance >= best || !Clear(candidate)) continue;
                    best = distance;
                    safe = candidate;
                }
            }
            feet = safe;
            player.position = feet + Vector2.up * FootOffset;
            player.GetComponent<Rigidbody2D>().position = player.position;
        }
        if (InsideHouse) house.Frame(playerView, feet);
        else
        {
            playerView.sortingOrder = Depth(feet.y);
            UpdateCamera(true);
        }
    }

    private void UpdateCamera(bool snap)
    {
        Vector2 feet = (Vector2)player.position - Vector2.up * FootOffset;
        float aspect = view.aspect;
        float halfHeight = overview ? Mathf.Max(Height * .5f, Width * .5f / aspect)
            : Mathf.Min(cameraSize, Mathf.Min(Height * .5f, Width * .5f / aspect));
        view.orthographicSize = snap ? halfHeight :
            Mathf.SmoothDamp(view.orthographicSize, halfHeight, ref zoomVelocity, .2f);
        float visibleHalfHeight = view.orthographicSize;
        float visibleHalfWidth = visibleHalfHeight * aspect;
        float x = overview ? Width * .5f : Mathf.Clamp(feet.x, visibleHalfWidth, Width - visibleHalfWidth);
        float y = overview ? Height * .5f : Mathf.Clamp(feet.y + 2.1f, visibleHalfHeight, Height - visibleHalfHeight);
        Vector2 target = new(x, y);
        Vector2 current = view.transform.position;
        Vector2 position = snap ? target : Vector2.SmoothDamp(current, target, ref cameraVelocity, .16f);
        position.x = Mathf.Clamp(position.x, Mathf.Min(visibleHalfWidth, Width * .5f),
            Mathf.Max(Width - visibleHalfWidth, Width * .5f));
        position.y = Mathf.Clamp(position.y, Mathf.Min(visibleHalfHeight, Height * .5f),
            Mathf.Max(Height - visibleHalfHeight, Height * .5f));
        view.transform.position = new Vector3(position.x, position.y, -10f);
    }

    // Two-tile lanes connect the front steps, produce stand and north garden.
    // The four short lanes in the middle enclose a flower garden.
    private static readonly RectInt[] Lanes =
    {
        new(7, 9, 2, 5), new(5, 9, 28, 2), new(5, 7, 2, 2),
        new(18, 4, 2, 5), new(18, 4, 7, 2),
        new(15, 11, 2, 20), new(8, 22, 7, 2), new(7, 22, 2, 9),
        new(9, 29, 6, 2), new(15, 29, 22, 2),
        new(31, 11, 2, 14), new(33, 17, 8, 2), new(33, 23, 8, 2),
        new(39, 19, 2, 4), new(35, 25, 2, 12), new(37, 35, 20, 2),
        new(41, 19, 16, 2), new(46, 21, 2, 6), new(55, 21, 2, 14),
        new(55, 9, 2, 10), new(33, 9, 22, 2), new(57, 14, 9, 2)
    };

    private static bool Road(int x, int y)
    {
        var point = new Vector2Int(x, y);
        foreach (var lane in Lanes)
            if (lane.Contains(point)) return true;
        return false;
    }

    private static int RoadTile(int x, int y)
    {
        bool porch = y == 13 && (x == 7 || x == 8);
        int edges = 0;
        if (!porch && !Road(x, y + 1)) edges |= 1;
        if (!Road(x + 1, y)) edges |= 2;
        if (!Road(x, y - 1)) edges |= 4;
        if (!Road(x - 1, y)) edges |= 8;
        if (edges == 0)
        {
            if (!Road(x + 1, y + 1)) return 72;
            if (!Road(x + 1, y - 1)) return 73;
            if (!Road(x - 1, y - 1)) return 74;
            if (!Road(x - 1, y + 1)) return 75;
        }
        return 56 + edges;
    }

    private static bool Cultivated(int x, int y) =>
        x >= 2 && x < 10 && y >= 3 && y < 7 ||
        x >= 42 && x < 54 && y >= 27 && y < 33;

    private void BuildGround()
    {
        var grass = Layer("Pradera", -50);
        var path = Layer("Camino", -40);
        var field = Layer("Huerta", -30);
        var details = Layer("Hierba", -20);
        var random = new System.Random(1842);
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var cell = new Vector3Int(x, y);
            // Clear verges, scattered shoots and small groups of daisies in the meadow.
            float patch = Mathf.PerlinNoise(x * .22f + 8.2f, y * .22f);
            int tile = patch > .69f ? random.Next(3, 6) :
                patch > .48f ? random.Next(0, 3) : 0;
            grass.SetTile(cell, Terrain(tile));
            if (Road(x, y))
                path.SetTile(cell, Terrain(RoadTile(x, y)));
            else if (!Cultivated(x, y) && patch > .55f && random.Next(8) == 0)
                details.SetTile(cell, Terrain(random.Next(48, 51)));
        }
        // Keep the cell keys of every harvest from earlier saves.
        PlantField(field, 2, 3, 8, 4);
        PlantField(field, 42, 27, 12, 6);
    }

    private void PlantField(Tilemap field, int originX, int originY, int width, int height)
    {
        int[,] beds = { { 45, 46, 47 }, { 43, 38, 44 }, { 40, 41, 42 } };
        int[] crops = { 0, 128, 528, 656, 784 };
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
        {
            int id = beds[y == 0 ? 0 : y == height - 1 ? 2 : 1,
                x == 0 ? 0 : x == width - 1 ? 2 : 1];
            field.SetTile(new Vector3Int(originX + x, originY + y), Terrain(id));
            int crop = (x / 3 + y / 3) % crops.Length;
            var plant = Slice(crops[crop], 904, 128, 120);
            Prop(CropData.NameFor(crop), plant, originX + x + .5f, originY + y + .105f)
                .localScale = Vector3.one * .43f;
        }
    }

    private void BuildLandmarks()
    {
        var house = Prop("Casa", Slice(518, 0, 484, 384), 8, 14);
        Footprint(house, 6.77f, 3.14f, .4f);
        foreach (float side in new[] { -1f, 1f })
        {
            Tree(8 + side * 5.65f, 16.5f, Species.Cerezo);
            Bush(8 + side * 4.75f, 13.8f, true);
            Pot(8 + side * 1.45f, 13.55f);
        }

        // Kitchen garden and the farm stand share the south lane.
        Hay(11.6f, 4.5f);
        Bush(12.9f, 6.7f, true);
        Tree(14, 3, Species.Melocotonero);
        Solid("Jeep", Slice(512, 384, 192, 126), 21.6f, 6.15f, 2.72f, 1.04f, .12f);
        Solid("Sacos", Slice(704, 384, 70, 64), 23.74f, 6.15f, .92f, .62f, .09f);
        Solid("Caja", Slice(780, 384, 70, 76), 24.9f, 6.15f, .92f, .76f, .1f);
        Bush(26.5f, 4.3f, true);
        Tree(27.4f, 6.1f);
        Hay(28.15f, 3.2f);

        Pond("Estanque", 26, 12.4f);
        Pond("Estanque del norte", 62.4f, 26.5f);

        // A ring of blooms at the crossroads and a shaded orchard to the west.
        Tree(36, 20.25f, Species.Cerezo);
        Bush(34.3f, 19.55f, true);
        Bush(37.7f, 19.55f, true);
        Pot(36, 19.45f);
        for (int i = 0; i < 4; i++)
        for (int j = 0; j < 3; j++)
            Tree(19.1f + i * 3.12f, 18.9f + j * 3.45f, Species.Melocotonero);
        Bush(18.8f, 23.7f, true);
        Bush(28.6f, 23.7f, true);
        Tree(11.9f, 25.8f, Species.Cerezo);
        Bush(10.65f, 25.3f);
        Bush(13.1f, 25.3f, true);

        Pot(45.3f, 25.25f);
        Pot(48.7f, 25.25f);
        Hay(42.4f, 23.8f);
        Tree(51.5f, 22.25f, Species.Cerezo);
        Bush(53.45f, 22.55f);
        Tree(39, 29.6f, Species.Melocotonero);
        Bush(39.45f, 28f, true);
        Bush(66.9f, 14.25f, true);
        Pot(65.35f, 16.25f);
        Pot(63.5f, 16.25f);

        // Framed clearings instead of isolated props on the walking paths.
        foreach (var p in new Vector2[] {
            new(4, 22), new(3.7f, 29), new(10, 35), new(21, 34.7f),
            new(30, 33.4f), new(44, 14.4f), new(51.5f, 13.1f),
            new(61.5f, 18.7f), new(65.5f, 34.8f), new(36, 5), new(50, 4.3f),
            new(62.2f, 7.5f) })
            Grove(p.x, p.y);

        // A slightly staggered woodland edge leaves passages around both gardens.
        var random = new System.Random(91);
        for (int x = 2; x <= 70; x += 3)
        {
            Tree(x, 39.3f + random.Next(8) * .11f, x % 4 == 0 ? Species.Roble : Species.Pino);
            if (x > 29) Tree(x, .25f + random.Next(6) * .1f, x % 4 == 0 ? Species.Cerezo : Species.Roble);
        }
        for (int y = 4; y <= 37; y += 3)
        {
            Tree(69.3f + random.Next(8) * .15f, y, y % 5 == 0 ? Species.Roble : Species.Pino);
            if (y >= 19) Tree(1.8f + random.Next(5) * .18f, y, y % 4 == 0 ? Species.Cerezo : Species.Roble);
        }
        Block("Norte", Width / 2f, Height - 1f, Width, 1);
        Block("Sur", Width / 2f, -.5f, Width, 1);
        Block("Este", Width + .5f, Height / 2f, 1, Height);
        Block("Oeste", -.5f, Height / 2f, 1, Height);
    }

    private void Grove(float x, float y)
    {
        int variant = Mathf.RoundToInt(x + y) % 3;
        float side = variant == 0 ? -1 : 1;
        Tree(x - side * 1.35f, y + 1.1f, y > 30 ? Species.Pino : Species.Roble);
        Tree(x + side * 1.2f, y + .45f, variant == 1 ? Species.Cerezo : Species.Roble);
        Bush(x - side * .55f, y - .35f, variant == 2);
        if (variant != 2) Bush(x + side * 1.3f, y - .9f, variant == 0);
    }

    private void Pond(string name, float x, float y)
    {
        var pond = Prop(name, Slice(0, 576, 528, 328), x, y);
        pond.GetComponent<SpriteRenderer>().sortingOrder = -10;
        // Trace the water, leaving the sandy shoreline walkable on both ponds.
        pond.gameObject.AddComponent<PolygonCollider2D>().points = new Vector2[] {
            new(-3.76f, 1.94f), new(-3.27f, 3.26f), new(-2.39f, 4.02f),
            new(-.7f, 3.99f), new(.2f, 4.57f), new(1.53f, 4.5f),
            new(2.1f, 4.08f), new(2.37f, 3.1f), new(3.28f, 2.78f),
            new(3.78f, 2.05f), new(3.47f, 1.25f), new(2.56f, .61f),
            new(.05f, .64f), new(-1.4f, .48f), new(-2.85f, .73f), new(-3.6f, 1.3f)
        };
        Tree(x - 4.9f, y + 2.6f, Species.Cerezo);
        Bush(x - 4.25f, y + .55f);
        Bush(x + 3.7f, y + 3.55f, true);
        Bush(x + 4f, y + .1f);
    }

    private Sprite WaterArt(int width, int height, System.Func<int, int, Color32> sample)
    {
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            pixels[y * width + x] = sample(x, y);
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height),
            new Vector2(.5f, 0), TileSize, 0, SpriteMeshType.FullRect);
        owned.Add(sprite);
        owned.Add(texture);
        return sprite;
    }

    // x grows uphill. The water glints move west and downhill toward the SW edge.
    private static float StreamY(float x) => Stream.y + (x - Stream.x) * .075f + Mathf.Sin(x * 1.65f) * .13f;

    private void BuildWater()
    {
        game = FindFirstObjectByType<GameManager>();
        Color32 stone = MenuCanvas.Rgb(0xE7D8C4), shadow = MenuCanvas.Rgb(0xB8A8C9),
            ink = MenuCanvas.Rgb(0x503549), cloud = MenuCanvas.Rgb(0xDCEEF5);
        var well = WaterArt(64, 64, (x, y) =>
        {
            int dx = x - 32, dy = y - 25;
            int oval = dx * dx + 4 * dy * dy;
            if (oval < 370) return dy > 2 ? ink : MenuCanvas.Rgb(0x78B1C6);
            if (oval < 720) return oval > 615 || oval < 430 ? ink : stone;
            if (y < 25 && dx * dx + 4 * Mathf.Min(0, y - 16) * Mathf.Min(0, y - 16) < 670)
                return y == 16 || (x + y / 8 * 7) % 14 == 0 ? ink : shadow;
            if (y > 24 && y < 47 && (Mathf.Abs(dx) is >= 21 and <= 24 || (x == 32 && y > 35))) return ink;
            if (y >= 44 && y < 63 && Mathf.Abs(dx) < 31 - (y - 44) * 1.5f)
                return y < 47 ? ink : MenuCanvas.Rgb(0x8E3B52);
            return default;
        });
        Prop("Pozo alto", well, Well.x, Well.y);

        const int width = 12 * TileSize;
        var water = WaterArt(width, 2 * TileSize, (x, y) =>
        {
            float distance = Mathf.Abs(y + TileSize * .5f - TileSize * StreamY(x / (float)TileSize));
            float edge = 29 + Mathf.Sin(x * .084f) * 3 - Mathf.Max(0, x - width + 34);
            if (distance > edge) return default;
            if (distance > edge - 4) return cloud;
            return distance > edge - 11 ? new Color32(235, 241, 255, 255) : new Color32(194, 213, 226, 255);
        });
        stream = Prop("Arroyo del suroeste", water, Stream.x, .5f).GetComponent<SpriteRenderer>();
        stream.sortingOrder = -35;
        var foam = WaterArt(18, 4, (x, y) => y == (x / 6) || y == (x / 6) + 1 ? cloud : default);
        for (int i = 0; i < ripples.Length; i++)
        {
            ripples[i] = Prop("Corriente", foam, 0, 0);
            ripples[i].GetComponent<SpriteRenderer>().sortingOrder = stream.sortingOrder + 1;
        }
        UpdateWater();
    }

    private void UpdateWater()
    {
        if (!stream) return;
        if (!game) game = FindFirstObjectByType<GameManager>();
        var quality = game ? game.WaterQuality : WaterQuality.Clean;
        stream.color = quality switch
        {
            WaterQuality.Leachate => MenuCanvas.Rgb(0xB7AE71),
            WaterQuality.Blood => MenuCanvas.Rgb(0xB34462),
            _ => MenuCanvas.Rgb(0x95DAEA)
        };
        for (int i = 0; i < ripples.Length; i++)
        {
            float x = Mathf.Repeat(i * 1.4f - Time.time * .8f, 11.3f);
            float y = StreamY(x) + ((i % 3) - 1) * .18f;
            ripples[i].localPosition = new Vector3(x, y, 0);
        }
    }

    private enum Species { Roble, Cerezo, Melocotonero, Pino }
    private readonly Sprite[] trees = new Sprite[4];

    private void Tree(float x, float y, Species kind = Species.Roble)
    {
        int index = (int)kind;
        if (!trees[index])
        {
            string label = $"Arboleda_{kind}";
#if UNITY_EDITOR
            if (catalog.TryGetValue(label, out var saved)) trees[index] = saved as Sprite;
#endif
            if (!trees[index])
            {
                var sheet = Resources.Load<Texture2D>("Arboleda");
                float side = sheet.width / 2f;
                var rect = new Rect(index % 2 * side, (1 - index / 2) * side, side, side);
                // Each row has different transparent padding below the roots.
                var pivot = new Vector2(.5f, index < 2 ? .058f : .025f);
                var sprite = Sprite.Create(sheet, rect, pivot, side / 3.45f, 0,
                    SpriteMeshType.FullRect, Vector4.zero, false);
                sprite.name = label;
                trees[index] = sprite;
                owned.Add(sprite);
            }
        }
        Solid(kind.ToString(), trees[index], x, y, kind == Species.Pino ? .68f : .8f, .42f, .04f);
    }

    private void Bush(float x, float y, bool flowers = false)
    {
        if (flowers) Solid("Flores", Slice(868, 672, 146, 134), x, y, 1.82f, .85f, .12f);
        else Solid("Arbusto", Slice(744, 672, 124, 96), x, y, 1.52f, .72f, .1f);
    }

    private void Pot(float x, float y) =>
        Solid("Maceta", Slice(192, 384, 64, 64), x, y, .42f, .28f, .13f);

    private void Hay(float x, float y)
    {
        Solid("Paca", Slice(256, 384, 64, 64), x, y, .81f, .52f, .16f);
        Solid("Paca redonda", Slice(320, 384, 64, 64), x + 1, y, .76f, .47f, .15f);
    }

    private void Solid(string label, Sprite sprite, float x, float y, float w, float h, float bottom) =>
        Footprint(Prop(label, sprite, x, y), w, h, bottom);

    private static void Footprint(Transform prop, float width, float height, float bottom)
    {
        var box = prop.gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width, height);
        box.offset = Vector2.up * (bottom + height * .5f);
        box.edgeRadius = .04f;
        prop.GetComponent<SpriteRenderer>().sortingOrder = Depth(prop.localPosition.y + box.offset.y);
    }

    internal static int Depth(float feetY) => 2000 - Mathf.RoundToInt(feetY * 32);

    private Transform Prop(string label, Sprite image, float x, float y)
    {
        var item = new GameObject(label, typeof(SpriteRenderer));
        item.transform.SetParent(transform, false);
        item.transform.localPosition = new Vector3(x, y, 0);
        var renderer = item.GetComponent<SpriteRenderer>();
        renderer.sprite = image;
        renderer.sortingOrder = Depth(y);
        return item.transform;
    }

    private void Block(string label, float x, float y, float width, float height)
    {
        var item = new GameObject(label, typeof(BoxCollider2D));
        item.transform.SetParent(transform, false);
        item.transform.localPosition = new Vector3(x, y, 0);
        item.GetComponent<BoxCollider2D>().size = new Vector2(width, height);
    }

    private Tilemap Layer(string label, int order)
    {
        var layer = new GameObject(label, typeof(Tilemap), typeof(TilemapRenderer));
        layer.transform.SetParent(transform, false);
        layer.GetComponent<TilemapRenderer>().sortingOrder = order;
        return layer.GetComponent<Tilemap>();
    }

    private Tile Terrain(int index)
    {
        if (tiles.TryGetValue(index, out var tile)) return tile;
#if UNITY_EDITOR
        if (catalog.TryGetValue($"Terreno_{index}", out var saved) && saved is Tile baked)
            return tiles[index] = baked;
#endif
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.name = $"Terreno_{index}";
        tile.sprite = index >= 72
            ? Slice(528 + (index - 72) * TileSize, 816, TileSize, TileSize, true)
            : Slice(index % 8 * TileSize, index / 8 * TileSize, TileSize, TileSize, true);
        tile.colliderType = Tile.ColliderType.None;
        tiles.Add(index, tile);
        owned.Add(tile);
        return tile;
    }

    private Sprite Slice(int x, int y, int width, int height, bool centered = false)
    {
        var key = new RectInt(x, y, width, height);
        if (sprites.TryGetValue(key, out var image)) return image;
        string label = $"Campina_{x}_{y}_{width}_{height}_{centered}";
#if UNITY_EDITOR
        if (catalog.TryGetValue(label, out var saved) && saved is Sprite baked)
            return sprites[key] = baked;
#endif
        var rect = new Rect(x, atlas.height - y - height, width, height);
        image = Sprite.Create(atlas, rect, new Vector2(.5f, centered ? .5f : 0f),
            TileSize, 0, SpriteMeshType.FullRect, Vector4.zero, false);
        image.name = label;
        sprites.Add(key, image);
        owned.Add(image);
        return image;
    }

    private void OnDestroy()
    {
        if (!Application.isPlaying) return;
        foreach (var item in owned) Destroy(item);
    }

#if UNITY_EDITOR
    public int LayoutVersion => layoutVersion;
    public IReadOnlyList<Object> GeneratedAssets => owned;

    private readonly Dictionary<string, Object> catalog = new();

    public void BuildForEditor(IEnumerable<Object> existing)
    {
        layoutVersion = CurrentLayout;
        foreach (var asset in existing)
            if (asset) catalog[asset.name] = asset;
        atlas = Resources.Load<Texture2D>("Campina");
        if (atlas == null || atlas.width != 1024 || atlas.height != 1024)
            throw new System.InvalidOperationException("No se encontró Campina.png de 1024 × 1024.");
        BuildGround();
        BuildLandmarks();
    }

    public void PrepareEditorPreview(Camera sceneCamera, PlayerController2D controller)
    {
        view = sceneCamera;
        player = controller.transform;
        playerView = controller.GetComponent<SpriteRenderer>();
        player.position = Spawn + Vector2.up * FootOffset;
        playerView.sortingOrder = Depth(Spawn.y);
        view.orthographic = true;
        UpdateCamera(true);
    }
#endif
}
