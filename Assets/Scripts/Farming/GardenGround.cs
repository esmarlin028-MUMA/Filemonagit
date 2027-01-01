using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// La validación del guardado usa el terreno original. Sólo la pala comprueba
// también los cuerpos que pueden moverse entre la partida y la carga.
internal sealed class GardenGround
{
    private readonly Tilemap grass, roads, fields, details;
    private readonly TileBase soil;
    private readonly Transform root;
    private readonly SpriteRenderer preview;
    private readonly GardenFences fences;
    private readonly HashSet<Vector2Int> blocked = new();
    private readonly Dictionary<Vector2Int, TileBase> dug = new();
    private readonly List<Collider2D> overlaps = new(8);
    private float flashUntil;
    internal Woodland Forest { get; } = new();
    internal Transform Root => root;

    internal GardenGround(Transform map, TileBase soil, Sprite cursor, GardenFences fences)
    {
        this.soil = soil;
        this.fences = fences;
        grass = map.Find("Pradera").GetComponent<Tilemap>();
        roads = map.Find("Camino").GetComponent<Tilemap>();
        fields = map.Find("Huerta").GetComponent<Tilemap>();
        details = map.Find("Hierba").GetComponent<Tilemap>();
        // Indexar también copas, muros, orillas y portones abiertos. Las huellas
        // para caminar son intencionadamente menores que el dibujo de cada objeto.
        Physics2D.SyncTransforms();
        var trunks = new HashSet<Collider2D>();
        foreach (var renderer in map.GetComponentsInChildren<SpriteRenderer>())
        {
            if (Forest.Register(renderer)) trunks.Add(renderer.GetComponent<Collider2D>());
            else blocked.UnionWith(Cells(renderer.bounds));
        }
        foreach (var obstacle in map.GetComponentsInChildren<Collider2D>())
            if (!trunks.Contains(obstacle)) blocked.UnionWith(Cells(obstacle.bounds));

        root = new GameObject("Bancales").transform;
        root.SetParent(map, false);
        preview = new GameObject("Destino de la pala").AddComponent<SpriteRenderer>();
        preview.transform.SetParent(root, false);
        preview.sprite = cursor;
        // Sobre el suelo, por debajo de Filomena y los objetos del mundo.
        preview.sortingOrder = 1;
        preview.enabled = false;
    }

    internal static IEnumerable<Vector2Int> Cells(Bounds bounds)
    {
        int right = Mathf.CeilToInt(bounds.max.x - .001f);
        int top = Mathf.CeilToInt(bounds.max.y - .001f);
        for (int y = Mathf.FloorToInt(bounds.min.y + .001f); y < top; y++)
        for (int x = Mathf.FloorToInt(bounds.min.x + .001f); x < right; x++)
            yield return new Vector2Int(x, y);
    }

    internal bool IsGrass(Vector2Int cell, HashSet<Vector2Int> cleared = null)
    {
        if (cell.x < 0 || cell.x >= CountrysideMap.Width || cell.y < 0 ||
            cell.y >= CountrysideMap.Height - 2 || blocked.Contains(cell) || Forest.Covers(cell, cleared)) return false;
        var tile = (Vector3Int)cell;
        return grass.HasTile(tile) && !roads.HasTile(tile) && (!fields.HasTile(tile) || dug.ContainsKey(cell));
    }

    internal bool IsAvailable(Vector2Int cell, CrowFlock flock)
    {
        if (!IsGrass(cell) || dug.ContainsKey(cell) || fences.HasPiece(cell) || flock.Occupies(cell))
            return false;
        return Physics2D.OverlapBox((Vector2)cell + Vector2.one * .5f, Vector2.one, 0,
            default(ContactFilter2D), overlaps) == 0;
    }

    internal bool Preview(Vector2Int cell, CrowFlock flock, bool pressed)
    {
        Vector2 center = (Vector2)cell + Vector2.one * .5f;
        bool valid = IsAvailable(cell, flock);
        if (pressed && !valid) flashUntil = Time.time + .22f;
        preview.enabled = true;
        preview.transform.position = center;
        preview.color = valid ? new Color32(163, 255, 212, 225) :
            Time.time < flashUntil ? new Color32(255, 64, 91, 255) : new Color32(255, 144, 160, 214);
        return valid;
    }

    internal void HidePreview() => preview.enabled = false;

    internal SpriteRenderer Till(Vector2Int cell)
    {
        var tile = (Vector3Int)cell;
        dug.Add(cell, details.GetTile(tile));
        details.SetTile(tile, null);
        fields.SetTile(tile, soil);
        var bed = new GameObject("Bancal").transform;
        bed.SetParent(root, false);
        bed.position = tile;
        var plant = new GameObject("Cultivo").AddComponent<SpriteRenderer>();
        plant.transform.SetParent(bed, false);
        plant.transform.localPosition = new Vector3(.5f, .105f, 0);
        plant.transform.localScale = Vector3.one * .43f;
        plant.sortingOrder = CountrysideMap.Depth(cell.y + .105f);
        plant.enabled = false;
        return plant;
    }

    internal void ResetBeds()
    {
        HidePreview();
        foreach (var entry in dug)
        {
            fields.SetTile((Vector3Int)entry.Key, null);
            details.SetTile((Vector3Int)entry.Key, entry.Value);
        }
        dug.Clear();
        foreach (Transform child in root)
        {
            if (child == preview.transform) continue;
            child.gameObject.SetActive(false);
            Object.Destroy(child.gameObject);
        }
    }
}
