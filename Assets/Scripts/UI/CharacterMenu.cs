using UnityEngine;
using UnityEngine.InputSystem;
using static MenuCanvas;
using Kind = MenuIcons.Kind;
using static UnityEngine.TextAnchor;

[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class CharacterMenu : MonoBehaviour
{
    private enum Page { Status, Items, Gear, Seeds, Calendar, Save, Load, Exit }
    private static readonly string[] Titles =
        { "Estado", "Ítems", "Equipamiento", "Semillas", "Calendario", "Guardar", "Cargar", "Salir" };
    private static readonly Kind[] Symbols =
        { Kind.Heart, Kind.Bag, Kind.Hat, Kind.Seed, Kind.Calendar, Kind.Save, Kind.Load, Kind.Exit };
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
    private float previousSpeed;
    private string message, lastPrompt;
    private int Rows => page == Page.Items ? bag.ItemCount :
        page == Page.Gear ? bag.EquipmentCount : 0;
    // La manzana se muestra junto a los cultivos sin cambiar el orden de los platos.
    private int ProduceRows => bag.Kitchen.IngredientCount + 1;
    private int FoodIndex(int line) => line == ProduceRows - 1 ? bag.AppleIndex :
        line >= ProduceRows ? line - 1 : line;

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
            if (inside && page == Page.Items)
            {
                int split = ProduceRows;
                if (right && row < split || left && row >= split)
                {
                    row = right ? Mathf.Min(row + split, Rows - 1) : row - split;
                    message = null;
                    Draw();
                    return;
                }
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
        if (active || lastPrompt == bag.Prompt) return;
        lastPrompt = bag.Prompt;
        ui.Begin(false);
        ui.Tint(854, 538, 146, 46, Cream);
        ui.Icon(Kind.Flower, 863, 545, 32);
        ui.Label("X   Menú", 900, 538, 90, 46, 20, Ink, MiddleCenter, true);
        ui.Button(854, 538, 146, 46, Open);
        if (!string.IsNullOrEmpty(lastPrompt))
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
        else if (page == Page.Items) message = bag.UseItem(FoodIndex(row));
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
        ui.Begin(true);
        ui.Card(0, 0, 278, 440);
        ui.Label("Menú", 65, 19, 148, 52, 30, Berry, MiddleCenter, true);
        ui.Bouquet(12, 14);
        ui.Bouquet(194, 14);
        for (int i = 0; i < Titles.Length; i++)
        {
            int y = 72 + 44 * i;
            var next = (Page)i;
            if (page == next) ui.Tint(18, y, 242, 43, inside ? Mint : Blush);
            ui.Icon(Symbols[i], 32, y + 5, 32);
            ui.Label(Titles[i], 76, y, 174, 43, 22, page == next ? Berry : Ink,
                MiddleLeft, page == next);
            ui.Button(18, y, 242, 43, () => Select(next));
        }

        ui.Card(0, 450, 278, 80);
        ui.Icon(Kind.Coin, 24, 458, 32);
        ui.Label($"{game.Money} monedas", 62, 458, 192, 32, 20, Ink, MiddleRight, true);
        ui.Icon(Kind.Wood, 24, 490, 32);
        ui.Label($"Madera × {bag.Wood}", 62, 490, 192, 32, 20, Ink, MiddleRight, true);
        ui.Card(294, 0, 706, 530);
        ui.Banner(game.Clock);
        ui.Label(Titles[(int)page], 332, 158, 320, 44, 28, Berry, MiddleLeft, true);
        ui.Label($"Capítulo {game.CurrentChapter} de {(int)TimeManager.Month.Noviembre}",
            658, 158, 304, 44, 20, Sage, MiddleRight, true);
        ui.Box(332, 204, 630, 3, Rgb(0xEBCBB6));

        switch (page)
        {
            case Page.Status: Status(); break;
            case Page.Calendar: Calendar(); break;
            case Page.Seeds: SeedStock(); break;
            case Page.Items:
            case Page.Gear: Inventory(); break;
            default: FileActions(); break;
        }
        string command = !inside ? "Elegir" : page switch
        {
            Page.Items => FoodIndex(row) == bag.MilkIndex ? "Beber" : "Comer",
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
        Meter(0, Kind.Heart, "Salud", stats.Health, 0xEF8194);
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
            ui.Label($"Cap. {i+1}", x, y + 7, 154, 30, 17, today ? Berry : Ink, MiddleCenter);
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
        ui.Label($"Meta del capítulo    ·    {ChapterData.TargetFor(clock.CurrentMonth)} puntos",
            332, 457, 630, 43, 21, Sage, MiddleCenter, true);
    }

    private void SeedStock()
    {
        if (bag.ItemCount == 0)
        {
            ui.Label("Aquí no hay semillas.", 332, 290, 630, 75, 24, Ink, MiddleCenter);
            return;
        }
        ui.Label("Cultivo", 382, 210, 215, 30, 19, Sage, MiddleLeft, true);
        ui.Label("Mochila", 610, 210, 132, 30, 19, Sage, MiddleCenter, true);
        ui.Label("Crecimiento", 755, 210, 188, 30, 19, Sage, MiddleRight, true);
        for (int kind = 0; kind < PlayerInventory.SeedKinds; kind++)
        {
            int y = 241 + kind * 34;
            if (kind % 2 == 0) ui.Tint(328, y, 638, 33, Cream);
            ui.Box(339, y, 32, 32, Color.white, bag.SeedIcon(kind));
            ui.Label(bag.SeedName(kind), 382, y, 215, 33, 19, Ink, MiddleLeft, true);
            int count = bag.SeedCount(kind);
            ui.Label($"× {count}", 610, y, 132, 33, 19, count > 0 ? Sage : Berry, MiddleCenter, true);
            ui.Label(SeedMenu.GrowthTime(kind), 755, y, 188, 33, 19, Sage, MiddleRight);
        }
        ui.Tint(328, 450, 638, 54, Mint);
        ui.Label($"Enter en una parcela vacía para sembrar. El jeep vende semillas a {PlayerInventory.SeedPrice} monedas.",
            341, 450, 612, 54, 18, Sage, MiddleCenter, true);
    }

    private void Inventory()
    {
        bool gear = page == Page.Gear;
        if (Rows == 0)
        {
            string empty = gear ? "No llevas equipo aquí." :
                kitchen && kitchen.CarriedItem != null ? $"{kitchen.CarriedItem}   × 1" : "Tu mochila está vacía.";
            ui.Label(empty, 332, 290, 630, 75, 24, Ink, MiddleCenter);
            return;
        }
        int split = ProduceRows;
        if (!gear)
        {
            ui.Label("Cultivos y fruta", 339, 210, 292, 30, 19, Sage, MiddleLeft, true);
            ui.Label("Platos y leche", 662, 210, 292, 30, 19, Sage, MiddleLeft, true);
            ui.Box(646, 215, 2, 209, Rgb(0xEBCBB6));
        }
        for (int i = 0; i < Rows; i++)
        {
            int index = i;
            bool right = !gear && i >= split;
            int x = right ? 652 : 328;
            int line = right ? i - split : i;
            int y = gear ? 212 + i * 44 : 241 + line * 32;
            int h = gear ? 42 : 31, w = gear ? 638 : 314;
            if (i == row && inside) ui.Tint(x, y, w, h, Blush);
            else if (line % 2 == 0) ui.Tint(x, y, w, h, Cream);
            if (gear)
            {
                ui.Icon(GearIcons[i], 344, y + 5, 32);
                ui.Label(bag.EquipmentName(i), 388, y, 340, h, 21, Ink, MiddleLeft, true);
                ui.Label(bag.IsEquipped(i) ? "Equipado" : "Sin equipar", 749, y, 193, h, 19, Sage, MiddleRight, true);
            }
            else
            {
                int item = FoodIndex(i);
                ui.Box(x + 5, y, 32, 32, Color.white, bag.ItemIcon(item));
                ui.Label(bag.ItemName(item), x + 41, y, 169, h, 19, Ink, MiddleLeft, i == row && inside);
                ui.Label($"× {bag.Quantity(item)}", x + 212, y, 94, h, 18, Sage, MiddleRight, true);
            }
            ui.Button(x, y, w, h, () =>
            {
                if (inside && row == index) { Accept(); return; }
                inside = true;
                row = index;
                message = null;
                Draw();
            });
        }
        string hint = gear ? (inside ? bag.EquipmentDescription(row) : "Elige el equipo que quieres llevar.") :
            inside ? bag.ItemDescription(FoodIndex(row)) : "Elige algo para comer o beber.";
        ui.Tint(328, 439, 638, 60, Mint);
        string details = gear && message != null ? $"{message}   ·   {hint}" : message ?? hint;
        ui.Label(details, 341, 439, 612, 60, 20, Sage, MiddleCenter, true);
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
