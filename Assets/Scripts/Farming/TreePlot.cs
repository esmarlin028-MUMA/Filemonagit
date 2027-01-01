using UnityEngine;

// El calendario de Filomena salta de las 22 a las 6. Un día completo
// equivale a la misma hora del día siguiente, también al cambiar de mes.
internal sealed class TreePlot
{
    internal const int DayMinutes = (TimeManager.EndHour - TimeManager.StartHour) * 60;
    private static readonly Vector2 Footprint = new(.62f, .34f);
    private readonly SpriteRenderer view;
    internal BoxCollider2D Trunk { get; }

    private static Vector2 Center(Vector2Int cell) => (Vector2)cell + Vector2.one * .5f;

    // Reservar la huella desde la siembra evita que el árbol crezca sobre
    // Filomena o sobre Berta. El tamaño de la copa no altera la colisión.
    internal static bool HasRoom(Vector2Int cell) =>
        !Physics2D.OverlapBox(Center(cell), Footprint + Vector2.one * .08f, 0);

    internal TreePlot(Transform root, Vector2Int cell)
    {
        Trunk = new GameObject("Manzano").AddComponent<BoxCollider2D>();
        Trunk.transform.SetParent(root, false);
        Trunk.transform.position = Center(cell);
        Trunk.size = Footprint;
        Trunk.edgeRadius = .035f;
        view = new GameObject("Copa").AddComponent<SpriteRenderer>();
        view.transform.SetParent(Trunk.transform, false);
        view.sortingOrder = CountrysideMap.Depth(Trunk.transform.position.y);
    }

    internal void Show(VisualCatalog catalog, Sprite leaves, int remaining, bool regrowing)
    {
        bool grown = regrowing || remaining == 0;
        bool sprout = remaining <= DayMinutes / 2;
        var sprite = grown ? (remaining == 0 ? catalog.AppleTree : leaves)
            : catalog.GrowthIcon(PlayerInventory.AppleSeed, sprout);
        float width = grown ? 2.15f : sprout ? .85f : .45f;
        float scale = width / sprite.bounds.size.x;
        view.sprite = sprite;
        view.transform.localScale = Vector3.one * scale;
        view.transform.localPosition = Vector3.down * (sprite.bounds.min.y * scale + .14f);
    }

    internal void Remove()
    {
        Trunk.gameObject.SetActive(false);
        Object.Destroy(Trunk.gameObject);
    }
}
