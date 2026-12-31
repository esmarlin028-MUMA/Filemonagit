using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static MenuCanvas;
using static UnityEngine.TextAnchor;
using Kind = MenuIcons.Kind;

[DisallowMultipleComponent]
public sealed class JeepShopView : InteractionMenu
{
    private const int RowHeight = 56, RecipeHeight = 142, GroupHeight = 32;
    private const int Top = 160, WindowHeight = 352, TrackX = 600;
    private static readonly Rect Window = new(20, Top, 570, WindowHeight);
    private static readonly Color Gold = Rgb(0xFFE3A9), Muted = Rgb(0xEDE6DC);
    private GameManager game;
    private InputAction previous, next;
    private readonly List<int> items = new();
    private bool buying;
    private string ActionName => buying ? "Comprar" : "Vender";
    private bool[] expanded;
    private int row, column, focusTop;
    private float offset, range, thumbHeight, dragOffset;
    private RectTransform thumb, grip;
    private bool dragging;
    private string feedback;

    internal void Open(GameManager manager)
    {
        if (!TryOpen()) return;
        game = manager;
        ui.AlignTopCorner(20, 642);
        previous = InputSystem.actions["Player/Previous"];
        next = InputSystem.actions["Player/Next"];
        expanded = new bool[bag.ItemCount];
        SetTab(false);
    }

    private void SetTab(bool buy)
    {
        buying = buy;
        items.Clear();
        for (int i = 0; i < bag.ItemCount; i++)
            if (!buying || bag.BuyPrice(i) > 0) items.Add(i);
        row = column = 0;
        offset = 0;
        dragging = false;
        feedback = null;
        Draw();
    }

    protected override void HandleInput(Vector2Int step, Pointer pointer)
    {
        bool pressed = pointer?.press.wasPressedThisFrame == true;
        if (pointer?.press.isPressed != true) dragging = false;
        if (pressed || dragging)
        {
            Vector2 screen = pointer.position.ReadValue();
            Vector2 point = ui.PagePoint(screen);
            if (pressed && range > 0 && new Rect(TrackX - 6, Top, 32, WindowHeight).Contains(point))
            {
                dragging = true;
                dragOffset = point.y + thumb.anchoredPosition.y;
                if (dragOffset < 0 || dragOffset > thumbHeight) dragOffset = thumbHeight / 2;
            }
            if (dragging) Scroll((point.y - Top - dragOffset) * range / (WindowHeight - thumbHeight));
            else ui.Click(screen);
            return;
        }
        bool buy = next.WasPressedThisFrame();
        if (buy || previous.WasPressedThisFrame())
        {
            if (buy != buying) SetTab(buy);
            return;
        }
        var keys = Keyboard.current;
        float wheel = Mouse.current?.scroll.ReadValue().y ?? 0;
        if (wheel != 0) Scroll(offset - Mathf.Sign(wheel) * RowHeight);
        if (keys?.pageDownKey.wasPressedThisFrame == true) Scroll(offset + WindowHeight - RowHeight);
        if (keys?.pageUpKey.wasPressedThisFrame == true) Scroll(offset - WindowHeight + RowHeight);
        if (step != Vector2Int.zero)
        {
            row = (row + step.y + items.Count) % items.Count;
            column = Mathf.Clamp(column + step.x, 0, 2);
            feedback = null;
            Draw();
        }
        else if (interact.WasPressedThisFrame())
        {
            // Tras usar la barra, el primer Enter recupera la selección si quedó oculta.
            if (focusTop < offset || focusTop + RowHeight > offset + WindowHeight) Draw();
            else Choose(row, column);
        }
    }

    private void Choose(int line, int action)
    {
        row = line;
        column = action;
        int item = items[row];
        if (column == 0 && item == bag.MilkIndex)
            feedback = buying ? $"La leche cuesta {bag.BuyPrice(item)} monedas. También puedes ordeñar a Berta." :
                bag.ItemDescription(item);
        else if (column == 0)
        {
            expanded[item] = !expanded[item];
            feedback = null;
        }
        else
        {
            int amount = column == 1 ? 1 : 10;
            feedback = bag.TradeError(item, amount, buying) != null ? null :
                buying ? bag.Buy(item, amount) : bag.Sell(item, amount);
        }
        Draw();
    }

    private void Scroll(float position)
    {
        offset = Mathf.Clamp(position, 0, range);
        ui.ScrollTo(offset);
        if (range == 0) return;
        float progress = offset / range;
        thumb.anchoredPosition = new Vector2(TrackX, -Top - progress * (WindowHeight - thumbHeight));
        grip.anchoredPosition = thumb.anchoredPosition + new Vector2(4, 2 - thumbHeight / 2);
    }

    private void Tab(int x, bool buy, string title)
    {
        bool selected = buy == buying;
        ui.Tint(x, 74, 297, 40, selected ? Berry : Lilac);
        ui.Label(title, x, 74, 297, 40, 20, selected ? Cream : Ink, MiddleCenter, true);
        if (!selected) ui.Button(x, 74, 297, 40, () => SetTab(buy));
    }

    private void Draw()
    {
        ui.Begin(true);
        ui.Card(0, 0, 642, 620);
        ui.Box(24, 19, 74, 48, Color.white, bag.JeepIcon);
        ui.Label("Tienda del jeep", 107, 12, 230, 60, 29, Berry, MiddleLeft, true);
        ui.Tint(350, 23, 134, 40, Gold);
        ui.Icon(Kind.Coin, 358, 29, 28);
        ui.Label(game.Money.ToString(), 389, 23, 86, 40, 22, Ink, MiddleCenter, true);
        ui.Tint(495, 23, 126, 40, Lilac);
        ui.Label("Esc   Cerrar", 495, 23, 126, 40, 18, Ink, MiddleCenter, true);
        ui.Button(495, 23, 126, 40, Close);
        Tab(20, false, "1    Vender");
        Tab(325, true, "2    Comprar");
        ui.Tint(20, 120, 602, 36, Mint);
        ui.Label(buying ? "Cultivos y leche" : "Alimento", 40, 120, 208, 36, 20, Sage, MiddleLeft, true);
        ui.Label("Mochila", 265, 120, 92, 36, 18, Sage, MiddleCenter, true);
        ui.Label($"{ActionName} 1", 366, 120, 106, 36, 18, Sage, MiddleCenter, true);
        ui.Label($"{ActionName} 10", 479, 120, 106, 36, 18, Sage, MiddleCenter, true);

        ui.BeginList(Window);
        int y = 0, focusBottom = 0;
        for (int line = 0; line < items.Count; line++)
        {
            int i = items[line];
            if (!buying && (i == 0 || i == Kitchen.IngredientCount || i == bag.MilkIndex))
            {
                var (icon, title) = i == 0 ? (Kind.Leaves, "De la huerta") :
                    i == bag.MilkIndex ? (Kind.Drop, "De la granja") : (Kind.Flame, "De la cocina");
                ui.Icon(icon, 7, y + 3, 26);
                ui.Label(title, 40, y, 135, GroupHeight, 17, Berry, MiddleLeft, true);
                ui.Box(160, y + 16, 403, 2, Rgb(0xEBCBB6));
                y += GroupHeight;
            }
            if (row == line) focusTop = y;
            ItemRow(line, y);
            y += RowHeight;
            if (expanded[i])
            {
                for (int r = 0; r < Kitchen.RecipeCount; r++)
                {
                    bool related = i < Kitchen.IngredientCount ? Kitchen.Required(r, i) > 0 :
                        i == Kitchen.IngredientCount + r;
                    if (!related) continue;
                    Recipe(r, y);
                    y += RecipeHeight;
                }
            }
            if (row == line) focusBottom = y;
        }
        ui.EndList(y);
        range = Mathf.Max(0, y - WindowHeight);
        if (range > 0)
        {
            thumbHeight = Mathf.Clamp((float)WindowHeight * WindowHeight / y, 36, WindowHeight);
            ui.Tint(TrackX, Top, 20, WindowHeight, Muted);
            thumb = ui.Tint(TrackX, Top, 20, Mathf.RoundToInt(thumbHeight), Berry).rectTransform;
            grip = ui.Box(TrackX, Top, 12, 4, Blush).rectTransform;
        }
        if (focusTop < offset) offset = focusTop;
        else if (focusBottom > offset + WindowHeight) offset = Mathf.Min(focusTop, focusBottom - WindowHeight);
        Scroll(offset);

        int item = items[row];
        string error = column == 0 ? null : bag.TradeError(item, column == 1 ? 1 : 10, buying);
        string hint = item == bag.MilkIndex ? "También puedes ordeñar a Berta para conseguir leche." :
            expanded[item] ? "Las recetas cuentan los ingredientes de la mochila y los gabinetes." :
            $"Toca el alimento para ver sus recetas o el precio para {ActionName.ToLowerInvariant()}.";
        bool blocked = error != null && feedback == null;
        ui.Tint(20, 522, 602, 42, blocked ? Blush : feedback == null ? Cream : Mint);
        ui.Label(feedback ?? error ?? hint,
            27, 522, 588, 42, 18, blocked ? Berry : feedback == null ? Ink : Sage, MiddleCenter, true);
        string action = column switch
        {
            1 => $"{ActionName} 1",
            2 => $"{ActionName} 10",
            _ when item == bag.MilkIndex => "Ver detalles",
            _ => expanded[item] ? "Ocultar" : "Ver recetas"
        };
        ui.Label($"WASD / stick   Mover      1 / 2 o cruceta   Pestaña      Enter   {action}",
            22, 566, 598, 36, 17, Berry, MiddleCenter, true);
        ui.End();
    }

    private void ItemRow(int line, int y)
    {
        int item = items[line];
        bool selected = line == row;
        ui.Tint(0, y, 570, 52, selected && column == 0 ? Blush : Cream);
        string marker = item == bag.MilkIndex ? "i" : expanded[item] ? "−" : "+";
        ui.Label(marker, 4, y, 27, 52, 24, Berry, MiddleCenter, true);
        ui.Box(32, y + 3, 46, 46, Color.white, bag.ItemIcon(item));
        ui.Label(bag.ItemName(item), 82, y, 175, 52, 19, Ink, MiddleLeft, true);
        ui.Label($"× {bag.Quantity(item)}", 259, y, 74, 52, 19, Sage, MiddleCenter, true);
        ui.Button(0, y, 341, 52, () => Choose(line, 0));
        PriceButton(line, y, 1, 346, 1);
        PriceButton(line, y, 10, 459, 2);
    }

    private void PriceButton(int line, int y, int amount, int x, int action)
    {
        int item = items[line];
        int price = buying ? bag.BuyPrice(item) : bag.Price(item);
        bool available = bag.TradeError(item, amount, buying) == null;
        bool selected = line == row && action == column;
        ui.Tint(x, y + 4, 106, 44, selected ? Blush : available ? Gold : Muted);
        ui.Icon(Kind.Coin, x + 10, y + 12, 28);
        ui.Label((amount * price).ToString(), x + 39, y + 4, 59, 44,
            21, available ? Ink : selected ? Berry : Rgb(0x77676E), MiddleCenter, true);
        ui.Button(x, y, 106, 52, () => Choose(line, action));
    }

    private void Recipe(int recipe, int y)
    {
        bool ready = Kitchen.HasIngredients(recipe);
        ui.Box(11, y, 4, RecipeHeight - 5, Rgb(0xDA8C9E));
        ui.Tint(22, y, 548, RecipeHeight - 5, Rgb(0xFFF1E0));
        ui.Box(32, y + 5, 61, 61, Color.white, bag.KitchenArt.Dish(recipe));
        ui.Label(Kitchen.RecipeName(recipe), 101, y + 3, 250, 35, 21, Berry, MiddleLeft, true);
        ui.Tint(356, y + 6, 202, 29, ready ? Mint : Lilac);
        ui.Label(ready ? "Puedes prepararla" : "Faltan ingredientes", 356, y + 6, 202, 29,
            17, ready ? Sage : Ink, MiddleCenter, true);
        ui.Label(Kitchen.Description(recipe), 101, y + 37, 456, 28, 17, Ink);
        int x = 37;
        for (int i = 0; i < Kitchen.IngredientCount; i++)
        {
            int need = Kitchen.Required(recipe, i);
            if (need == 0) continue;
            int have = Kitchen.Available(i);
            ui.Box(x, y + 66, 30, 30, Color.white, bag.ItemIcon(i));
            ui.Label($"{bag.ItemName(i)}   {have}/{need}", x + 36, y + 65, 212, 32,
                17, have >= need ? Sage : Berry, MiddleLeft, true);
            x += 255;
        }
        ui.Icon(Kind.Bolt, 37, y + 103, 26);
        ui.Label($"+{Kitchen.Energy(recipe)} energía", 66, y + 98, 123, 34, 17, Sage, MiddleLeft, true);
        ui.Icon(Kind.Drop, 192, y + 103, 26);
        ui.Label($"-{Kitchen.Relief(recipe)} ansiedad", 220, y + 98, 120, 34, 17, Sage, MiddleLeft, true);
        ui.Icon(Kind.Heart, 347, y + 103, 26);
        ui.Label($"Satisfacción {Kitchen.Satisfaction(recipe)}/100", 379, y + 98, 180, 34, 17, Berry, MiddleLeft, true);
    }
}
