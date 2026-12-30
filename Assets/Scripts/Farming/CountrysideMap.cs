using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Coordinates start at the southwest corner. The editor can bake this layout into a scene.
public sealed class CountrysideMap : MonoBehaviour
{
    private const int Width = 72;
    private const int Height = 44;
    private const int TileSize = 64;
    private const float FootOffset = .80f;
    private static readonly Vector2 Spawn = new(13.5f, 10.5f);

    [SerializeField, Min(3f)] private float cameraSize = 5.5f;
    [SerializeField, HideInInspector] private int layoutVersion;
    private readonly List<Object> owned = new();
    private readonly Dictionary<RectInt, Sprite> sprites = new();
    private readonly Dictionary<int, Tile> tiles = new();
    private Texture2D atlas;
    private Camera view;
    private Transform player;
    private SpriteRenderer playerView;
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

        if (map != null && map.layoutVersion < 2)
        {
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
        map.PlacePlayer();
        map.UpdateCamera(true);

        // Only hide the original standalone scenery in the prototype while playing it.
        if (scene.path == "Assets/Filemonasave.unity")
            foreach (var item in scene.GetRootGameObjects())
                if ((item.name == "Cocina" || item.name == "Arbustos") && item.TryGetComponent(out SpriteRenderer old))
                    old.enabled = false;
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
        feet.size = new Vector2(.64f, .34f);
        feet.edgeRadius = .05f;
    }

    private void LateUpdate()
    {
        if (!player || !view || CharacterMenu.BlocksGameplay) return;
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            overview = !overview;

        Vector2 feet = (Vector2)player.position - Vector2.up * FootOffset;
        playerView.sortingOrder = Depth(feet.y);
        UpdateCamera(false);
    }

    internal bool ContainsPlayer(Vector2 position)
    {
        float y = position.y - FootOffset;
        return position.x >= 0 && position.x <= Width && y >= 0 && y <= Height - 1.5f;
    }

    internal void SnapCamera()
    {
        overview = false;
        cameraVelocity = Vector2.zero;
        zoomVelocity = 0;
        UpdateCamera(true);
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
        float y = overview ? Height * .5f : Mathf.Clamp(feet.y + 1.5f, visibleHalfHeight, Height - visibleHalfHeight);
        Vector2 target = new(x, y);
        Vector2 current = view.transform.position;
        Vector2 position = snap ? target : Vector2.SmoothDamp(current, target, ref cameraVelocity, .16f);
        position.x = Mathf.Clamp(position.x, Mathf.Min(visibleHalfWidth, Width * .5f),
            Mathf.Max(Width - visibleHalfWidth, Width * .5f));
        position.y = Mathf.Clamp(position.y, Mathf.Min(visibleHalfHeight, Height * .5f),
            Mathf.Max(Height - visibleHalfHeight, Height * .5f));
        view.transform.position = new Vector3(position.x, position.y, -10f);
    }

    // Rows 7 and 8 of the atlas combine the borders of the original Camino tiles.
    // Keep the three exits open by extending the road beyond the map bounds.
    private static bool Road(int x, int y) =>
        (x <= 18 && y >= 9 && y <= 11) ||
        (x >= 6 && x <= 9 && y >= 12 && y <= 13) ||
        (x >= 16 && x <= 18 && y >= 5 && y <= 11) ||
        (x >= 16 && y >= 5 && y <= 7) ||
        (x >= 21 && x <= 23 && y <= 7) ||
        (x >= 34 && x <= 36 && y >= 7 && y <= 37) ||
        (x >= 18 && x <= 60 && y >= 20 && y <= 22) ||
        (x >= 53 && x <= 55 && y >= 21 && y <= 36) ||
        (x >= 35 && y >= 35 && y <= 37);

    private static int RoadTile(int x, int y)
    {
        int edges = 0;
        if (!Road(x, y + 1) && y != 13) edges |= 1;
        if (!Road(x + 1, y)) edges |= 2;
        if (!Road(x, y - 1)) edges |= 4;
        if (!Road(x - 1, y)) edges |= 8;
        // Inside a bend, the missing diagonal needs its own grassy corner.
        if (edges == 0 && y != 13)
        {
            if (!Road(x + 1, y + 1)) return 72;
            if (!Road(x + 1, y - 1)) return 73;
            if (!Road(x - 1, y - 1)) return 74;
            if (!Road(x - 1, y + 1)) return 75;
        }
        return 56 + edges;
    }

    private void BuildGround()
    {
        var grass = Layer("Pradera", -50);
        var path = Layer("Camino", -40);
        var field = Layer("Huerta", -30);
        var details = Layer("Hierba", -20);
        var random = new System.Random(1842);
        int[] meadow = { 0, 0, 0, 0, 1, 2, 2, 2, 3, 3, 4, 5 };
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var cell = new Vector3Int(x, y);
            grass.SetTile(cell, Terrain(meadow[random.Next(meadow.Length)]));
            if (Road(x, y))
                path.SetTile(cell, Terrain(RoadTile(x, y)));
        }

        PlantField(field, 2, 3, 8, 4);
        PlantField(field, 42, 27, 12, 6);

        Vector2Int[] tufts = {
            new(1, 13), new(3, 12), new(2, 17), new(12, 12), new(13, 17), new(14, 18),
            new(16, 14), new(18, 18), new(19, 14), new(21, 16), new(21, 11), new(23, 9),
            new(26, 16), new(30, 16), new(32, 12), new(33, 9), new(34, 18), new(1, 2),
            new(10, 7), new(13, 3), new(15, 1), new(19, 2), new(25, 3), new(33, 2)
        };
        foreach (var p in tufts)
            details.SetTile(new Vector3Int(p.x, p.y), Terrain(random.Next(48, 51)));

        // Sparse, repeatable meadow texture leaves the paths and play areas readable.
        for (int i = 0; i < 540; i++)
        {
            int x = random.Next(1, Width - 1);
            int y = random.Next(1, Height - 1);
            if (Road(x, y) || (x <= 11 && y <= 8) ||
                (x <= 15 && y >= 13) || (x >= 23 && y >= 9 && y <= 16) ||
                (x >= 12 && x <= 15 && y >= 9 && y <= 12) ||
                (x >= 41 && x <= 55 && y >= 26 && y <= 34) ||
                (x >= 48 && x <= 62 && y >= 11 && y <= 19))
                continue;
            details.SetTile(new Vector3Int(x, y), Terrain(random.Next(48, 51)));
        }
    }

    private void PlantField(Tilemap field, int originX, int originY, int width, int height)
    {
        int[,] beds = { { 45, 46, 47 }, { 43, 38, 44 }, { 40, 41, 42 } };
        int[] crops = { 0, 128, 528, 656, 784 };
        string[] names = { "Tomate", "Zanahoria", "Berenjena", "Repollo", "Fresa" };
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
        {
            int id = beds[y == 0 ? 0 : y == height - 1 ? 2 : 1,
                x == 0 ? 0 : x == width - 1 ? 2 : 1];
            field.SetTile(new Vector3Int(originX + x, originY + y), Terrain(id));
            int crop = (x / 3 + y / 3) % crops.Length;
            var plant = Slice(crops[crop], 904, 128, 120);
            Prop(names[crop], plant, originX + x + .5f, originY + y + .125f)
                .localScale = Vector3.one * .5f;
        }
    }

    private void BuildLandmarks()
    {
        Prop("Casa", Slice(512, 0, 496, 384), 8, 14);
        Block("Fachada", 8, 16.9f, 6.875f, 5.1f);
        Fence(2, 5, 13);
        Fence(11, 14, 13);
        Fence(2, 9, 2);
        Fence(26, 33, 1);

        var pond = Prop("Estanque", Slice(0, 576, 528, 328), 27, 10);
        pond.GetComponent<SpriteRenderer>().sortingOrder = -10;
        var bank = pond.gameObject.AddComponent<PolygonCollider2D>();
        // Local coordinates are relative to the bottom centre of the pond.
        bank.points = new Vector2[] {
            new(-3.86f, 1.9f), new(-3.42f, 3.37f), new(-2.4f, 4.12f), new(-.74f, 4.12f),
            new(.15f, 4.65f), new(1.6f, 4.65f), new(2.24f, 4.2f), new(2.43f, 3.26f),
            new(3.47f, 2.83f), new(3.87f, 2.05f), new(3.58f, 1.12f), new(2.6f, .49f),
            new(.05f, .53f), new(-1.5f, .34f), new(-2.99f, .65f), new(-3.74f, 1.22f)
        };

        Prop("Jeep", Slice(512, 384, 192, 126), 28.5f, 2);
        Block("Jeep", 28.5f, 2.65f, 2.76f, 1.06f);
        Prop("Sacos", Slice(704, 384, 70, 64), 30.625f, 2);
        Prop("Caja", Slice(780, 384, 70, 76), 31.75f, 2);
        Block("Sacos y caja", 31.18f, 2.45f, 2.12f, .78f);
        Prop("Paca", Slice(256, 384, 64, 64), 11.5f, 4);
        Prop("Paca redonda", Slice(320, 384, 64, 64), 12.5f, 4);
        Block("Paja", 12, 4.46f, 1.8f, .74f);

        var flowers = Slice(868, 672, 146, 134);
        var shrub = Slice(744, 672, 124, 96);
        var tree = Slice(744, 512, 228, 158);
        var cherry = Slice(528, 512, 208, 250);
        Prop("Flores", flowers, 3.5f, 14);
        Prop("Flores", flowers, 12.5f, 14);
        Prop("Flores", flowers, 32.5f, 15);
        Prop("Arbusto", shrub, 34, 16);
        Prop("Arbusto", shrub, 21, 12);
        Prop("Arbusto", shrub, 1, 6);
        Prop("Arbusto", shrub, 34, 3);
        Prop("Arbusto", shrub, 16, 20);
        Prop("Arbusto", shrub, 25, 19);
        foreach (int x in new[] { 1, 13, 18, 23, 29, 42, 55, 69 })
        {
            var canopy = x == 1 || x == 35 ? cherry : tree;
            float bottom = Height - canopy.rect.height / TileSize;
            var trunk = Prop("Árbol", canopy, x, bottom);
            if (x == 35) trunk.GetComponent<SpriteRenderer>().flipX = true;
            Block("Tronco", x, bottom + .48f, .8f, .6f);
        }

        // A second pond and scattered groves give the larger map distinct destinations.
        var upperPond = Prop("Estanque del norte", Slice(0, 576, 528, 328), 60, 27);
        upperPond.GetComponent<SpriteRenderer>().sortingOrder = -10;
        Block("Orilla del norte", 60, 29.3f, 6.7f, 3.2f);
        foreach (Vector2 point in new[] {
            new Vector2(40, 15), new Vector2(45, 12), new Vector2(50, 17),
            new Vector2(62, 16), new Vector2(67, 23), new Vector2(42, 39),
            new Vector2(58, 40), new Vector2(68, 39) })
        {
            Prop("Árbol", tree, point.x, point.y);
            Block("Tronco", point.x, point.y + .48f, .8f, .6f);
        }
        foreach (Vector2 point in new[] {
            new Vector2(40, 25), new Vector2(48, 35), new Vector2(66, 33),
            new Vector2(27, 30), new Vector2(17, 27) })
            Prop("Flores", flowers, point.x, point.y);

        // Keep the character's head on screen when the feet reach the north edge.
        Block("Norte", Width / 2f, Height - 1f, Width, 1);
        Block("Sur", Width / 2f, -.5f, Width, 1);
        Block("Este", Width + .5f, Height / 2f, 1, Height);
        Block("Oeste", -.5f, Height / 2f, 1, Height);
    }

    private void Fence(int start, int end, int y)
    {
        var post = Slice(864, 384, 16, 58);
        var rails = Slice(888, 384, 48, 58);
        for (int x = start; x <= end; x++)
        {
            Prop("Poste", post, x, y);
            if (x < end) Prop("Travesaños", rails, x + .5f, y);
        }
        Block("Valla", (start + end) * .5f, y + .16f, end - start + .25f, .32f);
    }

    private static int Depth(float feetY) => 1000 - Mathf.RoundToInt(feetY * 32);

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
        var rect = new Rect(x, atlas.height - y - height, width, height);
        image = Sprite.Create(atlas, rect, new Vector2(.5f, centered ? .5f : 0f),
            TileSize, 0, SpriteMeshType.FullRect, Vector4.zero, false);
        image.name = $"Campina_{x}_{y}_{width}_{height}_{centered}";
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

    public void BuildForEditor()
    {
        layoutVersion = 2;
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
