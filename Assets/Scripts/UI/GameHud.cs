using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
[DisallowMultipleComponent]
public sealed class GameHud : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private CookingSessionManager kitchen;
    private PlayerStats stats;
    private TimeManager clock;
    private Text calendar, finances, cooking, ending;
    private readonly Text[] labels = new Text[4];
    private readonly RectTransform[] bars = new RectTransform[4];
    private static readonly string[] Names = { "Salud", "Energía", "Cordura", "Frustración" };
    private static readonly Color Ink = new Color32(50, 43, 66, 255);
    private static readonly Color Cream = new Color32(255, 248, 229, 250);
    private RectTransform root;
    private Font font;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= SetupTestScene;
        SceneManager.sceneLoaded += SetupTestScene;
    }

    private static void SetupTestScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "MainTest")
            return;

        Canvas canvas = null;
        GameManager manager = null;
        CookingSessionManager session = null;
        foreach (var obj in scene.GetRootGameObjects())
        {
            canvas ??= obj.GetComponentInChildren<Canvas>();
            manager ??= obj.GetComponentInChildren<GameManager>();
            session ??= obj.GetComponentInChildren<CookingSessionManager>();
            foreach (var plot in obj.GetComponentsInChildren<FarmPlot>(true))
            {
                if (plot.GetComponentInChildren<FarmPlotView>(true) != null)
                    continue;
                var child = new GameObject("Cultivo");
                child.transform.SetParent(plot.transform, false);
                child.AddComponent<FarmPlotView>();
            }
        }
        if (canvas == null || manager == null || canvas.GetComponent<GameHud>() != null)
            return;
        if (session == null)
            session = manager.gameObject.AddComponent<CookingSessionManager>();
        var hud = canvas.gameObject.AddComponent<GameHud>();
        hud.game = manager;
        hud.kitchen = session;
    }

    private void Start()
    {
        if (game == null)
            game = FindFirstObjectByType<GameManager>();
        if (game == null)
        {
            enabled = false;
            return;
        }
        stats = game.Stats;
        clock = game.Clock;
        if (kitchen == null)
            kitchen = FindFirstObjectByType<CookingSessionManager>();
        Build();
        Bind();
    }

    private void OnEnable()
    {
        if (root != null)
            Bind();
    }

    private void Bind()
    {
        root.gameObject.SetActive(true);
        stats.OnHealthChanged += RefreshStats;
        stats.OnEnergyChanged += RefreshStats;
        stats.OnSanityChanged += RefreshStats;
        stats.OnFrustrationChanged += RefreshStats;
        stats.OnMoneyChanged += RefreshFinances;
        game.DebtChanged += RefreshFinances;
        game.GameEnded += ShowEnding;
        clock.HourChanged += RefreshCalendar;
        if (kitchen != null)
        {
            kitchen.OnPhaseChanged += ShowPhase;
            kitchen.OnDishCompleted += ShowScore;
            kitchen.OnBatchDiscarded += HideCooking;
            ShowPhase(kitchen.CurrentPhase);
        }
        RefreshStats(0);
        RefreshFinances(0);
        RefreshCalendar(clock.Hour);
        if (game.HasEnded)
            ShowEnding(game.EndingId);
    }

    private void OnDisable()
    {
        if (root == null)
            return;
        root.gameObject.SetActive(false);
        if (stats != null)
        {
            stats.OnHealthChanged -= RefreshStats;
            stats.OnEnergyChanged -= RefreshStats;
            stats.OnSanityChanged -= RefreshStats;
            stats.OnFrustrationChanged -= RefreshStats;
            stats.OnMoneyChanged -= RefreshFinances;
        }
        if (game != null)
        {
            game.DebtChanged -= RefreshFinances;
            game.GameEnded -= ShowEnding;
        }
        if (clock != null)
            clock.HourChanged -= RefreshCalendar;
        if (kitchen != null)
        {
            kitchen.OnPhaseChanged -= ShowPhase;
            kitchen.OnDishCompleted -= ShowScore;
            kitchen.OnBatchDiscarded -= HideCooking;
        }
    }

#if UNITY_EDITOR
    internal void ClearLoopResult()
    {
        CancelInvoke(nameof(HideCooking));
        HideCooking();
    }

    internal Text CreateLoopHint()
    {
        var panel = Panel("Prueba de tomate", new Vector2(.5f, 1), new Vector2(0, -36), new Vector2(520, 98));
        panel.SetAsFirstSibling();
        return Label(panel, "Paso", 4, 90, 27);
    }
#endif

    private void RefreshCalendar(int hour)
    {
        calendar.text = $"{clock.CurrentMonth}   ·   Día {clock.Day}   ·   Meta {ChapterData.TargetFor(clock.CurrentMonth)} pts";
    }

    private void RefreshFinances(int _) =>
        finances.text = $"Monedas  {stats.Money}     ·     Deuda  {game.Debt}";

    private void RefreshStats(int _)
    {
        SetBar(0, stats.Health);
        SetBar(1, stats.Energy);
        SetBar(2, stats.Sanity);
        SetBar(3, stats.Frustration);
    }

    private void SetBar(int index, int value)
    {
        labels[index].text = $"{Names[index]}   {value}";
        bars[index].anchorMax = new Vector2(value / 100f, 1);
    }

    private void ShowPhase(CookingSessionManager.Phase phase)
    {
        if (phase == CookingSessionManager.Phase.Inactiva)
        {
            HideCooking();
            return;
        }
        ShowCooking($"{kitchen.Recipe.RecipeName}\n{phase}   ·   {(int)phase}/3");
    }

    private void ShowCooking(string message)
    {
        CancelInvoke(nameof(HideCooking));
        cooking.text = message;
        cooking.transform.parent.gameObject.SetActive(true);
    }

    private void HideCooking() => cooking.transform.parent.gameObject.SetActive(false);

    private void ShowScore(RecipeData recipe, float score)
    {
        ShowCooking($"{recipe.RecipeName}\nSatisfacción   {score:0.#} pts");
        Invoke(nameof(HideCooking), 3f);
    }

    private void ShowEnding(string id)
    {
        ending.text = id == "Puro" ? "Final Puro" : $"Final de {id}";
        ending.text += $"\n<size=28>{clock.CurrentMonth}   ·   Día {clock.Day}   ·   Deuda {game.Debt}</size>";
        ending.transform.parent.gameObject.SetActive(true);
    }

    private void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        root = Stretch(transform, "Filomena HUD");
        var card = Panel("Estado", new Vector2(0, 1), new Vector2(24, -24), new Vector2(420, 280));
        calendar = Label(card, "Capítulo", 12, 38, 25);
        finances = Label(card, "Economía", 50, 35, 24);
        Color[] colors = { new Color32(235, 130, 139, 255), new Color32(237, 183, 76, 255),
            new Color32(93, 186, 157, 255), new Color32(173, 139, 219, 255) };
        for (int i = 0; i < 4; i++)
        {
            int top = 90 + i * 44;
            labels[i] = Label(card, Names[i], top - 3, 32, 22);
            labels[i].fontStyle = FontStyle.Bold;
            var track = Strip(card, "Fondo", top + 29, 8);
            track.gameObject.AddComponent<Image>().color = new Color32(228, 219, 207, 255);
            bars[i] = Stretch(track, "Valor");
            bars[i].gameObject.AddComponent<Image>().color = colors[i];
        }
        var panel = Panel("Cocina", new Vector2(.5f, 0), new Vector2(0, 35), new Vector2(560, 120));
        cooking = Label(panel, "Preparación", 5, 110, 26);
        HideCooking();
        var cover = Stretch(root, "Desenlace");
        cover.gameObject.AddComponent<Image>().color = Ink;
        ending = MakeText(Stretch(cover, "Final"), 54);
        ending.color = Cream;
        cover.gameObject.SetActive(false);
    }

    private static RectTransform Stretch(Transform parent, string title)
    {
        var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private RectTransform Panel(string title, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = Stretch(root, title);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.gameObject.AddComponent<Image>().color = Cream;
        return rect;
    }

    private static RectTransform Strip(Transform parent, string title, int top, int height)
    {
        var rect = Stretch(parent, title);
        rect.anchorMin = Vector2.up;
        rect.offsetMin = new Vector2(22, -top - height);
        rect.offsetMax = new Vector2(-22, -top);
        return rect;
    }

    private Text Label(Transform parent, string title, int top, int height, int size) =>
        MakeText(Strip(parent, title, top, height), size);

    private Text MakeText(RectTransform rect, int size)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = Ink;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }
}
