using System.Collections.Generic;
using UnityEngine;

// Sólo las piezas que coloca el jugador existen en este registro.
// Abrir un portón permite el paso, pero su casilla sigue ocupada.
public sealed class GardenFences
{
    [System.Serializable]
    public struct PieceData
    {
        public Vector2Int cell;
        public bool gate, open;
    }

    private sealed class Piece
    {
        public bool gate;
        public BoxCollider2D barrier;
        public SpriteRenderer view;
        public bool Open => gate && !barrier.enabled;
    }

    internal const int FenceCost = 10, GateCost = 20;
    // Un píxel de separación por lado evita que la consulta de obra alcance
    // la casilla vecina, sin dejar huecos transitables entre dos tramos.
    private const float Width = 30f / 32f;

    private readonly Transform root;
    private readonly Dictionary<string, Sprite> art;
    private readonly Dictionary<Vector2Int, Piece> pieces = new();
    private readonly Collider2D[] occupants = new Collider2D[1];

    internal GardenFences(Transform map, Dictionary<string, Sprite> art)
    {
        this.art = art;
        root = new GameObject("Cercas de la huerta").transform;
        root.SetParent(map, false);
    }

    internal bool HasPiece(Vector2Int cell) => pieces.ContainsKey(cell);

    internal bool Place(Vector2Int cell, bool gate, bool open = false)
    {
        if (HasPiece(cell) || (open && !gate)) return false;
        var barrier = new GameObject(gate ? "Portón" : "Valla").AddComponent<BoxCollider2D>();
        barrier.transform.SetParent(root, false);
        barrier.transform.position = (Vector2)cell + Vector2.one * .5f;
        barrier.size = Vector2.one * Width;

        // La escala del dibujo no altera la huella de colisión.
        var view = new GameObject("Dibujo").AddComponent<SpriteRenderer>();
        view.transform.SetParent(barrier.transform, false);
        view.sprite = art[gate ? "Porton" : "VallaBaja"];
        view.transform.localScale = Vector3.one / view.sprite.bounds.size.x;
        view.sortingOrder = CountrysideMap.Depth(barrier.transform.position.y);
        var piece = new Piece { gate = gate, barrier = barrier, view = view };
        if (open) SetOpen(piece, true);
        pieces.Add(cell, piece);
        return true;
    }

    private void SetOpen(Piece gate, bool open)
    {
        gate.barrier.enabled = !open;
        gate.view.sprite = art[open ? "Abierto" : "Porton"];
    }

    internal string GatePrompt(Vector2 feet, bool interact, Vector2Int facing)
    {
        var cell = Vector2Int.FloorToInt(feet);
        // Un portón al lado de una parcela no debe impedir sembrar o cosechar.
        if ((!pieces.TryGetValue(cell + facing, out var gate) || !gate.gate) &&
            (!pieces.TryGetValue(cell, out gate) || !gate.gate)) return null;
        if (interact)
        {
            var box = gate.barrier;
            if (gate.Open && Physics2D.OverlapBox(box.transform.position, box.size + Vector2.one * .04f,
                    0, default(ContactFilter2D), occupants) > 0)
                return "Deja libre el paso para cerrar.";
            SetOpen(gate, !gate.Open);
        }
        return gate.Open ? "Enter · Cerrar portón" : "Enter · Abrir portón";
    }

    internal bool TryVault(Vector2 feet, Vector2Int facing, out Collider2D rail, out Vector2 landing)
    {
        rail = null;
        landing = feet;
        var cell = Vector2Int.FloorToInt(feet) + facing;
        if (!pieces.TryGetValue(cell, out var piece) || piece.gate || !piece.barrier.isActiveAndEnabled)
            return false;

        // El controlador barre los pies hasta el destino e ignora únicamente
        // esta pieza. Nunca se saltan portones ni se desactivan capas enteras.
        Vector2 center = piece.barrier.transform.position;
        Vector2 delta = center - feet;
        if (Vector2.Dot(delta, facing) > Width * .5f + .85f) return false;
        if (facing.y != 0) landing.y = center.y + facing.y;
        else landing.x = center.x + facing.x;
        rail = piece.barrier;
        return true;
    }

    internal int Refund(Vector2Int cell)
    {
        if (!pieces.TryGetValue(cell, out var piece)) return 0;
        return (piece.gate ? GateCost : FenceCost) * 3 / 4;
    }

    private static void Retire(Piece piece)
    {
        // Destroy se aplica al final del fotograma. Retirar la colisión ya.
        piece.barrier.gameObject.SetActive(false);
        Object.Destroy(piece.barrier.gameObject);
    }

    internal bool Remove(Vector2Int cell)
    {
        if (!pieces.Remove(cell, out var piece)) return false;
        Retire(piece);
        return true;
    }

    internal PieceData[] Capture()
    {
        var data = new PieceData[pieces.Count];
        int index = 0;
        foreach (var pair in pieces)
            data[index++] = new PieceData
            {
                cell = pair.Key, gate = pair.Value.gate, open = pair.Value.Open
            };
        return data;
    }

    internal void Restore(PieceData[] data)
    {
        foreach (var piece in pieces.Values) Retire(piece);
        pieces.Clear();
        if (data == null) return;
        foreach (var item in data) Place(item.cell, item.gate, item.open);
    }
}
