using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static MenuCanvas;
using static UnityEngine.TextAnchor;
using Phase = SeedExtractionSession.Phase;

[DisallowMultipleComponent]
public sealed class SeedExtractionView : InteractionMenu
{
    private const int TrackLeft = 242, TrackWidth = 516, MeterWidth = 234;
    private static readonly Color Green = Rgb(0x8ED29D), Honey = Rgb(0xFFCB75);
    private readonly int[] fruits = new int[4];
    private int count, selected, savedTenths, graceTenths;
    private SeedExtractionSession session;
    private InputAction hold;
    private double lastTime;
    private RectTransform band, bandFill, marker, markerFill, pliers;
    private Image progress, grace;
    private Text progressTime, graceTime;
    private int Item => fruits[selected];

    internal bool Open()
    {
        if (IsOpen) return false;
        var inventory = GetComponent<PlayerInventory>();
        if (!inventory.PliersEquipped) return false;
        count = 0;
        // Manzana, fresa, tomate y berenjena en el orden de preferencia del menú.
        foreach (int item in new[] { inventory.AppleIndex, 4, 0, 2 })
            if (inventory.CanExtract(item)) fruits[count++] = item;
        if (count == 0 || !TryOpen()) return false;
        selected = 0;
        if (count == 1) StartRound(0);
        else DrawChoices();
        return true;
    }

    protected override void OnClosed()
    {
        session?.Abort();
        session = null;
    }

    private void StartRound(int index)
    {
        selected = index;
        if (!bag.CanExtract(Item))
        {
            Close();
            return;
        }
        hold = InputSystem.actions["Player/ExtractHold"];
        session = new SeedExtractionSession(bag.Anxiety);
        lastTime = Time.unscaledTimeAsDouble;
        DrawTrack();
    }

    protected override void HandleInput(Vector2Int step, Pointer pointer)
    {
        bool click = pointer?.press.wasPressedThisFrame == true;
        if (session == null)
        {
            if (click) ui.Click(pointer.position.ReadValue());
            else if (interact.WasPressedThisFrame()) StartRound(selected);
            else if (step.x != 0)
            {
                selected = (selected + step.x + count) % count;
                DrawChoices();
            }
            return;
        }

        if (click) ui.Click(pointer.position.ReadValue());
        if (!IsOpen) return;
        if (session.State != Phase.Playing)
        {
            if (interact.WasPressedThisFrame()) Close();
            return;
        }
        double now = Time.unscaledTimeAsDouble;
        bool resolved = session.Step(now - lastTime, hold.IsPressed());
        lastTime = now;
        if (resolved) DrawSummary(bag.Extract(Item, session.State == Phase.Success));
        else Animate();
    }

    private void Header()
    {
        ui.Begin(true);
        ui.Card(190, 121, 620, 342);
        ui.Box(216, 133, 52, 52, Color.white, bag.ItemIcon(Item)).preserveAspect = true;
        ui.Label("Extraer semillas", 281, 137, 244, 46, 28, Berry, MiddleLeft, true);
        if (session != null)
        {
            ui.Tint(532, 141, 134, 38, Blush);
            ui.Label($"Ansiedad ×{session.Multiplier}", 532, 141, 134, 38, 18, Berry, MiddleCenter, true);
        }
        ui.Tint(678, 141, 108, 38, Lilac);
        ui.Label("Esc  Salir", 678, 141, 108, 38, 18, Ink, MiddleCenter, true);
        ui.Button(678, 141, 108, 38, Close);
    }

    private void DrawChoices()
    {
        Header();
        ui.Label("Elige una fruta para extraer dos semillas.", 216, 191, 568, 36, 21, Ink, MiddleCenter);
        for (int i = 0; i < count; i++)
        {
            int index = i, item = fruits[i], x = 500 - count * 72 + 144 * i + 5;
            bool focus = i == selected;
            ui.Tint(x, 241, 134, 134, focus ? Mint : Cream);
            ui.Box(x + 35, 248, 64, 64, Color.white, bag.ItemIcon(item)).preserveAspect = true;
            ui.Label(bag.ItemName(item), x + 3, 313, 128, 30, 20, focus ? Sage : Ink, MiddleCenter, true);
            ui.Label($"×{bag.Quantity(item)}", x, 341, 134, 27, 18, Ink, MiddleCenter);
            ui.Button(x, 241, 134, 134, () => StartRound(index));
        }
        ui.Label("←  →    Elegir          Enter   Empezar", 216, 389, 568, 48, 20, Sage, MiddleCenter, true);
        ui.End();
    }

    private void DrawTrack()
    {
        Header();
        ui.Label("Mantén la punta de los alicates en la franja verde.", 216, 188, 568, 35, 21, Ink, MiddleCenter);
        ui.Box(TrackLeft - 4, 264, TrackWidth + 8, 46, Ink);
        ui.Box(TrackLeft, 268, TrackWidth, 38, Rgb(0xF0BEB0));
        int width = Mathf.RoundToInt(TrackWidth * (float)SeedExtractionSession.BandWidth);
        band = ui.Box(0, 260, width + 6, 54, Sage).rectTransform;
        bandFill = ui.Box(0, 264, width, 46, Green).rectTransform;
        for (int i = 1; i < 20; i++)
            ui.Box(TrackLeft + Mathf.Round(i * TrackWidth / 20f), 296, 2, 8, new Color32(72, 43, 62, 92));
        marker = ui.Box(0, 262, 10, 50, Ink).rectTransform;
        markerFill = ui.Box(0, 265, 4, 44, Color.white).rectTransform;
        pliers = ui.Icon(MenuIcons.Kind.Pliers, 0, 267, 48).rectTransform;
        pliers.localScale = new Vector3(1, -1, 1);
        progress = Meter(234, "En verde", out progressTime);
        grace = Meter(526, "Margen", out graceTime);
        ui.Tint(216, 393, 568, 46, Cream);
        string controls = Gamepad.current != null ? "Espacio, clic o botón sur" : "Espacio o clic";
        ui.Label($"Mantén {controls}   →           Suelta   ←", 222, 393, 556, 46, 20, Ink, MiddleCenter, true);
        ui.End();
        savedTenths = graceTenths = -1;
        Animate();
    }

    private Image Meter(int x, string title, out Text timer)
    {
        ui.Label(title, x, 323, 110, 34, 19, Ink, MiddleLeft, true);
        timer = ui.Label("", x + 110, 323, 130, 34, 19, Sage, MiddleRight, true);
        ui.Box(x, 361, MeterWidth + 6, 17, Ink);
        ui.Box(x + 3, 364, MeterWidth, 11, Rgb(0xEBD9C5));
        return ui.Box(x + 3, 364, MeterWidth, 11, Green);
    }

    private void Animate()
    {
        float left = TrackLeft + Mathf.Round(TrackWidth * (float)(session.BandCenter - SeedExtractionSession.BandWidth * .5));
        float cursor = TrackLeft + Mathf.Round(TrackWidth * (float)session.Indicator);
        band.anchoredPosition = new Vector2(left - 3, -260);
        bandFill.anchoredPosition = new Vector2(left, -264);
        marker.anchoredPosition = new Vector2(cursor - 5, -262);
        markerFill.anchoredPosition = new Vector2(cursor - 2, -265);
        pliers.anchoredPosition = new Vector2(cursor - 24, -267);

        double remaining = SeedExtractionSession.GraceSeconds - session.OutsideSeconds;
        progress.rectTransform.sizeDelta = new Vector2(
            Mathf.Round(MeterWidth * (float)(session.InsideSeconds / SeedExtractionSession.GoalSeconds)), 11);
        grace.rectTransform.sizeDelta = new Vector2(
            Mathf.Round(MeterWidth * (float)(remaining / SeedExtractionSession.GraceSeconds)), 11);
        grace.color = session.OutsideSeconds > 0 ? Blush : Honey;
        graceTime.color = session.OutsideSeconds > 0 ? Berry : Ink;
        SetTime(progressTime, ref savedTenths, (int)(session.InsideSeconds * 10), SeedExtractionSession.GoalSeconds);
        SetTime(graceTime, ref graceTenths, (int)System.Math.Ceiling(remaining * 10), SeedExtractionSession.GraceSeconds);
    }

    private static void SetTime(Text label, ref int previous, int tenths, double limit)
    {
        if (tenths == previous) return;
        previous = tenths;
        label.text = $"{tenths / 10},{tenths % 10} / {limit} s";
    }

    private void DrawSummary(bool applied)
    {
        Header();
        bool won = applied && session.State == Phase.Success;
        string title = !applied ? "Extracción cancelada" : won ? "¡Semillas extraídas!" : "Se perdió la fruta";
        string detail = !applied ? "La mochila no ha cambiado." :
            $"{bag.ItemName(Item)} -1     ·     " + (won ? "Semillas +2" : "3 s seguidos fuera de la franja");
        ui.Tint(219, 213, 562, 126, won ? Mint : Blush);
        ui.Label(title, 230, 230, 540, 48, 28, won ? Sage : Berry, MiddleCenter, true);
        ui.Label(detail, 230, 278, 540, 41, 20, Ink, MiddleCenter);
        ui.Tint(308, 369, 384, 60, Lilac);
        ui.Label("Enter   Volver a la granja", 308, 369, 384, 60, 21, Ink, MiddleCenter, true);
        ui.Button(308, 369, 384, 60, Close);
        ui.End();
    }
}
