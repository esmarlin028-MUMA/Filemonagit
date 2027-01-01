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
    private const float BakeSeconds = 3f;
    private const float ChannelWidth = 540;
    private static readonly Color Sky = Rgb(0xC9ECF3), Honey = Rgb(0xFFDB9F);
    private HouseKitchenArt Art => bag.KitchenArt;
    private Phase PhaseNow => Kitchen.CurrentPhase;
    private bool AtStation => station == (PhaseNow is Phase.Bake or Phase.Serve ? Station.Oven : Station.Sink);
    private Station station;
    private InputAction jump;
    private int row, hits, dish;
    private bool take, heating, failed, breathing;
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
        take = heating = failed = false;
        breathing = Kitchen.Paused;

        if (station == Station.Cabinet)
        {
            for (int i = 0; i < Kitchen.IngredientCount; i++)
            {
                if (Kitchen.Available(i) == 0) continue;
                row = i;
                take = bag.Quantity(i) == 0;
                break;
            }
        }
        else if (PhaseNow == Phase.Idle)
            for (int i = 0; i < Kitchen.RecipeCount; i++)
                if (Kitchen.CanStart(i)) { row = i; break; }
        Draw();
    }

    protected override void HandleInput(Vector2Int step, Pointer pointer)
    {
        if (Kitchen.Stopped) { Close(); return; }
        if (AtStation && PhaseNow != Phase.Idle)
        {
            if (Kitchen.Paused) return;
            if (breathing)
            {
                breathing = false;
                feedback = null;
                Draw();
            }
            var keys = Keyboard.current;
            if (keys?.spaceKey.wasPressedThisFrame == true) { Breathe(); return; }
            if (keys?.deleteKey.wasPressedThisFrame == true) { Discard(); return; }
            if (keys?.vKey.wasPressedThisFrame == true) { Sip(keys.shiftKey.isPressed); return; }
        }
        if (pointer?.press.isPressed != true) heating = false;
        if (pointer?.press.wasPressedThisFrame == true) ui.Click(pointer.position.ReadValue());
        else if (step != Vector2Int.zero) Move(step.x, step.y);
        else if (interact.WasPressedThisFrame() || jump.WasPressedThisFrame()) Accept();

        // Only the timer and its indicators run while the rest of the game is paused.
        if (IsOpen && AtStation && !Kitchen.Paused)
            Tick(Mathf.Min(Time.unscaledDeltaTime, .08f), heating || interact.IsPressed() || jump.IsPressed());
    }

    private void Move(int dx, int dy)
    {
        feedback = null;
        if (station == Station.Cabinet)
        {
            row = (row + dy + Kitchen.IngredientCount) % Kitchen.IngredientCount;
            if (dx != 0) take = dx > 0;
        }
        else if (!AtStation || result != null) return;
        else if (PhaseNow == Phase.Idle)
            row = (row + dy + Kitchen.RecipeCount) % Kitchen.RecipeCount;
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
            bool changed = take ? Kitchen.TryTake(row) : Kitchen.TryStore(row);
            feedback = changed ? $"{bag.ItemName(row)}  ·  {(take ? "En la mochila" : "En el gabinete")} +1" :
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
            if (row != Garnish(hits)) Miss("Sigue el orden de los adornos.", "Falló la presentación.");
            else if (!OnBeat) Miss("Coloca el adorno en el pulso verde.", "Falló la presentación.");
            else if (++hits == Garnishes.Length) result = Kitchen.FinishServing();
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
            needle.rectTransform.anchoredPosition = new Vector2(472 + 264 * KnifePosition, -364);
            needle.color = OnBeat ? Sage : Berry;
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
        bool preparing = AtStation && PhaseNow != Phase.Idle && result == null && station != Station.Cabinet;
        ui.Card(92, 28, 816, preparing ? 572 : 528);
        ui.Bouquet(124, 53);
        string title = station switch
        {
            Station.Cabinet => "Gabinetes",
            Station.Sink => PhaseNow == Phase.Idle ? "Recetario" : "Fregadero",
            _ => "Horno"
        };
        if (result != null) title = failed ? "Receta fallida" : "¡Plato listo!";
        if (preparing) title += $"   ·   Frustración {Kitchen.Frustration}%";
        ui.Label(title, 215, 44, 510, 57, 34, Berry, MiddleCenter, true);
        Button("Esc   Cerrar", 732, 55, 144, 40, Lilac, Close);
        ui.Box(124, 111, 752, 3, Rgb(0xEBCBB6));

        if (station == Station.Cabinet) DrawCabinet();
        else if (!AtStation || result != null) DrawNotice();
        else if (PhaseNow == Phase.Idle) DrawBook();
        else
        {
            ui.Label(Kitchen.RecipeName(dish), 140, 121, 155, 40, 22, Ink, MiddleLeft, true);
            Button("Sacrificio −25% salud máx.", 298, 121, 176, 40, Blush, Sacrifice);
            Button(Kitchen.Seasoned ? "Ya condimentado" : $"Prohibido ×{Kitchen.ForbiddenStock} · −20 cordura",
                478, 121, 163, 40, Lilac, Season);
            int remaining = HouseKitchen.MistakeLimit - Kitchen.Mistakes;
            ui.Tint(648, 121, 210, 40, remaining == 1 ? Blush : Lilac);
            ui.Label($"Errores   {Kitchen.Mistakes} / {HouseKitchen.MistakeLimit}", 648, 121, 210, 40, 21, Berry, MiddleCenter, true);
            for (int i = 0; i < Steps.Length; i++)
            {
                int x = 140 + 181 * i;
                bool current = (int)PhaseNow == i + 1;
                ui.Tint(x, 167, 176, 40, current ? Blush : i + 1 < (int)PhaseNow ? Mint : Cream);
                ui.Label($"{i+1}   {Steps[i]}", x, 167, 176, 40, 20,
                    current ? Berry : Sage, MiddleCenter, current);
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

    private void DrawCabinet()
    {
        ui.Label("Cultivo", 149, 123, 185, 40, 21, Sage, MiddleLeft, true);
        ui.Icon(Kind.Bag, 343, 126, 32);
        ui.Label("Mochila", 381, 123, 95, 40, 20, Sage, MiddleLeft, true);
        ui.Icon(Kind.Basket, 489, 126, 32);
        ui.Label("Guardado", 527, 123, 103, 40, 20, Sage, MiddleLeft, true);
        const int perPage = 5;
        int start = row / perPage * perPage;
        for (int i = start; i < Mathf.Min(start + perPage, Kitchen.IngredientCount); i++)
        {
            int index = i, y = 166 + (i - start) * 59;
            ui.Tint(124, y, 752, 56, row == i ? Mint : Cream);
            ui.Box(139, y + 5, 48, 46, Color.white, bag.ItemIcon(i));
            ui.Label(bag.ItemName(i), 198, y, 140, 56, 21, Ink, MiddleLeft, true);
            ui.Label($"{bag.Quantity(i)}", 339, y, 123, 56, 23, Ink, MiddleCenter);
            ui.Label($"{Kitchen.Stored(i)}", 493, y, 123, 56, 23, Ink, MiddleCenter);
            Button("Guardar", 633, y + 5, 111, 46, row == i && !take ? Blush : Lilac,
                () => { row = index; take = false; Accept(); });
            Button("Retirar", 751, y + 5, 111, 46, row == i && take ? Blush : Lilac,
                () => { row = index; take = true; Accept(); });
        }
        Hint($"W / S   Cultivo {row + 1}/{Kitchen.IngredientCount}     ·     A / D   Acción     ·     Enter   Mover una unidad");
        Button("<", 125, 480, 50, 41, Cream, () => Move(0, -1));
        Button(">", 825, 480, 50, 41, Cream, () => Move(0, 1));
    }

    private void DrawBook()
    {
        ui.Label("Elige una receta", 133, 125, 349, 40, 22, Sage, MiddleCenter, true);
        for (int i = 0; i < Kitchen.RecipeCount; i++)
        {
            int index = i, y = 171 + i * 73;
            ui.Tint(124, y, 358, 68, row == i ? Blush : Cream);
            ui.Box(133, y + 2, 64, 64, Color.white, Art.Dish(i));
            ui.Label(Kitchen.RecipeName(i), 204, y, 235, 68, 22, Ink, MiddleLeft, row == i);
            if (Kitchen.CanStart(i)) ui.Icon(Kind.Leaves, 442, y + 17, 32);
            ui.Button(124, y, 358, 68, () => { row = index; feedback = null; Draw(); });
        }
        ui.Tint(504, 132, 372, 248, Lilac);
        ui.Label("Mochila y gabinetes", 519, 138, 342, 36, 22, Ink, MiddleCenter, true);
        int top = 177;
        for (int i = 0; i < Kitchen.IngredientCount; i++)
        {
            int needed = Kitchen.Required(row, i);
            if (needed == 0) continue;
            int count = Kitchen.Available(i);
            ui.Box(538, top, 47, 45, Color.white, bag.ItemIcon(i));
            ui.Label(bag.ItemName(i), 599, top, 150, 45, 21, Ink);
            ui.Label($"{count} / {needed}", 751, top, 89, 45, 21, count < needed ? Berry : Sage, MiddleRight, true);
            top += 52;
        }
        ui.Icon(Kind.Bolt, 527, 288, 34);
        ui.Label($"+{Kitchen.Energy(row)} energía", 566, 287, 129, 36, 19, Sage, MiddleLeft, true);
        ui.Icon(Kind.Drop, 700, 288, 34);
        ui.Label($"-{Kitchen.Relief(row)} ansiedad", 739, 287, 124, 36, 19, Berry, MiddleLeft, true);
        ui.Label($"Satisfacción base   {Kitchen.Satisfaction(row)}", 519, 329, 342, 36, 20, Ink, MiddleCenter, true);
        bool ready = Kitchen.CanStart(row);
        Button(ready ? "Enter    Preparar" : "Faltan ingredientes", 504, 393, 372, 65, ready ? Blush : Cream, Accept);
        Hint($"W / S   Elegir    ·    Con {HouseKitchen.MistakeLimit} errores pierdes el plato y los ingredientes.");
    }

    private void DrawNotice()
    {
        if (failed) ui.Icon(Kind.Flame, 439, 149, 122);
        else if (dish >= 0) ui.Box(414, 119, 172, 172, Color.white, Art.Dish(dish));
        else ui.Icon(Kind.Drop, 439, 149, 122);
        string text = result ?? (station == Station.Sink ?
            "¡Todo preparado! Ve al horno para terminar la receta." :
            "Ve al fregadero para elegir, lavar y cortar los ingredientes.");
        ui.Label(text, 150, 300, 700, 80, 25, Ink, MiddleCenter, true);
        Button("Enter    Volver a la cocina", 319, 423, 362, 66, Mint, Close);
    }

    private Sprite IngredientIcon(bool last)
    {
        for (int i = 0; i < Kitchen.IngredientCount; i++)
        {
            int item = last ? Kitchen.IngredientCount - 1 - i : i;
            if (Kitchen.Required(dish, item) > 0) return bag.ItemIcon(item);
        }
        return null;
    }

    private void DrawWash()
    {
        ui.Tint(343, 230, 314, 164, Sky);
        for (int i = 0; i < Strokes; i++)
            ui.Icon(Kind.Drop, 363 + i * 47, 240, i < hits ? 17 : 32);
        ui.Box(451 + StrokeDirection * 22, 280, 98, 98, Color.white, IngredientIcon(hits >= Strokes / 2));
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
            else ui.Box(x - 25, 298, 50, 50, Color.white, IngredientIcon(i == 2));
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
        ui.Box(247, 219, 153, 153, Color.white, Art.Dish(dish));
        ui.Label("Sigue este orden", 445, 232, 325, 39, 21, Sage, MiddleCenter, true);
        for (int i = 0; i < Garnishes.Length; i++)
        {
            int x = 476 + i * 94;
            ui.Tint(x, 283, 75, 75, i == hits ? Blush : i < hits ? Mint : Cream);
            ui.Icon(Garnishes[Garnish(i)], x + 13, 296, 49);
            if (i < hits) ui.Icon(Garnishes[Garnish(i)], 258 + 43 * i, 242, 42);
            int choice = i;
            x = 190 + 211 * i;
            Button("      " + Toppings[i], x, 391, 197, 62, i == row ? Blush : Lilac,
                () => { row = choice; Accept(); });
            ui.Icon(Garnishes[i], x + 13, 405, 34);
        }
        ui.Box(476, 365, 264, 17, Cream);
        ui.Box(608 - 264 * CutTolerance, 365, 528 * CutTolerance, 17, Rgb(0x9BD7AE));
        needle = ui.Box(472 + 264 * KnifePosition, 364, 8, 19, Berry);
        Hint("A / D   Elegir adorno    ·    Enter   Colocar al ritmo del pulso verde");
    }
}
