using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static MenuCanvas;
using static UnityEngine.TextAnchor;
using Phase = HouseKitchen.Phase;
using Kind = MenuIcons.Kind;
using Station = HouseRoom.Place;

[DisallowMultipleComponent]
public sealed class HouseKitchenView : InteractionMenu
{
    private static readonly string[] Steps = { "Lavar", "Cortar", "Hornear", "Emplatar" };
    private static readonly Kind[] Garnishes = { Kind.Leaves, Kind.Flower, Kind.Heart };
    private static readonly string[] Toppings = { "Hojas", "Flor", "Corazón" };
    private const int Strokes = 6;
    private const int BookRows = 4, CabinetRows = 5;
    private const float BakeSeconds = 3f;
    private const float ChannelWidth = 540;
    private static readonly Color Sky = Rgb(0xDCEEF5), Honey = Rgb(0xFFDB9F),
        Apricot = Rgb(0xF9E6CD), Stitch = Rgb(0xDFB7A5);
    private HouseKitchenArt Art => bag.KitchenArt;
    private Phase PhaseNow => Kitchen.CurrentPhase;
    private bool AtStation => station == (PhaseNow is Phase.Bake or Phase.Serve ? Station.Oven : Station.Sink);
    private bool InBook => AtStation && PhaseNow == Phase.Idle && result == null;
    private readonly List<int> cabinet = new();
    private Station station;
    private InputAction jump;
    private int row, hits, dish;
    private bool take, heating, failed, breathing, placedOnBeat;
    private float elapsed, heat, cooked, tooHot;
    private string feedback, result;
    private Image needle, fill;

    internal void Open(Station place)
    {
        if (!TryOpen()) return;
        jump = InputSystem.actions["Player/Jump"];
        station = place;
        result = null;
        feedback = null;
        dish = Kitchen.ActiveRecipe;
        row = hits = 0;
        elapsed = heat = cooked = tooHot = 0f;
        take = heating = failed = placedOnBeat = false;
        breathing = Kitchen.Paused;

        if (station == Station.Cabinet)
        {
            // Los traslados conservan la suma. El índice de la fila nunca se usa como ID.
            cabinet.Clear();
            for (int i = 0; i < Kitchen.IngredientCount; i++)
                if (Kitchen.Available(i) > 0) cabinet.Add(i);
            if (cabinet.Count > 0) take = bag.Quantity(cabinet[0]) == 0;
        }
        else if (PhaseNow == Phase.Idle)
            for (int i = 0; i < Kitchen.RecipeCount; i++)
                if (Kitchen.CanStart(i)) { row = i; break; }
        Draw();
    }

    protected override void HandleInput(Vector2Int step, Pointer pointer)
    {
        if (Kitchen.Stopped) { Close(); return; }
        var keys = Keyboard.current;
        if (station == Station.Cabinet || InBook)
        {
            float wheel = Mouse.current?.scroll.ReadValue().y ?? 0;
            if (wheel != 0) { Move(0, wheel > 0 ? -1 : 1); return; }
            if (keys?.pageUpKey.wasPressedThisFrame == true) { TurnPage(-1); return; }
            if (keys?.pageDownKey.wasPressedThisFrame == true) { TurnPage(1); return; }
        }
        if (AtStation && PhaseNow != Phase.Idle)
        {
            if (Kitchen.Paused) return;
            if (breathing)
            {
                breathing = false;
                feedback = null;
                Draw();
            }
            if (keys?.spaceKey.wasPressedThisFrame == true) { Breathe(); return; }
            if (keys?.deleteKey.wasPressedThisFrame == true) { Discard(); return; }
            if (keys?.vKey.wasPressedThisFrame == true) { Sip(keys.shiftKey.isPressed); return; }
            if (keys?.hKey.wasPressedThisFrame == true) { Sacrifice(); return; }
            if (keys?.pKey.wasPressedThisFrame == true) { Season(); return; }
        }
        if (pointer?.press.isPressed != true) heating = false;
        if (pointer?.press.wasPressedThisFrame == true) ui.Click(pointer.position.ReadValue());
        else if (step != Vector2Int.zero) Move(step.x, step.y);
        else if (interact.WasPressedThisFrame() || jump.WasPressedThisFrame()) Accept();

        // Only the timer and its indicators run while the rest of the game is paused.
        if (IsOpen && AtStation && !Kitchen.Paused)
            Tick(Mathf.Min(Time.unscaledDeltaTime, .08f), heating || interact.IsPressed() ||
                jump.activeControl?.device is Gamepad && jump.IsPressed());
    }

    private void TurnPage(int direction)
    {
        int count = InBook ? Kitchen.RecipeCount : cabinet.Count;
        int size = InBook ? BookRows : CabinetRows;
        if (count <= size) return;
        int pages = (count + size - 1) / size;
        int page = (row / size + direction + pages) % pages;
        SelectRow(Mathf.Min(count - 1, page * size + row % size));
    }

    private void SelectRow(int index)
    {
        row = index;
        if (station == Station.Cabinet) take = bag.Quantity(cabinet[row]) == 0;
        feedback = null;
        Draw();
    }

    private void Move(int dx, int dy)
    {
        feedback = null;
        if (station == Station.Cabinet)
        {
            if (cabinet.Count == 0) return;
            if (dy != 0) { SelectRow((row + dy + cabinet.Count) % cabinet.Count); return; }
            take = dx > 0;
        }
        else if (!AtStation || result != null) return;
        else if (PhaseNow == Phase.Idle)
        {
            if (dy == 0) TurnPage(dx);
            else SelectRow((row + dy + Kitchen.RecipeCount) % Kitchen.RecipeCount);
            return;
        }
        else if (PhaseNow == Phase.Wash && dx != 0)
        {
            if (dx != StrokeDirection) Miss("Frota hacia el lado marcado en rosa.", "Los ingredientes se estropearon.");
            else if (++hits == Strokes && Kitchen.FinishWashing()) hits = 0;
        }
        else if (PhaseNow == Phase.Serve)
            row = (row + dx + Garnishes.Length) % Garnishes.Length;
        else return;
        Draw();
    }

    private int StrokeDirection => hits % 2 == 0 ? -1 : 1;
    private float KnifePosition => CookingSessionManager.Marker(elapsed);
    private float CutTarget => .20f + .30f * hits;
    private float CutTolerance => CookingSessionManager.TimingTolerance * Kitchen.Precision;
    private bool OnBeat => CookingSessionManager.InRhythm(elapsed, Kitchen.Precision);
    private int Garnish(int i) => (dish + i + 1) % Garnishes.Length;

    private void Accept()
    {
        feedback = null;
        if (station == Station.Cabinet)
        {
            if (cabinet.Count == 0) { Close(); return; }
            int item = cabinet[row];
            bool changed = take ? Kitchen.TryTake(item) : Kitchen.TryStore(item);
            feedback = changed ? $"{bag.ItemName(item)}  ·  {(take ? "En la mochila" : "En el gabinete")} +1" :
                take ? "No queda de este cultivo en el gabinete." : "No llevas este cultivo en la mochila.";
        }
        else if (!AtStation || result != null) { Close(); return; }
        else if (PhaseNow == Phase.Idle)
        {
            if (Kitchen.TryStart(row)) dish = row;
            else feedback = "Faltan ingredientes para esta receta.";
        }
        else if (PhaseNow == Phase.Cut)
        {
            if (Mathf.Abs(KnifePosition - CutTarget) > CutTolerance)
                Miss("Espera a que el cuchillo llegue a la franja verde.", "Los cortes arruinaron el plato.");
            else if (++hits == 3) Kitchen.FinishCutting();
        }
        else if (PhaseNow == Phase.Serve)
        {
            if (placedOnBeat) return;
            if (row != Garnish(hits)) Miss("Sigue el orden de los adornos.", "Falló la presentación.");
            else if (!OnBeat) Miss("Coloca el adorno en el pulso verde.", "Falló la presentación.");
            else
            {
                placedOnBeat = true;
                if (++hits == Garnishes.Length) result = Kitchen.FinishServing();
            }
        }
        else return;
        Draw();
    }

    private void Miss(string hint, string reason)
    {
        failed = Kitchen.RegisterMistake();
        if (failed)
            result = $"{Kitchen.RecipeName(dish)} · {reason}\nPerdiste los ingredientes. Vuelve al fregadero para intentarlo de nuevo.";
        else
            feedback = (Kitchen.Mistakes == HouseKitchen.MistakeLimit - 1 ? "¡Última oportunidad! " : "¡Cuidado! ") + hint;
    }

    private void Tick(float delta, bool holding)
    {
        if (PhaseNow == Phase.Serve)
        {
            elapsed += delta;
            if (!OnBeat) placedOnBeat = false;
            needle.rectTransform.anchoredPosition = new Vector2(472 + 264 * KnifePosition, -364);
            needle.color = placedOnBeat ? Honey : OnBeat ? Sage : Berry;
        }
        else if (PhaseNow == Phase.Cut)
        {
            elapsed += delta;
            needle.rectTransform.anchoredPosition = new Vector2(198 + ChannelWidth * KnifePosition, -242);
        }
        else if (PhaseNow == Phase.Bake)
        {
            heat = Mathf.Clamp01(heat + delta * (holding ? .43f : -.28f));
            bool ideal = heat >= .45f && heat <= .75f;
            tooHot = heat > .75f ? tooHot + delta : 0f;
            if (tooHot >= 1.2f)
            {
                heat = .4f;
                tooHot = 0;
                Miss("Suelta antes de llegar al rojo.", "Se quemó en el horno.");
                Draw();
                return;
            }
            if (ideal) cooked += delta;
            needle.rectTransform.anchoredPosition = new Vector2(226 + ChannelWidth * heat, -283);
            needle.color = ideal ? Sage : Berry;
            fill.rectTransform.sizeDelta = new Vector2(ChannelWidth * Mathf.Clamp01(cooked / BakeSeconds), 19);
            if (cooked >= BakeSeconds && Kitchen.FinishBaking())
            {
                row = hits = 0;
                elapsed = 0;
                Draw();
            }
        }
    }

    private void Draw()
    {
        ui.Begin(true);
        if (InBook)
        {
            DrawBook();
            ui.End();
            return;
        }
        bool preparing = AtStation && result == null;
        ui.Card(92, 18, 816, preparing ? 572 : 538);
        ui.Bouquet(124, 53);
        string title = station switch
        {
            Station.Cabinet => "Gabinetes",
            Station.Sink => "Fregadero",
            _ => "Horno"
        };
        if (result != null) title = failed ? "Receta fallida" : "¡Plato listo!";
        if (preparing) title += $"   ·   Frustración {Kitchen.Frustration}%";
        ui.Label(title, 215, 44, 510, 57, 34, Berry, MiddleCenter, true);
        Button("Esc   Cerrar", 732, 55, 144, 40, Lilac, Close);
        ui.Box(124, 111, 752, 3, Rgb(0xEBCBB6));

        if (station == Station.Cabinet) DrawCabinet();
        else if (result != null && !failed) DrawPlated();
        else if (!preparing) DrawNotice();
        else
        {
            ui.Label(Kitchen.RecipeName(dish), 128, 118, 212, 44, 21, Ink, MiddleLeft, true);
            Button("H   Sacrificio · −25% salud máx.", 348, 118, 181, 44, Blush, Sacrifice);
            Button(Kitchen.Seasoned ? "Ya condimentado" : $"P   Prohibido ×{Kitchen.ForbiddenStock} · −20 cordura",
                535, 118, 182, 44, Lilac, Season);
            int remaining = HouseKitchen.MistakeLimit - Kitchen.Mistakes;
            ui.Tint(723, 118, 148, 44, remaining == 1 ? Blush : Cream);
            ui.Label($"Errores   {Kitchen.Mistakes} / {HouseKitchen.MistakeLimit}", 723, 118, 148, 44, 21, Berry, MiddleCenter, true);
            for (int i = 0; i < Steps.Length; i++)
            {
                int x = 140 + 181 * i;
                bool current = (int)PhaseNow == i + 1;
                ui.Tint(x, 170, 176, 40, current ? Berry : i + 1 < (int)PhaseNow ? Mint : Cream);
                ui.Label($"{i+1}   {Steps[i]}", x, 170, 176, 40, 20,
                    current ? Cream : Sage, MiddleCenter, current);
            }
            switch (PhaseNow)
            {
                case Phase.Wash: DrawWash(); break;
                case Phase.Cut: DrawCut(); break;
                case Phase.Bake: DrawBake(); break;
                case Phase.Serve: DrawServe(); break;
            }
            Button($"Espacio   Respirar {2 - Kitchen.BreathsUsed}/2", 124, 535, 188, 43, Mint, Breathe);
            Button("V   Vino −40%", 316, 535, 140, 43, Cream, () => Sip(false));
            Button("Mayús V   Sangre −15 cordura", 460, 535, 228, 43, Lilac, () => Sip(true));
            Button("Supr   Descartar", 692, 535, 184, 43, Blush, Discard);
        }
        ui.End();
    }

    private void Breathe()
    {
        breathing = Kitchen.TryBreathe();
        feedback = breathing ? "Respirando…   ·   3 segundos" : "Ya respiraste dos veces en esta preparación.";
        Draw();
    }

    private void Discard()
    {
        if (!Kitchen.TryDiscardBatch()) return;
        failed = true;
        result = "Lote descartado. Puedes empezar otra receta en el fregadero.";
        Draw();
    }

    private void Sip(bool blood)
    {
        feedback = !Kitchen.TrySipWine(blood) ? "La precisión ya está reforzada." :
            blood ? "Vino de sangre   ·   Precisión +20%   ·   Cordura −15" : "Vino   ·   Frustración −40%";
        if (Kitchen.Stopped) Close(); else Draw();
    }

    private void Sacrifice()
    {
        feedback = Kitchen.TrySacrifice() ? "Ingrediente prohibido +1   ·   Salud máxima −25% este mes." :
            "Ya hiciste un sacrificio este mes.";
        if (Kitchen.Stopped) Close(); else Draw();
    }

    private void Season()
    {
        feedback = Kitchen.TrySeason() ? "Condimento prohibido añadido   ·   Cordura −20" :
            Kitchen.Seasoned ? "Ya condimentaste este plato." : "Necesitas un ingrediente prohibido.";
        if (Kitchen.Stopped) Close(); else Draw();
    }

    private void Button(string text, int x, int y, int w, int h, Color tint, System.Action action)
    {
        ui.Tint(x, y, w, h, tint);
        ui.Label(text, x + 4, y, w - 8, h, 20, Ink, MiddleCenter, true);
        ui.Button(x, y, w, h, action);
    }

    private void Hint(string hint)
    {
        ui.Tint(124, 474, 752, 53, feedback == null ? Mint : Lilac);
        ui.Label(Kitchen.Paused && AtStation ? "Respirando…" : feedback ?? hint, 134, 474, 732, 53, 20,
            feedback == null ? Sage : Berry, MiddleCenter, true);
    }

    private void Pager(int x, int y, int width, int size, int count)
    {
        int total = (count + size - 1) / size;
        ui.Label($"{row / size + 1}   /   {total}", x + 48, y, width - 96, 42, 22, Ink, MiddleCenter, true);
        if (total < 2) return;
        Button("<", x, y, 48, 42, Lilac, () => TurnPage(-1));
        Button(">", x + width - 48, y, 48, 42, Lilac, () => TurnPage(1));
    }

    private void DrawCabinet()
    {
        if (cabinet.Count == 0)
        {
            ui.Icon(Kind.Basket, 436, 142, 128);
            ui.Label("Aún no tienes ingredientes", 140, 273, 720, 56, 32, Berry, MiddleCenter, true);
            ui.Label("Cosecha en la huerta o compra en el jeep para llenar tu despensa.",
                154, 331, 692, 56, 23, Ink, MiddleCenter);
            Button("Enter    Volver a la cocina", 319, 423, 362, 66, Mint, Close);
            return;
        }

        ui.Label("Cultivo", 149, 123, 185, 40, 21, Sage, MiddleLeft, true);
        ui.Icon(Kind.Bag, 343, 126, 32);
        ui.Label("Mochila", 381, 123, 95, 40, 20, Sage, MiddleLeft, true);
        ui.Icon(Kind.Basket, 489, 126, 32);
        ui.Label("Guardado", 527, 123, 103, 40, 20, Sage, MiddleLeft, true);
        int start = row / CabinetRows * CabinetRows;
        for (int i = start; i < Mathf.Min(start + CabinetRows, cabinet.Count); i++)
        {
            int index = i, item = cabinet[i], y = 166 + (i - start) * 59;
            int carried = bag.Quantity(item), stored = Kitchen.Stored(item);
            ui.Tint(124, y, 752, 56, row == i ? Mint : Cream);
            ui.Box(139, y + 4, 48, 48, Color.white, bag.ItemIcon(item));
            ui.Label(bag.ItemName(item), 195, y, 143, 56, 21, Ink, MiddleLeft, true);
            ui.Button(124, y, 498, 56, () => SelectRow(index));
            if (carried > 0)
            {
                ui.Label($"× {carried}", 339, y, 123, 56, 23, Ink, MiddleCenter);
                Button("Guardar", 633, y + 5, 111, 46, row == i && !take ? Blush : Lilac,
                    () => { row = index; take = false; Accept(); });
            }
            if (stored > 0)
            {
                ui.Label($"× {stored}", 493, y, 123, 56, 23, Ink, MiddleCenter);
                Button("Retirar", 751, y + 5, 111, 46, row == i && take ? Blush : Lilac,
                    () => { row = index; take = true; Accept(); });
            }
        }
        Pager(124, 480, 184, CabinetRows, cabinet.Count);
        ui.Tint(320, 474, 556, 53, feedback == null ? Mint : Lilac);
        ui.Label(feedback ?? "W / S   Cultivo     A / D   Acción     Enter   Mover una unidad",
            330, 474, 536, 53, 20, feedback == null ? Sage : Berry, MiddleCenter, true);
    }

    private void DrawBook()
    {
        // Dos hojas con un lomo central. El recetario conserva los ID de los guardados.
        ui.Card(16, 10, 406, 564);
        ui.Card(416, 10, 568, 564);
        for (int y = 100; y < 500; y += 96)
        {
            ui.Box(396, y, 8, 12, Ink);
            ui.Box(434, y, 8, 12, Ink);
            ui.Box(398, y, 42, 10, Berry);
            ui.Box(398, y + 1, 42, 4, Stitch);
        }

        int available = 0;
        for (int i = 0; i < Kitchen.RecipeCount; i++)
            if (Kitchen.CanStart(i)) available++;
        ui.Bouquet(43, 37);
        ui.Label("Recetario", 112, 32, 154, 56, 34, Berry, MiddleLeft, true);
        ui.Tint(262, 40, 130, 40, Mint);
        ui.Label($"{available} disponibles", 267, 40, 120, 40, 19, Sage, MiddleCenter, true);
        ui.Box(44, 94, 348, 3, Stitch);
        int first = row / BookRows * BookRows;
        for (int i = first; i < Mathf.Min(first + BookRows, Kitchen.RecipeCount); i++)
        {
            int index = i, y = 110 + (i - first) * 84;
            bool selected = row == i;
            ui.Tint(44, y, 348, 78, selected ? Blush : Apricot);
            if (selected) ui.Box(44, y + 9, 5, 60, Berry);
            ui.Box(55, y + 7, 64, 64, Color.white, Art.Dish(i));
            ui.Label(Kitchen.RecipeName(i), 129, y + 5, 253, 37, 23, Ink, MiddleLeft, true);
            bool ready = Kitchen.CanStart(i);
            int missing = 0;
            foreach (int ingredient in Kitchen.Ingredients(i))
                if (Kitchen.Available(ingredient) < Kitchen.Required(i, ingredient)) missing++;
            string status = ready ? "Puedes prepararlo" :
                missing == 1 ? "Falta un ingrediente" : $"Faltan {missing} ingredientes";
            if (ready) ui.Icon(Kind.Leaves, 127, y + 44, 24);
            ui.Label(status, ready ? 157 : 129, y + 41, 218, 30, 18, ready ? Sage : Berry);
            ui.Button(44, y, 348, 78, () => SelectRow(index));
        }
        Pager(88, 460, 256, BookRows, Kitchen.RecipeCount);
        ui.Label("W / S   Elegir      A / D   Página", 44, 509, 348, 40, 19, Sage, MiddleCenter, true);
        DrawRecipe();
    }

    private void DrawRecipe()
    {
        bool ready = Kitchen.CanStart(row);
        ui.Label(Kitchen.RecipeName(row), 452, 27, 354, 62, 31, Berry, MiddleLeft, true);
        Button("Esc   Cerrar", 822, 37, 128, 42, Lilac, Close);
        DrawDish(row, 456, 103, 160);
        ui.Label(Kitchen.Description(row), 640, 94, 308, 70, 22, Ink);
        ui.Icon(Kind.Bolt, 640, 172, 32);
        ui.Label($"+{Kitchen.Energy(row)} energía", 676, 168, 110, 40, 19, Sage, MiddleLeft, true);
        ui.Icon(Kind.Drop, 788, 172, 32);
        ui.Label($"−{Kitchen.Relief(row)} ansiedad", 824, 168, 126, 40, 19, Berry, MiddleLeft, true);
        string estimate = ready ? $"{Kitchen.PreviewScore(row):0.#} pts   ·   {Kitchen.PreviewQuality(row)}" :
            $"Base   {Kitchen.Satisfaction(row)} pts";
        if (Kitchen.Repeats(row)) estimate += $"   ·   Repetición −{Kitchen.RepeatPenalty}%";
        ui.Tint(640, 217, 310, 47, Lilac);
        ui.Label(estimate, 645, 217, 300, 47, 19, Ink, MiddleCenter, true);

        ui.Box(450, 282, 500, 3, Stitch);
        ui.Label("Ingredientes", 450, 287, 195, 36, 22, Berry, MiddleLeft, true);
        ui.Label("Mochila y gabinete", 646, 287, 304, 36, 19, Sage, MiddleRight, true);
        var ingredients = Kitchen.Ingredients(row);
        for (int i = 0; i < ingredients.Count; i++)
        {
            int item = ingredients[i], have = Kitchen.Available(item), need = Kitchen.Required(row, item);
            int x = 450 + (i % 2) * 254, y = 328 + (i / 2) * 53;
            ui.Tint(x, y, 246, 48, have < need ? Blush : Mint);
            ui.Box(x + 6, y + 4, 40, 40, Color.white, bag.ItemIcon(item));
            ui.Label(bag.ItemName(item), x + 50, y, 115, 48, 19, Ink, MiddleLeft, true);
            ui.Label($"{have}/{need}", x + 166, y, 70, 48, 18, have < need ? Berry : Sage, MiddleRight, true);
        }
        if (ready) Button("Enter    Preparar este plato", 450, 448, 500, 58, Mint, Accept);
        else
        {
            ui.Tint(450, 448, 500, 58, Apricot);
            ui.Label("Faltan los ingredientes en rosa", 460, 448, 480, 58, 22, Berry, MiddleCenter, true);
        }
        ui.Label(feedback ?? $"Con {HouseKitchen.MistakeLimit} errores pierdes los ingredientes.",
            450, 512, 500, 39, 18, feedback == null ? Ink : Berry, MiddleCenter);
    }

    private void DrawDish(int recipe, int x, int y, int size)
    {
        // Mantel a cuadros. Dos familias de bandas translúcidas, sin texturas adicionales.
        ui.Tint(x - 5, y - 5, size + 10, size + 10, Rgb(0xF2C6CE));
        int step = size / 8;
        var stripe = new Color32(255, 252, 229, 105);
        for (int i = 0; i < size; i += step)
        {
            ui.Box(x + i, y, step / 2, size, stripe);
            ui.Box(x, y + i, size, step / 2, stripe);
        }
        ui.Box(x, y, size, size, Color.white, Art.Dish(recipe));
    }

    private void DrawPlated()
    {
        DrawDish(dish, 144, 142, 256);
        ui.Bouquet(335, 369);
        ui.Icon(Kind.Heart, 128, 128, 48);
        ui.Label(Kitchen.RecipeName(dish), 446, 126, 428, 60, 35, Berry, MiddleLeft, true);
        ui.Label(Kitchen.Description(dish), 446, 186, 428, 63, 23, Ink);
        Color grade = Kitchen.LastQuality switch
        {
            CropQuality.Oro => Honey,
            CropQuality.Plata => Sky,
            _ => Mint
        };
        ui.Tint(446, 261, 428, 76, grade);
        ui.Label($"{Kitchen.LastScore:0.#} pts", 458, 264, 158, 69, 34, Ink, MiddleCenter, true);
        ui.Box(618, 270, 2, 56, Stitch);
        string award = $"Calidad {Kitchen.LastQuality}";
        if (Kitchen.LastRepeated) award += $"\nRepetición −{Kitchen.RepeatPenalty}%";
        ui.Label(award, 626, 264, 238, 69, 22, Ink, MiddleCenter, true);
        ui.Icon(Kind.Bolt, 446, 358, 32);
        ui.Label($"+{Kitchen.Energy(dish)} energía", 482, 353, 103, 42, 20, Sage, MiddleLeft, true);
        ui.Icon(Kind.Drop, 585, 358, 32);
        ui.Label($"−{Kitchen.Relief(dish)} ansiedad", 621, 353, 114, 42, 20, Berry, MiddleLeft, true);
        ui.Icon(Kind.Coin, 735, 358, 32);
        ui.Label($"{Kitchen.Price(dish)} monedas", 771, 353, 106, 42, 20, Ink, MiddleLeft, true);
        ui.Box(124, 429, 752, 3, Stitch);
        ui.Icon(Kind.Bag, 133, 457, 48);
        ui.Label($"+1 en la mochila    ·    Total {Kitchen.DishCount(dish)}", 193, 451, 319, 61, 22, Sage, MiddleLeft, true);
        Button("Enter    Volver a la cocina", 521, 451, 355, 61, Mint, Close);
    }

    private void DrawNotice()
    {
        if (failed) ui.Icon(Kind.Flame, 439, 149, 122);
        else if (dish >= 0) DrawDish(dish, 420, 128, 160);
        else ui.Icon(Kind.Drop, 439, 149, 122);
        string text = result ?? (station == Station.Sink ?
            "¡Todo preparado! Ve al horno para terminar la receta." :
            "Ve al fregadero para elegir, lavar y cortar los ingredientes.");
        ui.Label(text, 150, 300, 700, 80, 25, Ink, MiddleCenter, true);
        Button("Enter    Volver a la cocina", 319, 423, 362, 66, Mint, Close);
    }

    private Sprite IngredientIcon(int step, int total)
    {
        var ingredients = Kitchen.Ingredients(dish);
        int index = Mathf.RoundToInt(step * (ingredients.Count - 1f) / (total - 1));
        return bag.ItemIcon(ingredients[index]);
    }

    private void DrawWash()
    {
        ui.Tint(343, 230, 314, 164, Sky);
        for (int i = 0; i < Strokes; i++)
            ui.Icon(Kind.Drop, 363 + i * 47, 240, i < hits ? 17 : 32);
        ui.Box(452 + StrokeDirection * 22, 280, 96, 96, Color.white, IngredientIcon(hits, Strokes));
        Button("A   Izquierda", 155, 273, 166, 74, StrokeDirection < 0 ? Blush : Cream, () => Move(-1, 0));
        Button("D   Derecha", 679, 273, 166, 74, StrokeDirection > 0 ? Blush : Cream, () => Move(1, 0));
        ui.Label($"Lavado     {hits} / {Strokes}", 220, 402, 560, 50, 23, Ink, MiddleCenter, true);
        Hint("Alterna A y D para frotar los ingredientes bajo el agua.");
    }

    private void DrawCut()
    {
        ui.Tint(196, 277, 608, 93, Honey);
        ui.Box(230, 293, ChannelWidth, 60, Cream);
        for (int i = 0; i < 3; i++)
        {
            int x = 230 + Mathf.RoundToInt(ChannelWidth * (.2f + .3f * i));
            if (i == hits) ui.Box(x - CutTolerance * ChannelWidth, 286, 2 * CutTolerance * ChannelWidth, 74, Rgb(0x9BD7AE));
            if (i < hits) ui.Icon(Kind.Leaves, x - 20, 303, 40);
            else ui.Box(x - 24, 299, 48, 48, Color.white, IngredientIcon(i, 3));
        }
        needle = ui.Box(198 + ChannelWidth * KnifePosition, 242, 64, 96, Color.white, Art.Knife);
        Button($"Enter    Cortar     {hits} / 3", 323, 391, 354, 62, Blush, Accept);
        Hint("Corta cuando el filo del cuchillo pase por la franja verde.");
    }

    private void DrawBake()
    {
        ui.Icon(Kind.Flame, 163, 280, 52);
        ui.Label("Frío", 230, 232, 112, 44, 21, Ink);
        ui.Label("Al punto", 473, 232, 162, 44, 21, Sage, MiddleCenter, true);
        ui.Label("Caliente", 658, 232, 112, 44, 21, Ink, MiddleRight);
        ui.Tint(222, 282, 556, 45, Sky);
        ui.Box(473, 287, 162, 35, Rgb(0x9BD7AE));
        ui.Box(635, 287, 135, 35, Blush);
        needle = ui.Box(226, 283, 8, 43, Berry);
        ui.Tint(222, 341, 556, 29, Lilac);
        fill = ui.Box(230, 346, 0, 19, Sage);
        Button("Mantén Enter para calentar", 305, 391, 390, 62, Honey, () => heating = true);
        Hint("Acumula 3 s en verde. Suelta para enfriar. En rojo se quema.");
    }

    private void DrawServe()
    {
        DrawDish(dish, 235, 220, 160);
        ui.Label($"Adornos   {hits}/{Garnishes.Length}    ·    Sigue el orden", 445, 224, 325, 45, 21, Sage, MiddleCenter, true);
        for (int i = 0; i < Garnishes.Length; i++)
        {
            int x = 476 + i * 94;
            ui.Tint(x, 283, 75, 75, i == hits ? Blush : i < hits ? Mint : Cream);
            ui.Icon(Garnishes[Garnish(i)], x + 13, 296, 49);
            if (i < hits) ui.Box(x + 10, 349, 55, 4, Sage);
            int choice = i;
            x = 190 + 211 * i;
            Button("      " + Toppings[i], x, 391, 197, 62, i == row ? Blush : Lilac,
                () => { row = choice; Accept(); });
            ui.Icon(Garnishes[i], x + 13, 405, 34);
        }
        ui.Box(476, 365, 264, 17, Cream);
        ui.Box(608 - 264 * CutTolerance, 365, 528 * CutTolerance, 17, Rgb(0x9BD7AE));
        needle = ui.Box(472 + 264 * KnifePosition, 364, 8, 19, Berry);
        Hint("A / D   Elegir adorno    ·    Enter   Colocar uno por cada pulso verde");
    }
}
