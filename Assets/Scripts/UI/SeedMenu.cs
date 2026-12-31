using UnityEngine;
using UnityEngine.InputSystem;
using static MenuCanvas;
using static UnityEngine.TextAnchor;

[DisallowMultipleComponent]
public sealed class SeedMenu : InteractionMenu
{
    private GardenPlots plots;
    private Vector2Int cell;
    private int row;
    private int Rows => Kitchen.IngredientCount;

    internal void Open(GardenPlots garden, Vector2Int target)
    {
        if (!TryOpen()) return;
        plots = garden;
        cell = target;
        row = 0;
        Draw();
    }

    protected override void HandleInput(Vector2Int step, Pointer pointer)
    {
        if (pointer?.press.wasPressedThisFrame == true)
            ui.Click(pointer.position.ReadValue());
        else if (step.y != 0)
        {
            row = (row + step.y + Rows) % Rows;
            Draw();
        }
        else if (interact.WasPressedThisFrame()) Plant(row);
    }

    private void Plant(int item)
    {
        if (plots.TryPlant(cell, item)) Close();
    }

    private void Draw()
    {
        ui.Begin(true);
        ui.Card(280, 68, 440, 448);
        ui.Bouquet(300, 82);
        ui.Bouquet(634, 82);
        ui.Label("Elige una semilla", 363, 84, 274, 44, 27, Berry, MiddleCenter, true);
        ui.Label("Cultivo", 362, 136, 132, 30, 18, Sage, MiddleLeft, true);
        ui.Label("Tiempo de juego", 504, 136, 176, 30, 18, Sage, MiddleRight, true);
        for (int i = 0; i < Rows; i++)
        {
            int index = i, y = 170 + 56 * i;
            bool selected = i == row;
            ui.Tint(302, y, 396, 52, selected ? Blush : i % 2 == 0 ? Mint : Cream);
            ui.Box(312, y + 5, 42, 42, Color.white, bag.ItemIcon(i)).preserveAspect = true;
            ui.Label(bag.ItemName(i), 362, y, 155, 52, 21, selected ? Berry : Ink, MiddleLeft, true);
            ui.Label(GardenPlots.Duration(GardenPlots.GrowthMinutes(i)),
                520, y, 160, 52, 20, selected ? Berry : Sage, MiddleRight, selected);
            ui.Button(302, y, 396, 52, () => Plant(index));
        }
        ui.Label("W / S   Mover    Enter   Sembrar", 302, 456, 275, 40, 17, Ink, MiddleCenter, true);
        ui.Tint(580, 456, 118, 40, Lilac);
        ui.Label("Esc   Volver", 580, 456, 118, 40, 17, Berry, MiddleCenter, true);
        ui.Button(580, 456, 118, 40, Close);
        ui.End();
    }
}
