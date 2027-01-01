using UnityEngine;
using UnityEngine.InputSystem;
using static MenuCanvas;
using Kind = MenuIcons.Kind;
using static UnityEngine.TextAnchor;

[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class CharacterMenu : MonoBehaviour
{
    private enum Page { Status, Items, Gear, Seeds, Calendar, Visits, Save, Load, Exit }
    private static readonly string[] Titles =
        { "Estado", "Ítems", "Equipamiento", "Semillas", "Calendario", "Visitas", "Guardar", "Cargar", "Salir" };
    private static readonly Kind[] Symbols =
        { Kind.Heart, Kind.Bag, Kind.Hat, Kind.Seed, Kind.Calendar, Kind.Coin, Kind.Save, Kind.Load, Kind.Exit };
    private static readonly Kind[] GearIcons =
        { Kind.Gloves, Kind.Basket, Kind.Shovel, Kind.Axe, Kind.Pliers };

    private static CharacterMenu active;
    private static int closedAt = -1;
    // A confirmation that closes the menu must never also act on the world.
    public static bool BlocksGameplay => active || Time.frameCount == closedAt || InteractionMenu.BlocksGameplay;
    public static bool InteractPressed => !BlocksGameplay &&
        InputSystem.actions["Player/Interact"].WasPressedThisFrame();

    private MenuCanvas ui;
    private PlayerController2D player;
    private GameManager game;
    private PlayerInventory bag;
    private FarmKitchenSlice kitchen;
    private InputAction toggle, confirm;
    private Page page;
    private bool inside, hasSave;
    private int row;
    private const int Columns = 5, PageSize = 2 * Columns;
    private readonly System.Collections.Generic.List<int> stock = new();
    private bool BrowsingStock => page is Page.Items or Page.Seeds;
    private int lastHour = -1;
    private bool lastDirty, lastNear, lastEnded;
    private float previousSpeed;
    private string message, lastPrompt;
    private int Rows => page switch
    {
        Page.Items or Page.Seeds => stock.Count,
        Page.Gear => bag.EquipmentCount,
        Page.Visits when bag.Map => 4,
        _ => 0
    };
    private void Awake()
    {
        player = GetComponent<PlayerController2D>();
        game = FindFirstObjectByType<GameManager>();
        if (!game) game = new GameObject("GameManager").AddComponent<GameManager>();
        kitchen = FindFirstObjectByType<FarmKitchenSlice>();
        if (!TryGetComponent(out bag)) bag = gameObject.AddComponent<PlayerInventory>();
        bag.Initialize(game);
        toggle = InputSystem.actions["Player/Menu"];
        confirm = InputSystem.actions["Player/Interact"];
        ui = new MenuCanvas(transform);
    }

    private void OnDisable()
    {
        if (active == this) Close();
        if (ui == null) return;
        ui.Begin(false);
        ui.End();
        lastPrompt = null;
    }

    private void OnDestroy() => ui?.Dispose();

    private void Update()
    {
        if (InteractionMenu.BlocksGameplay || player.IsVaulting) return;
        var pointer = Pointer.current;
        var keys = Keyboard.current;
        if (!active && !game.HasEnded && keys?.rKey.wasPressedThisFrame == true && AtWell)
            game.FlushWell();
        if (toggle.WasPressedThisFrame())
        {
            if (active == this) Close();
            else if (!active) Open();
            return;
        }
        if (pointer?.press.wasPressedThisFrame == true)
        {
            ui.Click(pointer.position.ReadValue());
            return;
        }
        if (active != this) return;
        if (BrowsingStock && Rows > PageSize && Mouse.current is { } mouse)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0) { ChangePage(scroll > 0 ? -1 : 1); return; }
        }
        if (keys != null)
        {
            if (keys.escapeKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame)
            {
                Back();
                return;
            }
            bool up = keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame;
            bool down = keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame;
            bool left = keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame;
            bool right = keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame;
            if (inside && BrowsingStock && (up || down || left || right))
            {
                if (left && row == 0) { Back(); return; }
                int step = up ? -Columns : down ? Columns : left ? -1 : 1;
                int next = row + step;
                if (next < 0) next = Rows - 1;
                else if (next >= Rows)
                    next = down && row / Columns < (Rows - 1) / Columns ? Rows - 1 : 0;
                row = next;
                message = null;
                Draw();
                return;
            }
            if (inside && Rows == 0 && (up || down || left || right))
            {
                row = 1 - row;
                Draw();
                return;
            }
            if (up || down)
            {
                int step = up ? -1 : 1;
                if (!inside) Select((Page)(((int)page + step + Titles.Length) % Titles.Length));
                else
                {
                    message = null;
                    row = (row + step + Rows) % Rows;
                    Draw();
                }
                return;
            }
            if (left && inside) { Back(); return; }
            if (right && !inside && Rows > 0) { Accept(); return; }
        }
        if (confirm.WasPressedThisFrame()) Accept();
    }

    private bool AtWell => bag.Map && !bag.Map.InsideHouse &&
        Vector2.Distance(GetComponent<BoxCollider2D>().bounds.center, CountrysideMap.Well) < 2.2f;

    private void LateUpdate()
    {
        if (InteractionMenu.BlocksGameplay || player.IsVaulting)
        {
            if (lastPrompt != null)
            {
                ui.Begin(false);
                ui.End();
                lastPrompt = null;
            }
            return;
        }
        if (active) return;
        int hour = ((game.CurrentChapter * TimeManager.DaysPerMonth + game.Clock.Day) * 24) + game.Clock.Hour;
        bool near = AtWell;
        if (lastPrompt == bag.Prompt && lastHour == hour && lastDirty == game.NeedsCleaning &&
            lastNear == near && lastEnded == game.HasEnded) return;
        lastHour = hour;
        lastDirty = game.NeedsCleaning;
        lastNear = near;
        lastEnded = game.HasEnded;
        lastPrompt = bag.Prompt;
        ui.Begin(false);
        if (lastEnded && bag.Map)
        {
            ui.Card(165, 145, 670, 280);
            string title = game.EndingId == nameof(EndingManager.Ending.CierreSanitario) ?
                "Cierre sanitario" : game.EndingId;
            ui.Label($"Final · {title}", 188, 174, 624, 74, 46, Berry, MiddleCenter, true);
            ui.Label($"{game.Clock.CurrentMonth} · Día {game.Clock.Day}   /   Deuda {game.Debt}",
                188, 253, 624, 58, 26, Ink, MiddleCenter);
            ui.Label("X   ·   Menú y partidas guardadas", 188, 330, 624, 52, 23, Sage, MiddleCenter);
        }
        else if (bag.Map)
        {
            var clock = game.Clock;
            ui.Tint(0, 0, 275, 42, Cream);
            ui.Label($"{clock.CurrentMonth} {clock.Day}    ·    {clock.Hour:00} h    ·    Meta {ChapterData.TargetFor(clock.CurrentMonth)}",
                8, 0, 259, 42, 20, Ink, MiddleCenter, true);
            string alert = near ? lastDirty ? "R   ·   Purgar el arroyo desde el pozo" : "Pozo alto · Agua limpia" :
                lastDirty ? "Agua contaminada · Pulsa R junto al pozo norte antes del cierre" :
                game.MarketOpen ? "Mercado negro   ·   X / Visitas" :
                clock.Day == 2 && !game.CommissionDelivered ? "Encargo de visita   ·   X / Visitas" : null;
            if (alert == null && clock.Day == 1 && game.CurrentChapter > 1)
            {
                var previous = clock.CurrentMonth - 1;
                alert = $"{ChapterData.JudgeFor(previous)} · {game.Score(previous):0.#} pts · " +
                    (game.Passed(previous) ? "Meta superada" : "Meta pendiente");
            }
            if (alert != null)
            {
                ui.Tint(410, 0, 590, 42, lastDirty ? Blush : Cream);
                ui.Label(alert, 420, 0, 570, 42, 20, Berry, MiddleCenter, true);
            }
        }
        ui.Tint(854, 538, 146, 46, Cream);
        ui.Icon(Kind.Flower, 863, 545, 32);
        ui.Label("X   Menú", 900, 538, 90, 46, 20, Ink, MiddleCenter, true);
        ui.Button(854, 538, 146, 46, Open);
        if (!lastEnded && !string.IsNullOrEmpty(lastPrompt))
        {
            ui.Tint(217, 528, 566, 56, Cream);
            ui.Label(lastPrompt, 233, 528, 534, 56, 22, Ink, MiddleCenter, true);
        }
        ui.End();
    }

    private void Open()
    {
        if (active) return;
        active = this;
        previousSpeed = Time.timeScale;
        Time.timeScale = 0;
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        lastPrompt = null;
        hasSave = PlayerSave.HasSave(player);
        Select(Page.Status);
    }

    private void Close()
    {
        active = null;
        closedAt = Time.frameCount;
        Time.timeScale = previousSpeed;
    }

    private void Select(Page next)
    {
        page = next;
        inside = false;
        row = 0;
        message = null;
        Draw();
    }

    private void Back()
    {
        if (inside) Select(page);
        else Close();
    }

    private void Accept()
    {
        if (!inside)
        {
            if (Rows == 0 && page != Page.Save && page != Page.Load && page != Page.Exit) return;
            if (page == Page.Load && !hasSave) return;
            inside = true;
            row = 0;
            message = null;
        }
        else if (page == Page.Seeds) { Back(); return; }
        else if (game.HasEnded && Rows > 0) message = "La historia terminó.";
        else if (page == Page.Visits) Visit();
        else if (page == Page.Items) message = bag.UseItem(stock[row]);
        else if (page == Page.Gear) message = bag.ToggleEquipment(row);
        else if (row == 0) { Back(); return; }
        else
        {
            inside = false;
            if (page == Page.Save)
            {
                PlayerSave.TrySave(player, game, bag, out message);
                hasSave = PlayerSave.HasSave(player);
            }
            else if (page == Page.Load)
            {
                if (PlayerSave.TryLoad(player, game, bag, out message))
                {
                    Close();
                    return;
                }
            }
            else if (page == Page.Exit)
            {
                Close();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return;
            }
        }
        Draw();
    }

    private void Draw()
    {
        if (BrowsingStock)
        {
            bag.CollectStock(stock, page == Page.Seeds);
            row = Mathf.Clamp(row, 0, Mathf.Max(0, Rows - 1));
            if (Rows == 0) inside = false;
        }
        ui.Begin(true);
        ui.Card(0, 0, 278, 440);
        ui.Label("Menú", 65, 19, 148, 52, 30, Berry, MiddleCenter, true);
        ui.Bouquet(12, 14);
        ui.Bouquet(194, 14);
        for (int i = 0; i < Titles.Length; i++)
        {
            int y = 68 + 40 * i;
            var next = (Page)i;
            if (page == next) ui.Tint(18, y, 242, 39, inside ? Mint : Blush);
            ui.Icon(Symbols[i], 32, y + 5, 32);
            ui.Label(Titles[i], 76, y, 174, 43, 22, page == next ? Berry : Ink,
                MiddleLeft, page == next);
            ui.Button(18, y, 242, 39, () => Select(next));
        }

        ui.Card(0, 450, 278, 80);
        int coinsY = bag.Wood > 0 ? 458 : 474;
        ui.Icon(Kind.Coin, 24, coinsY, 32);
        ui.Label($"{game.Money} monedas", 62, coinsY, 192, 32, 20, Ink, MiddleRight, true);
        if (bag.Wood > 0)
        {
            ui.Icon(Kind.Wood, 24, 490, 32);
            ui.Label($"Madera × {bag.Wood}", 62, 490, 192, 32, 20, Ink, MiddleRight, true);
        }
        ui.Card(294, 0, 706, 530);
        ui.Banner(game.Clock);
        ui.Label(Titles[(int)page], 332, 158, 320, 44, 28, Berry, MiddleLeft, true);
        if (BrowsingStock && Rows > PageSize) PageControls();
        else ui.Label($"Capítulo {game.CurrentChapter} de {(int)TimeManager.Month.Noviembre}",
            658, 158, 304, 44, 20, Sage, MiddleRight, true);
        ui.Box(332, 204, 630, 3, Rgb(0xEBCBB6));

        switch (page)
        {
            case Page.Status: Status(); break;
            case Page.Calendar: Calendar(); break;
            case Page.Visits: Visits(); break;
            case Page.Seeds:
            case Page.Items: DrawStock(); break;
            case Page.Gear: Equipment(); break;
            default: FileActions(); break;
        }
        string command = !inside ? "Elegir" : page switch
        {
            Page.Items => stock[row] == bag.MilkIndex ? "Beber" : "Comer",
            Page.Seeds => "Volver",
            Page.Gear => bag.IsEquipped(row) ? "Quitar" : "Equipar",
            _ => "Confirmar"
        };
        ui.Tint(0, 540, 1000, 44, Lilac);
        ui.Label($"Flechas / WASD    Mover          Enter    {command}          Esc    Volver",
            15, 540, 790, 44, 19, Ink, MiddleCenter, true);
        ui.Label("X    Cerrar", 808, 540, 172, 44, 19, Berry, MiddleCenter, true);
        ui.Button(808, 540, 172, 44, Close);
        ui.End();
    }

    private void Status()
    {
        var stats = game.Stats;
        Meter(0, Kind.Heart, $"Salud / {stats.MaxHealth}", stats.Health, 0xEF8194);
        Meter(1, Kind.Bolt, "Energía", stats.Energy, 0xEFB850);
        Meter(2, Kind.Moon, "Cordura", stats.Sanity, 0xAA95D4);
        Meter(3, Kind.Drop, "Ansiedad", stats.Anxiety, 0x77B7D7);
        Meter(4, Kind.Flame, "Frustración", stats.Frustration, 0xED976B);
        ui.Tint(328, 446, 638, 56, Mint);
        ui.Label($"Dinero    {game.Money}", 353, 446, 270, 56, 21, Sage, MiddleLeft, true);
        ui.Label($"Deuda    {game.Debt}", 636, 446, 301, 56, 21, Sage, MiddleRight, true);
    }

    private void Meter(int i, Kind icon, string title, int value, int color)
    {
        int y = 217 + i * 44;
        ui.Icon(icon, 332, y + 2, 32);
        ui.Label(title, 378, y, 150, 36, 21, Ink);
        ui.Tint(526, y + 6, 340, 24, Rgb(0xE8D9D5));
        float width = 330 * value / 100f;
        if (width > 0)
        {
            ui.Box(531, y + 11, width, 14, Rgb(color));
            ui.Box(531, y + 11, width, 4, Color.Lerp(Rgb(color), Color.white, .42f));
        }
        ui.Label($"{value} %", 870, y, 90, 36, 20, Ink, MiddleRight, true);
    }

    private void Calendar()
    {
        var clock = game.Clock;
        for (int i = 0; i < (int)TimeManager.Month.Noviembre; i++)
        {
            int x = 328 + i % 4 * 161, y = 222 + i / 4 * 90;
            bool today = i + 1 == game.CurrentChapter;
            ui.Tint(x, y, 154, 82, today ? Blush : i + 1 < game.CurrentChapter ? Mint : Lilac);
            var month = (TimeManager.Month)(i + 1);
            string verdict = i + 1 > game.CurrentChapter ? $"Meta {ChapterData.TargetFor(month)}" :
                $"{game.Score(month):0.#} / {ChapterData.TargetFor(month)}";
            if (i + 1 < game.CurrentChapter && !game.Passed(month)) ui.Tint(x, y, 154, 82, Cream);
            ui.Label(verdict, x, y + 7, 154, 30, 17, today ? Berry : Ink, MiddleCenter);
            ui.Label(((TimeManager.Month)(i+1)).ToString(), x, y + 34, 154, 38, 21, Ink, MiddleCenter, true);
            if (today) ui.Icon(Kind.Flower, x + 110, y - 4, 32);
        }
        ui.Label($"Día {clock.Day} de {TimeManager.DaysPerMonth}", 333, 404, 145, 45, 21, Ink, MiddleLeft, true);
        for (int day = 1; day <= TimeManager.DaysPerMonth; day++)
        {
            int x = 486 + 121 * (day-1);
            ui.Tint(x, 405, 115, 44, day == clock.Day ? Blush : day < clock.Day ? Mint : Cream);
            ui.Label(day == clock.Day ? "Hoy" : $"Día {day}", x, 405, 115, 44, 19, Ink, MiddleCenter, true);
        }
        ui.Label($"{ChapterData.JudgeFor(clock.CurrentMonth)}   ·   Cuenta el mejor plato   ·   Inspección el día 4 a las 22 h",
            332, 457, 630, 43, 21, Sage, MiddleCenter, true);
    }

    private void Visit()
    {
        switch (row)
        {
            case 0:
                message = game.TryCommission(bag) ? "Entregado. La visita te ayudará a cuidar el agua." :
                    "Solo el día 2, una vez y con un tomate en la mochila.";
                break;
            case 1:
            case 2:
                message = game.TryBuyForbidden(bag, row == 2) ? "Recibiste una ración prohibida." :
                    game.MarketOpen ? "Revisa tus monedas y el espacio disponible." : "El mercado abre a las 16 h.";
                break;
            case 3:
                game.PayDebt();
                message = $"Deuda pendiente · {game.Debt}";
                break;
        }
    }

    private void Visits()
    {
        if (!bag.Map)
        {
            ui.Label("Visitas disponibles en la campiña.", 340, 280, 614, 56, 23, Ink, MiddleCenter);
            return;
        }
        string[] choices = {
            game.CommissionDelivered ? "Encargo entregado" : $"Día 2 · Entregar un tomate   +{bag.Price(0)} monedas",
            $"Mercado nocturno · Comprar ración prohibida   −{bag.BuyPrice(0)} monedas",
            $"Mercado nocturno · Pedir ración a crédito   +{bag.BuyPrice(0)} deuda",
            $"Pagar con el saldo disponible   ·   Deuda {game.Debt}"
        };
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i, y = 217 + 45 * i;
            ui.Tint(328, y, 638, 41, inside && row == i ? Blush : Cream);
            ui.Label(choices[i], 342, y, 605, 41, 21, Ink, MiddleLeft, true);
            ui.Button(328, y, 638, 41, () =>
            {
                if (inside && row == index) { Accept(); return; }
                inside = true;
                row = index;
                message = null;
                Draw();
            });
        }
        ui.Label($"Raciones: {game.ForbiddenStock}   ·   Mercado de 16 a 22 h   ·   Agua: {(game.NeedsCleaning ? "contaminada" : "limpia")}",
            332, 399, 630, 42, 20, Sage, MiddleCenter, true);
        string hint = game.NeedsCleaning ? "Purga el agua con R junto al pozo del norte antes de la inspección." :
            game.Clock.CurrentMonth == TimeManager.Month.Julio ?
            "Entrega el encargo para evitar el sabotaje del día 3." :
            "Más de 500 de deuda al cerrar dos meses seguidos causa la ruina.";
        ui.Tint(328, 445, 638, 58, Mint);
        ui.Label(message ?? hint, 338, 445, 618, 58, 20, Ink, MiddleCenter);
    }

    private void ChangePage(int step)
    {
        int pages = (Rows + PageSize - 1) / PageSize;
        int target = (row / PageSize + step + pages) % pages;
        row = Mathf.Min(target * PageSize + row % PageSize, Rows - 1);
        inside = true;
        message = null;
        Draw();
    }

    private void PageControls()
    {
        int pages = (Rows + PageSize - 1) / PageSize;
        ui.Label($"{row / PageSize + 1} / {pages}", 838, 158, 72, 44, 20, Sage, MiddleCenter, true);
        foreach (int direction in new[] { -1, 1 })
        {
            int x = direction < 0 ? 784 : 916;
            ui.Tint(x, 162, 46, 36, Mint);
            ui.Label(direction < 0 ? "<" : ">", x, 162, 46, 36, 22, Sage, MiddleCenter, true);
            ui.Button(x, 162, 46, 36, () => ChangePage(direction));
        }
    }

    private void DrawStock()
    {
        bool seeds = page == Page.Seeds;
        if (Rows == 0)
        {
            ui.Icon(seeds ? Kind.Seed : Kind.Bag, 605, 248, 84);
            string title = seeds ? "No llevas semillas" :
                kitchen && kitchen.CarriedItem != null ? $"{kitchen.CarriedItem}   × 1" : "Tu mochila está vacía";
            ui.Label(title, 344, 347, 606, 48, 30, Berry, MiddleCenter, true);
            ui.Label(message ?? (seeds ? "Encuéntralas en el jeep o extráelas con los alicates." :
                "Aquí aparecerán tus cosechas, la leche y los platos que prepares."),
                344, 398, 606, 56, 21, Sage, MiddleCenter);
            return;
        }

        int start = row / PageSize * PageSize;
        for (int i = start; i < Mathf.Min(start + PageSize, Rows); i++)
        {
            int index = i, id = stock[i];
            int x = 328 + i % Columns * 129, y = 219 + (i - start) / Columns * 96;
            bool selected = row == i;
            int count = seeds ? bag.SeedCount(id) : bag.Quantity(id);
            string name = seeds ? bag.SeedName(id) : bag.ItemName(id);
            var sprite = seeds ? bag.SeedIcon(id) : bag.ItemIcon(id);
            ui.Tint(x, y, 122, 89, selected ? Blush : Cream);
            ui.Box(x + 29, y + 1, 64, 64, Color.white, sprite).preserveAspect = true;
            string amount = $"×{count}";
            int width = Mathf.Clamp(10 + amount.Length * 9, 32, 106);
            ui.Tint(x + 118 - width, y + 4, width, 23, selected ? Berry : Sage);
            ui.Label(amount, x + 118 - width, y + 4, width, 23, 17, Cream, MiddleCenter, true);
            ui.Label(name, x + 4, y + 57, 114, 30, 18, selected ? Berry : Ink, MiddleCenter, true);
            ui.Button(x, y, 122, 89, () =>
            {
                if (!seeds && inside && row == index) { Accept(); return; }
                inside = true;
                row = index;
                message = null;
                Draw();
            });
        }

        int item = stock[row];
        ui.Tint(328, 414, 638, 90, Mint);
        ui.Box(337, 423, 72, 72, Color.white, seeds ? bag.SeedIcon(item) : bag.ItemIcon(item)).preserveAspect = true;
        ui.Label(seeds ? bag.SeedName(item) : bag.ItemName(item), 420, 421, 394, 34, 24, Ink, MiddleLeft, true);
        string hint = seeds ? $"Crece en {SeedMenu.GrowthTime(item)}. Usa Enter en una parcela vacía." :
            bag.ItemDescription(item);
        ui.Label(message ?? hint, 420, 455, seeds ? 524 : 395, 42, 18, Sage, MiddleLeft);
        if (seeds || game.HasEnded) return;
        ui.Tint(824, 436, 126, 46, Cream);
        ui.Label(item == bag.MilkIndex ? "Beber" : "Comer", 824, 436, 126, 46, 22, Berry, MiddleCenter, true);
        ui.Button(824, 436, 126, 46, () => { inside = true; Accept(); });
    }

    private void Equipment()
    {
        if (Rows == 0)
        {
            ui.Label("No llevas equipo aquí.", 332, 290, 630, 75, 24, Ink, MiddleCenter);
            return;
        }
        for (int i = 0; i < Rows; i++)
        {
            int index = i, y = 212 + i * 44;
            if (i == row && inside) ui.Tint(328, y, 638, 42, Blush);
            else if (i % 2 == 0) ui.Tint(328, y, 638, 42, Cream);
            ui.Icon(GearIcons[i], 344, y + 5, 32);
            ui.Label(bag.EquipmentName(i), 388, y, 340, 42, 21, Ink, MiddleLeft, true);
            ui.Label(bag.IsEquipped(i) ? "Equipado" : "Sin equipar", 749, y, 193, 42, 19, Sage, MiddleRight, true);
            ui.Button(328, y, 638, 42, () =>
            {
                if (inside && row == index) { Accept(); return; }
                inside = true;
                row = index;
                message = null;
                Draw();
            });
        }
        string hint = inside ? bag.EquipmentDescription(row) : "Elige el equipo que quieres llevar.";
        ui.Tint(328, 439, 638, 60, Mint);
        ui.Label(message == null ? hint : $"{message}   ·   {hint}", 341, 439, 612, 60, 20, Sage, MiddleCenter, true);
    }

    private void FileActions()
    {
        string action = Titles[(int)page];
        string question = page switch
        {
            Page.Save => hasSave ? "¿Reemplazar la partida guardada?" : "¿Guardar tu progreso en este equipo?",
            Page.Load => hasSave ? "¿Cargar la partida y perder los cambios sin guardar?" : "Aún no tienes una partida guardada.",
            _ => "¿Salir del juego? Perderás los cambios sin guardar."
        };
        ui.Icon(Symbols[(int)page], 607, 228, 80);
        ui.Label(message ?? question, 344, 309, 604, 82, 23, Ink, MiddleCenter, true);
        if (page == Page.Load && !hasSave) return;
        if (!inside)
        {
            ui.Tint(506, 406, 282, 61, Mint);
            ui.Label(action + (page == Page.Exit ? " del juego" : " partida"), 506, 406, 282, 61, 22, Sage, MiddleCenter, true);
            ui.Button(506, 406, 282, 61, Accept);
            return;
        }
        for (int i = 0; i < 2; i++)
        {
            int choice = i, x = 400 + i * 255;
            ui.Tint(x, 406, 237, 61, row == i ? Blush : Cream);
            ui.Label(i == 0 ? "Cancelar" : action, x, 406, 237, 61, 22, Ink, MiddleCenter, row == i);
            ui.Button(x, 406, 237, 61, () => { row = choice; Accept(); });
        }
    }
}
