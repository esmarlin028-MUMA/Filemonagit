using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static MenuCanvas;
using static UnityEngine.TextAnchor;
using Kind = MenuIcons.Kind;

[DisallowMultipleComponent]
public sealed class JeepShopView : InteractionMenu
{
    private enum ShopTab { Sell, Food, Seeds }
    private const int RowHeight = 56, RecipeHeight = 174, GroupHeight = 32;
    private const int Top = 160, WindowHeight = 352, TrackX = 600;
    private static readonly Rect Window = new(20, Top, 570, WindowHeight);
    private static readonly Color Gold = Rgb(0xFFE3A9), Muted = Rgb(0xEDE6DC);
    private GameManager game;
    private InputAction previous, next;
    private readonly List<int> items = new();
    private ShopTab tab;
    private bool Seeds => tab == ShopTab.Seeds;
    private bool Buying => tab != ShopTab.Sell;
    private int Rows => Seeds ? PlayerInventory.SeedKinds : items.Count;
    private string ActionName => Buying ? "Comprar" : "Vender";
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
        SetTab(ShopTab.Sell);
    }

    private void SetTab(ShopTab target)
    {
        tab = target;
        // Los índices de alimentos nunca se usan para consultar semillas.
        items.Clear();
        if (!Buying) bag.CollectStock(items);
        else if (!Seeds)
            for (int i = 0; i < bag.ItemCount; i++)
                if (bag.BuyPrice(i) > 0) items.Add(i);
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
        var keys = Keyboard.current;
        bool right = next.WasPressedThisFrame();
        if (right || previous.WasPressedThisFrame())
        {
            var action = right ? next : previous;
            ShopTab target = action.activeControl?.device is Gamepad ?
                (ShopTab)(((int)tab + (right ? 1 : 2)) % 3) : right ? ShopTab.Food : ShopTab.Sell;
            if (target != tab) SetTab(target);
            return;
        }
        if (keys?.digit3Key.wasPressedThisFrame == true || keys?.numpad3Key.wasPressedThisFrame == true)
        {
            if (!Seeds) SetTab(ShopTab.Seeds);
            return;
        }
        if (Rows == 0) return;
        float wheel = Mouse.current?.scroll.ReadValue().y ?? 0;
        if (wheel != 0) Scroll(offset - Mathf.Sign(wheel) * RowHeight);
        if (keys?.pageDownKey.wasPressedThisFrame == true) Scroll(offset + WindowHeight - RowHeight);
        if (keys?.pageUpKey.wasPressedThisFrame == true) Scroll(offset - WindowHeight + RowHeight);
        if (step != Vector2Int.zero)
        {
            row = (row + step.y + Rows) % Rows;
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
        if (line < 0 || line >= Rows) return;
        row = line;
        column = action;
        int amount = column == 1 ? 1 : 10;
        if (Seeds)
        {
            feedback = column == 0 ? $"{bag.SeedName(row)}   ·   Crece en {SeedMenu.GrowthTime(row)}" :
                bag.BuySeeds(row, amount) ?
                $"Semillas de {bag.SeedName(row)} × {amount}   ·   -{amount * PlayerInventory.SeedPrice} monedas" :
                null;
            Draw();
            return;
        }
        int item = items[row];
        if (column == 0 && item == bag.MilkIndex)
            feedback = Buying ? $"La leche cuesta {bag.BuyPrice(item)} monedas. También puedes ordeñar a Berta." :
                bag.ItemDescription(item);
        else if (column == 0 && !HasRecipe(item)) feedback = bag.ItemDescription(item);
        else if (column == 0)
        {
            expanded[item] = !expanded[item];
            feedback = null;
        }
        else
        {
            feedback = bag.TradeError(item, amount, Buying) != null ? null :
                Buying ? bag.Buy(item, amount) : bag.Sell(item, amount);
            if (!Buying && bag.Quantity(item) == 0)
            {
                expanded[item] = false;
                bag.CollectStock(items);
                row = Mathf.Clamp(row, 0, Mathf.Max(0, Rows - 1));
                column = 0;
            }
        }
        Draw();
    }

    private bool HasRecipe(int item)
    {
        if (item >= Kitchen.IngredientCount) return item < bag.MilkIndex;
        for (int recipe = 0; recipe < Kitchen.RecipeCount; recipe++)
            if (Kitchen.Required(recipe, item) > 0) return true;
        return false;
    }

    private int Group(int item) => item < Kitchen.IngredientCount ? 0 : item < bag.MilkIndex ? 1 : 2;

    private void Scroll(float position)
    {
        offset = Mathf.Clamp(position, 0, range);
        ui.ScrollTo(offset);
        if (range == 0) return;
        float progress = offset / range;
        thumb.anchoredPosition = new Vector2(TrackX, -Top - progress * (WindowHeight - thumbHeight));
        grip.anchoredPosition = thumb.anchoredPosition + new Vector2(4, 2 - thumbHeight / 2);
    }

    private void Tab(ShopTab target, string title)
    {
        int x = 20 + 203 * (int)target;
        bool selected = target == tab;
        ui.Tint(x, 74, 196, 40, selected ? Berry : Lilac);
        ui.Label(title, x, 74, 196, 40, 19, selected ? Cream : Ink, MiddleCenter, true);
        if (!selected) ui.Button(x, 74, 196, 40, () => SetTab(target));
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
        Tab(ShopTab.Sell, "1    Vender");
        Tab(ShopTab.Food, "2    Comprar alimentos");
        Tab(ShopTab.Seeds, "3    Semillas");
        if (Rows == 0)
        {
            range = offset = 0;
            ui.Icon(Kind.Basket, 273, 204, 96);
            ui.Label("Nada que vender", 36, 314, 570, 55, 32, Berry, MiddleCenter, true);
            ui.Label("Trae tus cosechas, leche o platos preparados.", 36, 369, 570, 40, 21, Ink, MiddleCenter);
            ui.Tint(20, 522, 602, 42, Mint);
            ui.Label(feedback ?? "También puedes comprar alimentos y semillas.",
                28, 522, 586, 42, 19, Sage, MiddleCenter, true);
            ui.Label("2    Comprar alimentos        3    Semillas        Esc    Volver", 22, 566, 598, 36, 18, Ink, MiddleCenter);
            ui.End();
            return;
        }
        ui.Tint(20, 120, 602, 36, Mint);
        ui.Label(Seeds ? "Semilla" : "Alimento", 40, 120, 208, 36, 20, Sage, MiddleLeft, true);
        ui.Label("Mochila", 265, 120, 92, 36, 18, Sage, MiddleCenter, true);
        ui.Label($"{ActionName} 1", 366, 120, 106, 36, 18, Sage, MiddleCenter, true);
        ui.Label($"{ActionName} 10", 479, 120, 106, 36, 18, Sage, MiddleCenter, true);

        ui.BeginList(Window);
        int y = 0, focusBottom = 0;
        for (int line = 0; line < Rows; line++)
        {
            if (Seeds)
            {
                if (row == line) focusTop = y;
                TradeRow(line, y, "i", bag.SeedIcon(line), bag.SeedName(line), bag.SeedCount(line));
                y += RowHeight;
                if (row == line) focusBottom = y;
                continue;
            }
            int i = items[line];
            if (!Buying && (line == 0 || Group(i) != Group(items[line - 1])))
            {
                var (icon, title) = Group(i) switch
                {
                    0 => (Kind.Leaves, "De la huerta"),
                    1 => (Kind.Flame, "De la cocina"),
                    _ => (Kind.Drop, "De la granja")
                };
                ui.Icon(icon, 7, y + 3, 26);
                ui.Label(title, 40, y, 135, GroupHeight, 17, Berry, MiddleLeft, true);
                ui.Box(160, y + 16, 403, 2, Rgb(0xEBCBB6));
                y += GroupHeight;
            }
            if (row == line) focusTop = y;
            string marker = !HasRecipe(i) ? "i" : expanded[i] ? "−" : "+";
            TradeRow(line, y, marker, bag.ItemIcon(i), bag.ItemName(i), bag.Quantity(i));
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

        string error = column == 0 ? null : TradeError(row, column == 1 ? 1 : 10);
        string hint = Seeds ? $"Cada semilla cuesta {PlayerInventory.SeedPrice} monedas. Toca el precio para comprar." :
            items[row] == bag.MilkIndex ? "También puedes ordeñar a Berta para conseguir leche." :
            items[row] == bag.AppleIndex ? "Usa los alicates para extraer semillas de una manzana." :
            !HasRecipe(items[row]) ? bag.ItemDescription(items[row]) :
            expanded[items[row]] ? "Las recetas cuentan los ingredientes de la mochila y los gabinetes." :
            $"Toca el alimento para ver sus recetas o el precio para {ActionName.ToLowerInvariant()}.";
        bool blocked = error != null && feedback == null;
        ui.Tint(20, 522, 602, 42, blocked ? Blush : feedback == null ? Cream : Mint);
        ui.Label(feedback ?? error ?? hint,
            27, 522, 588, 42, 18, blocked ? Berry : feedback == null ? Ink : Sage, MiddleCenter, true);
        string action = column switch
        {
            1 => $"{ActionName} 1",
            2 => $"{ActionName} 10",
            _ when Seeds || !HasRecipe(items[row]) => "Ver detalles",
            _ => expanded[items[row]] ? "Ocultar" : "Ver recetas"
        };
        ui.Label($"WASD / stick   Mover      1–3 o cruceta   Pestaña      Enter   {action}",
            22, 566, 598, 36, 17, Berry, MiddleCenter, true);
        ui.End();
    }

    private string TradeError(int line, int amount) => Seeds ?
        bag.SeedBuyError(line, amount) : bag.TradeError(items[line], amount, Buying);

    private void TradeRow(int line, int y, string marker, Sprite icon, string label, int count)
    {
        bool selected = line == row;
        ui.Tint(0, y, 570, 52, selected && column == 0 ? Blush : Cream);
        ui.Label(marker, 4, y, 27, 52, 24, Berry, MiddleCenter, true);
        ui.Box(32, y + 3, 46, 46, Color.white, icon).preserveAspect = true;
        ui.Label(label, 82, y, 156, 52, 19, Ink, MiddleLeft, true);
        ui.Label(count > 0 ? $"× {count}" : "–", 238, y, 103, 52, 19, Sage, MiddleCenter, true);
        ui.Button(0, y, 341, 52, () => Choose(line, 0));
        PriceButton(line, y, 1, 346, 1);
        PriceButton(line, y, 10, 459, 2);
    }

    private void PriceButton(int line, int y, int amount, int x, int action)
    {
        int price = Seeds ? PlayerInventory.SeedPrice :
            Buying ? bag.BuyPrice(items[line]) : bag.Price(items[line]);
        bool available = TradeError(line, amount) == null;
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
        int slot = 0;
        for (int i = 0; i < Kitchen.IngredientCount; i++)
        {
            int need = Kitchen.Required(recipe, i);
            if (need == 0) continue;
            int x = 37 + (slot % 2) * 258;
            int top = y + 65 + (slot / 2) * 32;
            slot++;
            int have = Kitchen.Available(i);
            ui.Box(x, top + 1, 30, 30, Color.white, bag.ItemIcon(i)).preserveAspect = true;
            ui.Label($"{bag.ItemName(i)}   {have}/{need}", x + 36, top, 212, 32,
                17, have >= need ? Sage : Berry, MiddleLeft, true);
        }
        ui.Icon(Kind.Bolt, 37, y + 135, 26);
        ui.Label($"+{Kitchen.Energy(recipe)} energía", 66, y + 130, 123, 34, 17, Sage, MiddleLeft, true);
        ui.Icon(Kind.Drop, 192, y + 135, 26);
        ui.Label($"-{Kitchen.Relief(recipe)} ansiedad", 220, y + 130, 120, 34, 17, Sage, MiddleLeft, true);
        ui.Icon(Kind.Heart, 347, y + 135, 26);
        ui.Label($"Satisfacción base {Kitchen.Satisfaction(recipe)}", 379, y + 130, 180, 34, 17, Berry, MiddleLeft, true);
    }
}
