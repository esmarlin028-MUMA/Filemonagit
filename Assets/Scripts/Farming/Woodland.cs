using System.Collections.Generic;
using UnityEngine;

// Los árboles silvestres conservan la misma identidad aunque cambie el orden
// de la jerarquía. La posición se expresa en centésimas de casilla.
internal sealed class Woodland
{
    internal const int Yield = 200;
    private readonly Dictionary<Vector2Int, BoxCollider2D> trees = new();
    private readonly Dictionary<Vector2Int, List<Vector2Int>> canopy = new();
    private readonly HashSet<Vector2Int> felled = new();
    internal Sprite Leaves { get; private set; }

    private static Vector2Int Id(Transform tree) =>
        Vector2Int.RoundToInt((Vector2)tree.localPosition * 100f);

    internal bool Register(SpriteRenderer view)
    {
        if (view.name is not ("Roble" or "Pino" or "Cerezo" or "Melocotonero") ||
            !view.TryGetComponent(out BoxCollider2D trunk)) return false;

        var key = Id(view.transform);
        trees.Add(key, trunk);
        if (view.name == "Roble") Leaves = view.sprite;
        var bounds = view.bounds;
        bounds.Encapsulate(trunk.bounds);
        foreach (var cell in GardenGround.Cells(bounds))
        {
            if (!canopy.TryGetValue(cell, out var covering))
                canopy.Add(cell, covering = new List<Vector2Int>());
            covering.Add(key);
        }
        return true;
    }

    internal bool Covers(Vector2Int cell, HashSet<Vector2Int> saved = null)
    {
        if (!canopy.TryGetValue(cell, out var covering)) return false;
        foreach (var tree in covering)
            if (!(saved ?? felled).Contains(tree)) return true;
        return false;
    }

    private static void SetStanding(BoxCollider2D trunk, bool visible)
    {
        // La casa oculta el exterior con SetActive. Conservar la tala incluso
        // cuando se carga la partida dentro y luego se sale por la puerta.
        trunk.enabled = visible;
        trunk.GetComponent<SpriteRenderer>().enabled = visible;
    }

    internal bool Chop(Collider2D hit)
    {
        var id = Id(hit.transform);
        if (!trees.TryGetValue(id, out var trunk) || trunk != hit || !felled.Add(id)) return false;
        SetStanding(trunk, false);
        return true;
    }

    internal Vector2Int[] Capture()
    {
        var result = new Vector2Int[felled.Count];
        felled.CopyTo(result);
        return result;
    }

    internal bool Validate(Vector2Int[] data, out HashSet<Vector2Int> cleared)
    {
        cleared = new HashSet<Vector2Int>();
        if (data == null) return true;
        if (data.Length > trees.Count) return false;
        foreach (var id in data)
            if (!trees.ContainsKey(id) || !cleared.Add(id)) return false;
        return true;
    }

    internal void Restore(Vector2Int[] data)
    {
        felled.Clear();
        if (data != null) felled.UnionWith(data);
        foreach (var tree in trees) SetStanding(tree.Value, !felled.Contains(tree.Key));
    }
}
