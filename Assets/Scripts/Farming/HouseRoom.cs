using System.Collections.Generic;
using UnityEngine;

// The room is separate from the outdoor playfield. Its location also identifies
// indoor saves without adding a second, potentially conflicting location flag.
internal sealed class HouseRoom
{
    internal enum Place { None, Door, Bed, Cabinet, Sink, Oven }

    private const float PixelsPerUnit = 96;
    private static readonly Vector2 Center = new(0, -32);
    private static readonly Vector2 HalfImage = new(768, 512);
    internal static readonly Vector2 Entrance = FromPixel(new Vector2(765, 860));

    // Píxeles de Casita.png desde arriba a la izquierda. La colisión sigue la
    // base de cada mueble. El ramo y las hojas quedan por encima de los pies.
    private static readonly Rect Floor = Rect.MinMaxRect(24, 344, 1510, 917);
    private static readonly Rect Pantry = Rect.MinMaxRect(52, 340, 333, 407);
    private static readonly Rect Counter = Rect.MinMaxRect(333, 340, 800, 402);
    private static readonly Rect Oven = Rect.MinMaxRect(800, 340, 1003, 409);
    private static readonly Rect Bed = Rect.MinMaxRect(1296, 340, 1509, 520);
    private static readonly Rect Doormat = Rect.MinMaxRect(651, 813, 881, 917);

    private readonly GameObject room;
    private readonly List<GameObject> hidden = new();
    private readonly Camera camera;
    private readonly CameraClearFlags outdoorClearFlags;
    private readonly Color outdoorBackground;
    private readonly Material daylight;
    private static readonly int FootPosition = Shader.PropertyToID("_Feet");
    internal bool Inside => room.activeSelf;

    internal HouseRoom(Transform map, Camera view, List<Object> owned)
    {
        camera = view;
        outdoorClearFlags = view.clearFlags;
        outdoorBackground = view.backgroundColor;
        room = new GameObject("Interior de la casita", typeof(SpriteRenderer));
        room.SetActive(false);
        room.transform.SetParent(map, false);
        room.transform.position = Center;
        var background = room.GetComponent<SpriteRenderer>();
        background.sprite = Resources.Load<Sprite>("Casita");
        background.sortingOrder = -100;
        var shader = Resources.Load<Shader>("CasitaLuz");
        if (shader && shader.isSupported)
        {
            daylight = new Material(shader);
            owned.Add(daylight);
            background.sharedMaterial = daylight;

            // Solo el follaje que sobresale de las bases puede tapar al jugador.
            // Las cuatro piezas usan las mismas UV del fondo y comparten material.
            var leaves = new Material(daylight);
            leaves.SetFloat("_Foliage", 1);
            owned.Add(leaves);
            Foliage("Ramo de la mesa", 701, 477, 825, 545);
            Foliage("Hojas sobre el librero", 20, 617, 189, 695);
            Foliage("Flores del cesto", 1245, 705, 1426, 814);
            Foliage("Lavanda", 1401, 672, 1505, 798);

            void Foliage(string label, int x, int y, int right, int baseY)
            {
                var front = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                front.transform.SetParent(room.transform, false);
                front.transform.position = FromPixel(new Vector2(x, baseY));
                var source = background.sprite.texture;
                var rect = new Rect(x, source.height - baseY, right - x, baseY - y);
                front.sprite = Sprite.Create(source, rect, Vector2.zero, PixelsPerUnit, 0,
                    SpriteMeshType.FullRect, Vector4.zero, false);
                owned.Add(front.sprite);
                front.sortingOrder = baseY;
                front.sharedMaterial = leaves;
            }
        }

        AddBlock(Rect.MinMaxRect(0, 0, 1536, Floor.yMin));
        AddBlock(Rect.MinMaxRect(0, Floor.yMax, 1536, 1024));
        AddBlock(Rect.MinMaxRect(-48, 0, Floor.xMin, 1024));
        AddBlock(Rect.MinMaxRect(Floor.xMax, 0, 1584, 1024));
        AddBlock(Pantry);
        AddBlock(Counter);
        AddBlock(Oven);
        AddBlock(Rect.MinMaxRect(1036, 315, 1108, 376), 14); // planta alta
        AddBlock(Rect.MinMaxRect(1193, 308, 1291, 382));     // mesita de noche
        AddBlock(Bed);

        AddBlock(Rect.MinMaxRect(654, 545, 874, 700), 8);   // mesa
        AddBlock(Rect.MinMaxRect(568, 584, 643, 685), 15);  // taburetes
        AddBlock(Rect.MinMaxRect(884, 584, 960, 685), 15);
        AddBlock(Rect.MinMaxRect(30, 695, 241, 912));       // librero
        AddBlock(Rect.MinMaxRect(1290, 814, 1400, 889), 18); // cesto de flores
        AddBlock(Rect.MinMaxRect(1418, 798, 1495, 888), 18); // jarrón
        AddBlock(Rect.MinMaxRect(623, 894, 653, 917));       // postes de entrada
        AddBlock(Rect.MinMaxRect(880, 894, 910, 917));
    }

    private static Vector2 FromPixel(Vector2 point) =>
        Center + (point - HalfImage) * new Vector2(1, -1) / PixelsPerUnit;

    private static Vector2 Pixel(Vector2 feet) =>
        HalfImage + (feet - Center) * new Vector2(1, -1) * PixelsPerUnit;

    private void AddBlock(Rect bounds, float radius = 0)
    {
        var wall = room.AddComponent<BoxCollider2D>();
        wall.offset = FromPixel(bounds.center) - Center;
        // edgeRadius crece hacia fuera. Mantener las dimensiones de la imagen.
        wall.size = (bounds.size - Vector2.one * (2 * radius)) / PixelsPerUnit;
        wall.edgeRadius = radius / PixelsPerUnit;
    }

    // Al cargar, SnapCamera comprueba los pies completos contra los colliders
    // actuales. Una partida anterior puede haber quedado junto a un mueble.
    internal static bool Contains(Vector2 feet) => Floor.Contains(Pixel(feet));

    internal static Place Nearby(Vector2 feet)
    {
        Vector2 p = Pixel(feet);
        if (Doormat.Contains(p)) return Place.Door;
        if (AtFront(p, Pantry)) return Place.Cabinet;
        // Los cajones de la izquierda dan acceso a los gabinetes. Del lavabo
        // hasta la tabla de cortar se trabaja con el recetario.
        if (AtFront(p, Counter)) return p.x < 527 ? Place.Cabinet : Place.Sink;
        if (AtFront(p, Oven)) return Place.Oven;
        if (AtFront(p, Bed) || p.x >= Bed.xMin - 62 && p.x < Bed.xMin &&
            p.y >= 444 && p.y <= Bed.yMax + 32) return Place.Bed;
        return Place.None;
    }

    private static bool AtFront(Vector2 point, Rect footprint) =>
        point.x >= footprint.xMin && point.x < footprint.xMax &&
        point.y >= footprint.yMax && point.y <= footprint.yMax + 84;

    internal void SetInside(bool inside)
    {
        if (inside == Inside) return;
        // Keep the map controller active for the camera and saves. Even a very
        // tall display or the outdoor overview must never reveal the other area.
        if (inside)
        {
            foreach (Transform child in room.transform.parent)
            {
                if (!child.gameObject.activeSelf) continue;
                hidden.Add(child.gameObject);
                child.gameObject.SetActive(false);
            }
        }
        else
        {
            foreach (var item in hidden)
                if (item) item.SetActive(true);
            hidden.Clear();
        }
        room.SetActive(inside);
        camera.clearFlags = inside ? CameraClearFlags.SolidColor : outdoorClearFlags;
        camera.backgroundColor = inside ? new Color32(29, 49, 48, 255) : outdoorBackground;
    }

    internal void Frame(SpriteRenderer player, Vector2 feet)
    {
        Vector2 pixel = Pixel(feet);
        player.sortingOrder = Mathf.RoundToInt(pixel.y);
        if (daylight) daylight.SetVector(FootPosition, new Vector4(pixel.x, pixel.y, 0, 0));
        // Fit the complete illustration and reserve a strip below the steps
        // for the interaction prompt on the 1080 × 660 canvas.
        const float halfHeight = 6.25f;
        camera.orthographicSize = halfHeight * Mathf.Max(1f, (1080f / 660f) / camera.aspect);
        camera.transform.position = new Vector3(Center.x, Center.y - .8f, -10f);
    }
}
