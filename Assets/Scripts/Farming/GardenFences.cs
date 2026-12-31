using System.Collections.Generic;
using UnityEngine;

// La valla se registra por su collider real. Saltar un tramo no desactiva
// las esquinas, los portones ni las colisiones de los demás personajes.
internal sealed class GardenFences
{
    private sealed class Gate
    {
        public BoxCollider2D barrier;
        public SpriteRenderer view;
        public bool Open => !barrier.enabled;
    }

    private readonly Transform root;
    private readonly Dictionary<string, Sprite> art;
    private readonly HashSet<Collider2D> rails = new();
    private readonly List<Gate> gates = new();
    private readonly Dictionary<Vector2Int, Gate> smallGates = new();
    private readonly Dictionary<(Vector2Int, Vector2Int), BoxCollider2D> edges = new();
    private readonly Collider2D[] occupants = new Collider2D[8];
    private readonly RaycastHit2D[] hits = new RaycastHit2D[4];

    internal GardenFences(Transform map, Dictionary<string, Sprite> art, Sprite crossbar)
    {
        this.art = art;
        foreach (Transform child in map)
            if (child.name == "Valla") rails.Add(child.GetComponent<BoxCollider2D>());
        root = new GameObject("Cercas de la huerta").transform;
        root.SetParent(map, false);
        // Las alturas son las bases de los postes de CountrysideMap.Fence.
        Side(1.5f, 1.75f, 7.45f);
        Side(10.5f, 1.75f, 7.45f);
        Entrance(6, 7.45f, 1.5f, crossbar);
        Side(41, 25.8f, 33.55f);
        Side(54, 25.8f, 33.55f);
        Entrance(47, 25.8f, 2, crossbar);
    }

    private SpriteRenderer Piece(Transform parent, Sprite sprite, Vector2 position, float width, float height)
    {
        var view = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        view.transform.SetParent(parent, false);
        view.transform.position = position;
        view.sprite = sprite;
        view.transform.localScale = new Vector3(width / sprite.bounds.size.x, height / sprite.bounds.size.y, 1);
        view.sortingOrder = CountrysideMap.Depth(position.y);
        return view;
    }

    private BoxCollider2D Barrier(Transform parent, Vector2 position, Vector2 size)
    {
        var box = new GameObject("Valla").AddComponent<BoxCollider2D>();
        box.transform.SetParent(parent, false);
        box.transform.position = position;
        box.size = size;
        return box;
    }

    private void Side(float x, float y0, float y1)
    {
        float span = y1 - y0;
        int count = Mathf.RoundToInt(span);
        float step = span / count;
        rails.Add(Barrier(root, new Vector2(x, y0 + .16f + span / 2), new Vector2(.24f, span)));
        for (int i = 0; i < count; i++)
        {
            float y = y0 + i * step;
            Piece(root, art["Lateral"], new Vector2(x, y + .42f + step / 2), .19f, step + .02f);
            if (i > 0) Piece(root, art["Poste"], new Vector2(x, y + .16f), .25f, 1);
        }
    }

    private void Entrance(float x, float y, float halfGap, Sprite crossbar)
    {
        foreach (int side in new[] { -1, 1 })
        {
            float mid = x + side * ((halfGap + 1) / 2);
            Piece(root, crossbar, new Vector2(mid + side * .0625f, y), halfGap - .125f - 1, 58f / 64);
            Barrier(root, new Vector2(mid - side * .125f, y + .16f), new Vector2(halfGap - .75f, .32f));
        }
        gates.Add(MakeGate(root, new Vector2(x, y + .16f), false));
    }

    private Gate MakeGate(Transform parent, Vector2 center, bool small)
    {
        float width = small ? 1 : 2;
        var gate = new Gate
        {
            view = Piece(parent, art["Porton"], center, width, width / 2),
            barrier = Barrier(parent, center, small ? new Vector2(.96f, .08f) : new Vector2(1.5f, .32f))
        };
        gate.barrier.name = "Portón";
        return gate;
    }

    private void SetOpen(Gate gate, bool open)
    {
        gate.barrier.enabled = !open;
        gate.view.sprite = art[open ? "Abierto" : "Porton"];
    }

    internal int OpenMask
    {
        get => (gates[0].Open ? 1 : 0) | (gates[1].Open ? 2 : 0);
        set
        {
            SetOpen(gates[0], (value & 1) != 0);
            SetOpen(gates[1], (value & 2) != 0);
        }
    }

    internal bool IsOpen(Vector2Int cell) => smallGates.TryGetValue(cell, out var gate) && gate.Open;

    internal string GatePrompt(Vector2 feet, bool interact)
    {
        Gate nearest = null;
        foreach (var gate in gates)
        {
            Vector2 delta = feet - (Vector2)gate.barrier.transform.position;
            if (Mathf.Abs(delta.x) < 1f && Mathf.Abs(delta.y) < .97f) nearest = gate;
        }
        // En un bancal de una casilla, dejar libre el centro para sembrar.
        var cell = Vector2Int.FloorToInt(feet);
        if (feet.y - cell.y < .4f && smallGates.TryGetValue(cell, out var inside)) nearest = inside;
        else if (feet.y - cell.y > .2f && smallGates.TryGetValue(cell + Vector2Int.up, out var outside))
            nearest = outside;
        if (nearest == null) return null;
        if (interact)
        {
            if (nearest.Open)
            {
                var box = nearest.barrier;
                int count = Physics2D.OverlapBox(box.transform.position, box.size + Vector2.one * .04f,
                    0, default(ContactFilter2D), occupants);
                for (int i = 0; i < count; i++)
                    if (occupants[i].attachedRigidbody) return "Deja libre el paso para cerrar.";
            }
            SetOpen(nearest, !nearest.Open);
        }
        return nearest.Open ? "Enter · Cerrar portón" : "Enter · Abrir portón";
    }

    internal bool TryVault(Vector2 feet, Vector2Int facing, out Collider2D rail, out Vector2 landing)
    {
        rail = null;
        landing = feet;
        int n = Physics2D.Raycast(feet, facing, default(ContactFilter2D), hits, .85f);
        for (int i = 0; i < n; i++)
        {
            var hit = hits[i].collider;
            if (!rails.Contains(hit)) continue;
            var b = hit.bounds;
            bool horizontal = b.size.x > b.size.y;
            if (horizontal != (facing.y != 0)) continue;
            if (horizontal ? Mathf.Abs(feet.x - b.center.x) > b.extents.x - .27f :
                Mathf.Abs(feet.y - b.center.y) > b.extents.y - .18f) continue;
            rail = hit;
            if (horizontal) landing.y = b.center.y + facing.y * (b.extents.y + .4f);
            else landing.x = b.center.x + facing.x * (b.extents.x + .42f);
            return true;
        }
        return false;
    }

    // Los bordes bajos quedan dentro de la casilla. Al ampliar el bancal se
    // retira únicamente el tramo compartido, sin encerrar al jugador entre dos.
    internal void Enclose(Vector2Int cell, Transform parent, bool open)
    {
        foreach (var side in Directions)
        {
            var other = cell + side;
            if (edges.Remove((other, -side), out var shared))
            {
                shared.enabled = false;
                rails.Remove(shared);
                if (side == Vector2Int.up) smallGates.Remove(other);
                Object.Destroy(shared.gameObject);
                continue;
            }
            Vector2 center = (Vector2)cell + Vector2.one * .5f + (Vector2)side * .45f;
            BoxCollider2D edge;
            if (side == Vector2Int.down)
            {
                var gate = MakeGate(parent, center, true);
                gate.view.transform.SetParent(gate.barrier.transform, true);
                smallGates.Add(cell, gate);
                SetOpen(gate, open);
                edge = gate.barrier;
            }
            else
            {
                bool vertical = side.x != 0;
                edge = Barrier(parent, center, vertical ? new Vector2(.08f, 1) : new Vector2(1, .08f));
                Piece(edge.transform, art[vertical ? "LateralBajo" : "VallaBaja"], center,
                    vertical ? .15f : 1, vertical ? 1 : .45f);
                rails.Add(edge);
            }
            edges.Add((cell, side), edge);
        }
    }

    private static readonly Vector2Int[] Directions =
        { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    internal void ForgetDugBeds()
    {
        foreach (var edge in edges.Values) rails.Remove(edge);
        edges.Clear();
        smallGates.Clear();
    }
}
