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

    // Coordinates on Casita.png, measured from the top left. Use the same
    // footprints for collision and for checking a saved position before loading.
    private static readonly Rect Floor = Rect.MinMaxRect(24, 400, 1510, 917);
    private static readonly Rect[] Furniture =
    {
        Rect.MinMaxRect(1297, 393, 1510, 510), // cama
        Rect.MinMaxRect(565, 560, 962, 688),   // mesa y taburetes
        Rect.MinMaxRect(706, 499, 821, 560),   // flores sobre la mesa
        Rect.MinMaxRect(24, 697, 238, 917),    // librero
        Rect.MinMaxRect(1266, 776, 1510, 917)  // macetas
    };

    private readonly GameObject room;
    private readonly List<GameObject> hidden = new();
    private readonly Camera camera;
    private readonly CameraClearFlags outdoorClearFlags;
    private readonly Color outdoorBackground;
    internal bool Inside => room.activeSelf;

    internal HouseRoom(Transform map, Camera view)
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

        AddBlock(Rect.MinMaxRect(0, 0, 1536, Floor.yMin));
        AddBlock(Rect.MinMaxRect(0, Floor.yMax, 1536, 1024));
        AddBlock(Rect.MinMaxRect(-48, 0, Floor.xMin, 1024));
        AddBlock(Rect.MinMaxRect(Floor.xMax, 0, 1584, 1024));
        foreach (Rect bounds in Furniture) AddBlock(bounds);
    }

    private static Vector2 FromPixel(Vector2 point) =>
        Center + (point - HalfImage) * new Vector2(1, -1) / PixelsPerUnit;

    private static Vector2 Pixel(Vector2 feet) =>
        HalfImage + (feet - Center) * new Vector2(1, -1) * PixelsPerUnit;

    private void AddBlock(Rect bounds)
    {
        var wall = room.AddComponent<BoxCollider2D>();
        wall.offset = FromPixel(bounds.center) - Center;
        wall.size = bounds.size / PixelsPerUnit;
    }

    internal static bool Contains(Vector2 feet)
    {
        Vector2 point = Pixel(feet);
        if (!Floor.Contains(point)) return false;
        foreach (Rect obstacle in Furniture)
            if (obstacle.Contains(point)) return false;
        return true;
    }

    internal static Place Nearby(Vector2 feet)
    {
        Vector2 p = Pixel(feet);
        if (p.y >= 803 && p.x >= 635 && p.x <= 895) return Place.Door;
        if (p.y <= 605 && p.x >= 1200) return Place.Bed;
        if (p.y <= 528)
        {
            if (p.x < 400) return Place.Cabinet;
            if (p.x < 765) return Place.Sink;
            if (p.x < 1075) return Place.Oven;
        }
        return Place.None;
    }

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
        camera.backgroundColor = inside ? new Color32(82, 27, 47, 255) : outdoorBackground;
    }

    internal void Frame()
    {
        // Fit the complete illustration and reserve a strip below the steps
        // for the interaction prompt on the 1080 × 660 canvas.
        const float halfHeight = 6.25f;
        camera.orthographicSize = halfHeight * Mathf.Max(1f, (1080f / 660f) / camera.aspect);
        camera.transform.position = new Vector3(Center.x, Center.y - .8f, -10f);
    }
}
