#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only vertical slice. Enter advances the test plot, never the global clock.
internal sealed class PlotPreview : MonoBehaviour
{
    private CropData tomato;
    private RecipeData soup;
    private FarmPlot plot;
    private CookingSessionManager kitchen;
    private GameHud hud;
    private SpriteRenderer food;
    private Sprite fruit, bowl;
    private Text hint;
    private CropQuality quality;
    private int step;
    private float readyAt;

    [MenuItem("Filomena/Probar parcela en MainTest", true)]
    private static bool Available() => Application.isPlaying &&
        SceneManager.GetActiveScene().name == "MainTest" && FindFirstObjectByType<PlotPreview>() == null;

    [MenuItem("Filomena/Probar parcela en MainTest")]
    private static void Preview()
    {
        if (Available())
            new GameObject("Ciclo de tomate").AddComponent<PlotPreview>();
    }

    private void Start()
    {
        kitchen = FindFirstObjectByType<CookingSessionManager>();
        hud = FindFirstObjectByType<GameHud>();
        if (hud == null || kitchen == null || kitchen.IsActive)
        {
            Destroy(gameObject);
            return;
        }
        hint = hud.CreateLoopHint();
        tomato = ScriptableObject.CreateInstance<CropData>();
        var crop = new SerializedObject(tomato);
        crop.FindProperty("cropName").stringValue = "Tomate";
        crop.FindProperty("group").intValue = (int)CropGroup.HortalizasBulbos;
        crop.FindProperty("growthDays").intValue = 2;
        crop.ApplyModifiedPropertiesWithoutUndo();

        soup = ScriptableObject.CreateInstance<RecipeData>();
        var data = new SerializedObject(soup);
        data.FindProperty("recipeName").stringValue = "Sopa de tomate";
        data.FindProperty("basePoints").intValue = 25;
        var ingredients = data.FindProperty("requiredIngredients");
        ingredients.arraySize = 1;
        ingredients.GetArrayElementAtIndex(0).objectReferenceValue = tomato;
        data.ApplyModifiedPropertiesWithoutUndo();

        plot = gameObject.AddComponent<FarmPlot>();
        plot.enabled = false;
        var child = new GameObject("Cultivo");
        child.transform.SetParent(transform, false);
        child.AddComponent<SpriteRenderer>().sortingOrder = 10;
        child.AddComponent<FarmPlotView>();
        food = gameObject.AddComponent<SpriteRenderer>();
        food.sortingOrder = 12;
        fruit = PlotSprites.DrawCrop(VisualCatalog.Stage.Maduro, false, CropQuality.Normal, false);
        bowl = MakeSoup();
        kitchen.OnDishCompleted += Finish;
        kitchen.OnBatchDiscarded += Restart;
        Restart();
    }

    private void Restart()
    {
        hud.ClearLoopResult();
        food.sprite = null;
        step = 0;
        Prompt("Tomate", "Sembrar");
    }

    private void Prompt(string state, string action)
    {
        hint.text = state + "\n<b>Enter  ·  " + action + "</b>";
        readyAt = Time.time + .28f;
    }

    private void Update()
    {
        var camera = Camera.main;
        if (camera == null || hint == null) return;
        // Keep each source pixel an integer number of screen pixels.
        float height = camera.pixelHeight;
        int zoom = Mathf.Max(1, Mathf.RoundToInt(height / 56f));
        transform.localScale = Vector3.one * (16f * zoom * 2 * camera.orthographicSize / Mathf.Max(1, height));
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.enterKey.wasPressedThisFrame)
            Advance();
    }

    public void Advance()
    {
        if (Time.time < readyAt || kitchen.IsPaused) return;
        switch (step)
        {
            case 0:
                if (!plot.TryPlant(tomato)) return;
                Prompt("Semilla", "Regar");
                break;
            case 1:
            case 3:
                if (!plot.TryWater()) return;
                Prompt("Tierra húmeda", "Simular un día");
                break;
            case 2:
            case 4:
                plot.AdvanceDay();
                if (plot.CanHarvest) Prompt("Tomate maduro", "Cosechar");
                else Prompt("Brote", "Regar");
                break;
            case 5:
                if (!plot.TryHarvest(out var harvested, out quality) || harvested != soup.RequiredIngredients[0]) return;
                Prompt("Tomate cosechado", "Cocinar");
                Invoke(nameof(ShowFruit), .25f);
                break;
            case 6:
                if (!kitchen.TryStart(soup, quality)) return;
                Prompt("Preparación", "Cortar");
                break;
            case 7:
            case 8:
                if (!kitchen.TryResolvePhase(true)) return;
                if (step == 8) food.sprite = bowl;
                Prompt("Preparación", step == 7 ? "Cocer" : "Emplatar");
                break;
            case 9:
                // Finish runs synchronously and owns the result prompt.
                kitchen.TryResolvePhase(true);
                return;
            case 10:
                Restart();
                return;
        }
        step++;
    }

    private void ShowFruit() => food.sprite = fruit;

    private void Finish(RecipeData dish, float score)
    {
        if (dish != soup) return;
        step = 10;
        food.sprite = bowl;
        Prompt($"Sopa de tomate  ·  {score:0.#} pts", "Repetir");
    }

    private static Sprite MakeSoup()
    {
        var pixels = new Color32[16 * 18];
        string[] rows = {
            ".....w....w.....", "....w....w......", ".....w....w.....",
            "...##########...", ".##wwwwwwwwww##.", "#wrryrrggrrryrw#",
            "#wrrrrrgyrrrrrw#", ".#wwwwwwwwwwww#.", "..#bbbbbbbbbb#..",
            "...#bbbbbbbb#...", "....#wwwwww#....", ".....######....."
        };
        Color32[] palette = { new(50,43,66,255), new(255,248,229,255), new(229,72,56,255),
            new(247,184,78,255), new(94,175,92,255), new(96,191,187,255) };
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < rows[y].Length; x++)
        {
            int index = "#wrygb".IndexOf(rows[y][x]);
            if (index >= 0) pixels[(14-y)*16+x] = palette[index];
        }
        return PlotSprites.Create(pixels);
    }

    private void OnDestroy()
    {
        if (kitchen != null)
        {
            kitchen.OnDishCompleted -= Finish;
            kitchen.OnBatchDiscarded -= Restart;
        }
        if (hint != null) Destroy(hint.transform.parent.gameObject);
        foreach (var sprite in new[] { fruit, bowl })
            if (sprite != null) { Destroy(sprite.texture); Destroy(sprite); }
        if (tomato != null) Destroy(tomato);
        if (soup != null) Destroy(soup);
    }
}
#endif
