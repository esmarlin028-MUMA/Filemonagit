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
    private const int Rows = PlayerInventory.SeedKinds;

    internal static string GrowthTime(int kind) => kind == PlayerInventory.AppleSeed ?
        "1 día" : GardenPlots.Duration(GardenPlots.GrowthMinutes(kind));

    internal void Open(Vector2Int target)
    {
        if (!TryOpen()) return;
        cell = target;
        row = 0;
        feedback = null;
        Draw();
    }

    protected override void HandleInput(Vector2Int step, Pointer pointer)
    {
        if (pointer?.press.wasPressedThisFrame == true)
            ui.Click(pointer.position.ReadValue());
        else if (step.y != 0)
        {
            row = (row + step.y + Rows) % Rows;
            feedback = null;
            Draw();
        }
        else if (interact.WasPressedThisFrame()) Plant(row);
    }

    private void Plant(int kind)
    {
        row = kind;
        if (bag.SeedCount(kind) == 0)
            feedback = "Sin semillas. Puedes comprarlas en el jeep.";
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
        ui.Card(245, 20, 510, 544);
        ui.Bouquet(264, 35);
        ui.Bouquet(666, 35);
        ui.Label("Elige una semilla", 362, 39, 276, 44, 27, Berry, MiddleCenter, true);
        ui.Label("Cultivo", 323, 90, 148, 30, 18, Sage, MiddleLeft, true);
        ui.Label("Mochila", 471, 90, 112, 30, 18, Sage, MiddleCenter, true);
        ui.Label("Crecimiento", 585, 90, 128, 30, 18, Sage, MiddleRight, true);
        for (int i = 0; i < Rows; i++)
        {
            int index = i, y = 124 + 54 * i;
            bool selected = i == row;
            int count = bag.SeedCount(i);
            ui.Tint(267, y, 466, 50, selected ? Blush : i % 2 == 0 ? Mint : Cream);
            ui.Box(274, y + 4, 42, 42, Color.white, bag.SeedIcon(i)).preserveAspect = true;
            ui.Label(bag.SeedName(i), 323, y, 148, 50, 21, selected ? Berry : Ink, MiddleLeft, true);
            ui.Label($"× {count}", 471, y, 112, 50, 19, count == 0 ? Berry : Ink, MiddleCenter, true);
            ui.Label(GrowthTime(i), 585, y, 128, 50, 20, selected ? Berry : Sage, MiddleRight, selected);
            ui.Button(267, y, 466, 50, () => Plant(index));
        }
        string hint = row == PlayerInventory.AppleSeed ? "El manzano necesita espacio para el tronco." :
            "Cada siembra usa una semilla.";
        ui.Label(feedback ?? hint, 267, 449, 466, 44, 18, feedback == null ? Sage : Berry, MiddleCenter, true);
        ui.Label("W / S   Mover    Enter   Sembrar", 267, 500, 330, 40, 18, Ink, MiddleCenter, true);
        ui.Tint(603, 500, 130, 40, Lilac);
        ui.Label("Esc   Volver", 603, 500, 130, 40, 18, Berry, MiddleCenter, true);
        ui.Button(603, 500, 130, 40, Close);
        ui.End();
    }
}
