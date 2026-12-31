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
        foreach (var renderer in map.GetComponentsInChildren<SpriteRenderer>())
            Reserve(renderer.bounds);
        foreach (var obstacle in map.GetComponentsInChildren<Collider2D>())
            Reserve(obstacle.bounds);

        root = new GameObject("Bancales").transform;
        root.SetParent(map, false);
        preview = new GameObject("Destino de la pala").AddComponent<SpriteRenderer>();
        preview.transform.SetParent(root, false);
        preview.sprite = cursor;
        // Sobre el suelo, por debajo de Filomena y los objetos del mundo.
        preview.sortingOrder = 1;
        preview.enabled = false;
    }

    private void Reserve(Bounds bounds)
    {
        int right = Mathf.CeilToInt(bounds.max.x - .001f);
        int top = Mathf.CeilToInt(bounds.max.y - .001f);
        for (int y = Mathf.FloorToInt(bounds.min.y + .001f); y < top; y++)
        for (int x = Mathf.FloorToInt(bounds.min.x + .001f); x < right; x++)
            blocked.Add(new Vector2Int(x, y));
    }

    internal bool IsGrass(Vector2Int cell)
    {
        if (cell.x < 0 || cell.x >= CountrysideMap.Width || cell.y < 0 ||
            cell.y >= CountrysideMap.Height - 2 || blocked.Contains(cell)) return false;
        var tile = (Vector3Int)cell;
        return grass.HasTile(tile) && !roads.HasTile(tile) && (!fields.HasTile(tile) || dug.ContainsKey(cell));
    }

    internal bool Preview(Vector2Int cell, CrowFlock flock, bool pressed)
    {
        Vector2 center = (Vector2)cell + Vector2.one * .5f;
        bool valid = IsGrass(cell) && !dug.ContainsKey(cell) && !flock.Occupies(cell) && ClearOfObstacles(center);
        if (pressed && !valid) flashUntil = Time.time + .22f;
        preview.enabled = true;
        preview.transform.position = center;
        preview.color = valid ? new Color32(163, 255, 212, 225) :
            Time.time < flashUntil ? new Color32(255, 64, 91, 255) : new Color32(255, 144, 160, 214);
        return valid;
    }

    private bool ClearOfObstacles(Vector2 center)
    {
        // El margen de contacto de Physics2D alcanza los bordes del bancal
        // vecino. Esos tramos están dentro de su casilla y Enclose los une.
        // Mantener la consulta de tamaño completo para los pies y demás objetos.
        Physics2D.OverlapBox(center, Vector2.one, 0, default(ContactFilter2D), overlaps);
        foreach (var obstacle in overlaps)
            if (!obstacle.transform.IsChildOf(root)) return false;
        return true;
    }

    internal void HidePreview() => preview.enabled = false;

    internal SpriteRenderer Till(Vector2Int cell, bool open)
    {
        var tile = (Vector3Int)cell;
        dug.Add(cell, details.GetTile(tile));
        details.SetTile(tile, null);
        fields.SetTile(tile, soil);
        var bed = new GameObject("Bancal").transform;
        bed.SetParent(root, false);
        bed.position = tile;
        fences.Enclose(cell, bed, open);
        var plant = new GameObject("Cultivo").AddComponent<SpriteRenderer>();
        plant.transform.SetParent(bed, false);
        plant.transform.localPosition = new Vector3(.5f, .105f, 0);
        plant.transform.localScale = Vector3.one * .43f;
        plant.sortingOrder = CountrysideMap.Depth(cell.y + .105f);
        plant.enabled = false;
        return plant;
    }

    internal bool GateOpen(Vector2Int cell) => fences.IsOpen(cell);

    internal void ResetBeds()
    {
        HidePreview();
        fences.ForgetDugBeds();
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
