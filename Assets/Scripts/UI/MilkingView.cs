using UnityEngine;
using UnityEngine.InputSystem;
using static MenuCanvas;
using static UnityEngine.TextAnchor;
using Phase = MilkingSession.Phase;
using Result = MilkingSession.Result;

[DisallowMultipleComponent]
public sealed class MilkingView : InteractionMenu
{
    private static readonly Color Honey = Rgb(0xFFE598), Gold = Rgb(0xB96B32);
    private MilkingSession session;
    private VisualCatalog art;
    private AudioSource sounds;
    private int selected;
    private int? clicked;
    private RectTransform marker, gauge, feedback;

    internal void Open(Berta cow)
    {
        if (!TryOpen()) return;
        ui.AlignTopCorner(16, 512, right: Camera.main.WorldToViewportPoint(cow.transform.position).x < .5f);
        art = VisualCatalog.LoadDefault();
        sounds = gameObject.AddComponent<AudioSource>();
        sounds.playOnAwake = false;
        session = new MilkingSession(Time.unscaledTimeAsDouble);
        selected = 1;
        Draw();
    }

    protected override void OnClosed()
    {
        session = null;
        if (sounds)
        {
            sounds.Stop();
            Destroy(sounds);
        }
    }

    private static int? NumberPressed()
    {
        var keys = Keyboard.current;
        if (keys == null) return null;
        if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) return 0;
        if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) return 1;
        if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) return 2;
        return null;
    }

    protected override void HandleInput(Vector2Int step, Pointer pointer)
    {
        clicked = null;
        if (pointer?.press.wasPressedThisFrame == true) ui.Click(pointer.position.ReadValue());
        if (!IsOpen) return;
        if (session.State == Phase.Ended)
        {
            if (interact.WasPressedThisFrame()) Close();
            return;
        }

        double now = Time.unscaledTimeAsDouble;
        bool moved = step.x != 0 && session.State != Phase.Resolved;
        if (moved) selected = (selected + step.x + MilkingSession.UdderCount) % MilkingSession.UdderCount;
        int? choice = clicked ?? NumberPressed();
        if (interact.WasPressedThisFrame()) choice ??= selected;
        int active = session.ActiveUdder;
        if (session.Step(now, choice))
        {
            if (session.State == Phase.Resolved)
            {
                selected = session.LastResult == Result.Timeout ? active : choice.Value;
                bool success = session.LastResult == Result.Milked;
                if (success) bag.AddMilk();
                var clip = Resources.Load<AudioClip>(success ? "BertaMilk" : "BertaMiss");
                if (clip) sounds.PlayOneShot(clip, .45f);
            }
            Draw();
        }
        else if (moved) Draw();
        Animate(now);
    }

    private void Animate(double now)
    {
        float remaining = (float)(session.Deadline - now);
        if (session.State == Phase.ActiveWindow)
        {
            float portion = remaining / (float)MilkingSession.WindowSeconds;
            gauge.sizeDelta = new Vector2(Mathf.Round(116 * portion), 5);
            marker.anchoredPosition = new Vector2(Left(session.ActiveUdder) + 50,
                -113 + Mathf.Round(3 * Mathf.Sin(remaining * 10)));
        }
        else if (session.State == Phase.Resolved)
        {
            float t = 1 - remaining / (float)MilkingSession.FeedbackSeconds;
            float wobble = session.LastResult == Result.Milked ? 0 : 6 * Mathf.Sin(27 * t) * (1 - t);
            feedback.anchoredPosition = new Vector2(Left(selected) + 32 + Mathf.Round(wobble),
                -148 - Mathf.Round(7 * Mathf.Sin(t * Mathf.PI)));
        }
    }

    private static int Left(int i) => 23 + 159 * i;

    private void Draw()
    {
        // El panel deja a la vista la campiña y a los personajes.
        ui.Begin(false);
        ui.Tint(2, 6, 512, 349, new Color32(61, 36, 54, 76));
        ui.Card(0, 0, 512, 349);
        ui.Box(23, 6, 64, 64, Color.white, art.BertaFrame(0));
        ui.Label("Ordeño de Berta", 99, 16, 270, 47, 29, Berry, MiddleLeft, true);
        ui.Tint(372, 21, 116, 38, Lilac);
        ui.Label("Esc   Salir", 372, 21, 116, 38, 18, Ink, MiddleCenter, true);
        ui.Button(372, 21, 116, 38, Close);

        ui.Tint(23, 72, 466, 42, Cream);
        ui.Box(34, 77, 25, 33, Color.white, bag.MilkIcon);
        ui.Label($"Leche  {session.Milk}", 66, 72, 104, 42, 19, Sage, MiddleLeft, true);
        ui.Label($"Intentos  {session.Attempts}/{MilkingSession.AttemptLimit}",
            164, 72, 166, 42, 19, Ink, MiddleCenter, true);
        ui.Label($"Errores  {session.Errors}/{MilkingSession.ErrorLimit}",
            331, 72, 152, 42, 19, Berry, MiddleCenter, true);

        if (session.State == Phase.Ended) DrawSummary();
        else
        {
            for (int i = 0; i < MilkingSession.UdderCount; i++) DrawUdder(i);
            string hint = session.LastResult switch
            {
                Result.Milked => "¡Leche +1 en la mochila!",
                Result.Early => "Muy pronto. Espera la señal.",
                Result.Wrong => "Esa ubre no tenía leche.",
                Result.Timeout => "Se acabó el tiempo.",
                _ => session.State == Phase.ActiveWindow ? "¡Ahora! Pulsa el número marcado." :
                    "Cuando veas «!», pulsa 1, 2 o 3."
            };
            bool error = session.State == Phase.Resolved && session.LastResult != Result.Milked;
            ui.Tint(23, 284, 466, 42, error ? Blush : Mint);
            ui.Label(hint, 31, 284, 450, 42, 20, error ? Berry : Sage, MiddleCenter, true);
        }
        ui.End();
    }

    private void DrawUdder(int index)
    {
        int x = Left(index);
        bool focus = selected == index;
        bool ready = session.ActiveUdder == index;
        bool resolved = focus && session.State == Phase.Resolved;
        Color face = ready ? Honey : resolved ? (session.LastResult == Result.Milked ? Mint : Blush) :
            focus ? Lilac : Rgb(0xFBE7DA);
        ui.Tint(x, 133, 148, 139, face);
        var icon = ui.Box(x + 32, 148, 84, 84, Color.white, art.Udder(index));
        ui.Tint(x + 51, 233, 46, 33, focus ? Ink : ready ? Gold : Cream);
        ui.Label((index + 1).ToString(), x + 51, 233, 46, 33, 21,
            ready || focus ? Color.white : Ink, MiddleCenter, true);
        if (ready)
        {
            marker = ui.Box(x + 50, 113, 48, 48, Color.white, art.MilkReady).rectTransform;
            gauge = ui.Box(x + 16, 226, 116, 5, Gold).rectTransform;
        }
        if (resolved)
        {
            feedback = icon.rectTransform;
            if (session.LastResult == Result.Milked)
                ui.Icon(MenuIcons.Kind.Heart, x + 104, 134, 32);
        }
        ui.Button(x, 117, 148, 155, () => clicked = index);
    }

    private void DrawSummary()
    {
        ui.Label(session.Failed ? $"Fin del ordeño por {session.Errors} errores" : "¡Ordeño completo!",
            23, 128, 466, 46, 26, session.Failed ? Berry : Sage, MiddleCenter, true);
        ui.Box(71, 180, 53, 70, Color.white, bag.MilkIcon);
        ui.Label($"Leche ganada   +{session.Milk}", 143, 175, 320, 44, 24, Ink, MiddleLeft, true);
        ui.Label($"En la mochila   {bag.MilkCount}", 143, 218, 320, 34, 20, Sage);
        ui.Tint(78, 270, 356, 53, Mint);
        ui.Label("Enter   Volver a la granja", 78, 270, 356, 53, 21, Sage, MiddleCenter, true);
        ui.Button(78, 270, 356, 53, Close);
    }
}
