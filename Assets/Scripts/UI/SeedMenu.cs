using UnityEngine;
using UnityEngine.InputSystem;
using static MenuCanvas;
using static UnityEngine.TextAnchor;

[DisallowMultipleComponent]
public sealed class SeedMenu : InteractionMenu
{
    private Vector2Int cell;
    private int row;
    private string feedback;
    private readonly System.Collections.Generic.List<int> stock = new();
    private int Rows => stock.Count;
    private const int PerPage = 6;
    private int Pages => (Rows + PerPage - 1) / PerPage;

    internal static string GrowthTime(int kind) => GardenPlots.Duration(GardenPlots.GrowthMinutes(kind));

    internal void Open(Vector2Int target)
    {
        if (!TryOpen()) return;
        cell = target;
        bag.CollectStock(stock, true);
        row = 0;
        feedback = null;
        Draw();
    }

    protected override void HandleInput(Vector2Int step, Pointer pointer)
    {
        if (pointer?.press.wasPressedThisFrame == true)
            ui.Click(pointer.position.ReadValue());
        else if (Rows == 0) { if (interact.WasPressedThisFrame()) Close(); }
        else if (step.x != 0) Page(step.x);
        else if (step.y != 0)
        {
            row = (row + step.y + Rows) % Rows;
            feedback = null;
            Draw();
        }
        else if (interact.WasPressedThisFrame()) Plant(row);
    }

    private void Page(int direction)
    {
        int page = (row / PerPage + direction + Pages) % Pages;
        row = Mathf.Min(Rows - 1, page * PerPage + row % PerPage);
        feedback = null;
        Draw();
    }

    private void Plant(int index)
    {
        row = index;
        int kind = stock[row];
        if (bag.SeedCount(kind) == 0)
        {
            bag.CollectStock(stock, true);
            row = 0;
            feedback = "Ya no quedan de esa variedad.";
        }
        else if (bag.TrySow(cell, kind))
        {
            Close();
            return;
        }
        else feedback = kind == PlayerInventory.AppleSeed ?
            "Aléjate del tronco o espera a que Berta se aparte." :
            "Necesitas una parcela vacía.";
        Draw();
    }

    private void Draw()
    {
        ui.Begin(true);
        if (Rows == 0)
        {
            ui.Card(255, 166, 490, 252);
            ui.Icon(MenuIcons.Kind.Seed, 468, 187, 64);
            ui.Label("No llevas semillas", 275, 253, 450, 42, 28, Berry, MiddleCenter, true);
            ui.Label("Compra en el jeep o usa los alicates para extraerlas.", 275, 296, 450, 40, 19, Ink, MiddleCenter);
            ui.Tint(406, 348, 188, 44, Mint);
            ui.Label("Enter   Volver", 406, 348, 188, 44, 21, Sage, MiddleCenter, true);
            ui.Button(406, 348, 188, 44, Close);
            ui.End();
            return;
        }
        ui.Card(245, 20, 510, 544);
        int page = row / PerPage;
        ui.Tint(267, 39, 78, 44, Lilac);
        ui.Label("<", 267, 39, 78, 44, 24, Berry, MiddleCenter, true);
        ui.Button(267, 39, 78, 44, () => Page(-1));
        ui.Label($"Elige una semilla    {page + 1}/{Pages}", 350, 39, 300, 44, 27, Berry, MiddleCenter, true);
        ui.Tint(655, 39, 78, 44, Lilac);
        ui.Label(">", 655, 39, 78, 44, 24, Berry, MiddleCenter, true);
        ui.Button(655, 39, 78, 44, () => Page(1));
        ui.Label("Cultivo", 323, 90, 148, 30, 18, Sage, MiddleLeft, true);
        ui.Label("Mochila", 471, 90, 112, 30, 18, Sage, MiddleCenter, true);
        ui.Label("Crecimiento", 585, 90, 128, 30, 18, Sage, MiddleRight, true);
        for (int i = page * PerPage; i < Mathf.Min(Rows, (page + 1) * PerPage); i++)
        {
            int index = i, kind = stock[i], y = 124 + 54 * (i % PerPage);
            bool selected = i == row;
            int count = bag.SeedCount(kind);
            ui.Tint(267, y, 466, 50, selected ? Blush : i % 2 == 0 ? Mint : Cream);
            ui.Box(274, y + 4, 42, 42, Color.white, bag.SeedIcon(kind)).preserveAspect = true;
            ui.Label(bag.SeedName(kind), 323, y, 148, 50, 21, selected ? Berry : Ink, MiddleLeft, true);
            ui.Label($"× {count}", 471, y, 112, 50, 19, Ink, MiddleCenter, true);
            ui.Label(GrowthTime(kind), 585, y, 128, 50, 20, selected ? Berry : Sage, MiddleRight, selected);
            ui.Button(267, y, 466, 50, () => Plant(index));
        }
        string hint = stock[row] == PlayerInventory.AppleSeed ? "El manzano necesita espacio para el tronco." :
            "Cada siembra usa una semilla.";
        ui.Label(feedback ?? hint, 267, 449, 466, 44, 18, feedback == null ? Sage : Berry, MiddleCenter, true);
        ui.Label("W/S  Mover   A/D  Página   Enter  Sembrar", 267, 500, 330, 40, 18, Ink, MiddleCenter, true);
        ui.Tint(603, 500, 130, 40, Lilac);
        ui.Label("Esc   Volver", 603, 500, 130, 40, 18, Berry, MiddleCenter, true);
        ui.Button(603, 500, 130, 40, Close);
        ui.End();
    }
}
