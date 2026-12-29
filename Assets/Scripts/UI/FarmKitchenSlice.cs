using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Scene-only presenter. The plot, kitchen and managers own all gameplay rules.
public sealed class FarmKitchenSlice : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private FarmPlot plot;
    [SerializeField] private PlayerController2D player;
    [SerializeField] private CookingSessionManager kitchen;
    [SerializeField] private Transform counter;
    [SerializeField] private RecipeData recipe;
    [SerializeField] private Text date, money, frustration, suspicion, prompt;
    [SerializeField] private Volume effects;
    private Vignette ring;
    private ChromaticAberration aberration;
    private CropData ingredient;
    private CropQuality quality;
    private string result;
    private float resultUntil;
    private int lastMinute = -1;
    private PlayerStats stats;
    private Camera sceneCamera;
    private float initialSize;

    private void Awake()
    {
        stats = game.GetComponent<PlayerStats>();
        sceneCamera = Camera.main;
        initialSize = sceneCamera.orthographicSize;
        effects.profile.TryGet(out ring);
        effects.profile.TryGet(out aberration);
    }

    private void OnEnable()
    {
        stats.OnMoneyChanged += ShowMoney;
        stats.OnFrustrationChanged += ShowFrustration;
        stats.SuspicionChanged += ShowSuspicion;
        kitchen.OnDishCompleted += ShowResult;
        ShowMoney(stats.Money);
        ShowFrustration(stats.Frustration);
        ShowSuspicion(stats.Suspicion);
        lastMinute = -1;
    }

    private void OnDisable()
    {
        stats.OnMoneyChanged -= ShowMoney;
        stats.OnFrustrationChanged -= ShowFrustration;
        stats.SuspicionChanged -= ShowSuspicion;
        kitchen.OnDishCompleted -= ShowResult;
    }

    private void ShowMoney(int value) => money.text = $"{value} monedas";
    private void ShowSuspicion(int value) => suspicion.text = $"Sospecha   {value}%";

    private void ShowFrustration(int value)
    {
        frustration.text = $"Frustración   {value}%";
        float intensity = value / 100f;
        if (ring != null) ring.intensity.Override(.4f * intensity);
        if (aberration != null) aberration.intensity.Override(.3f * intensity);
    }

    private void ShowResult(RecipeData dish, float score)
    {
        result = $"{dish.RecipeName}   ·   {score:0.#} pts";
        resultUntil = Time.time + 3f;
    }

    private void Update()
    {
        // Keep the 20-unit playfield visible on narrower displays.
        sceneCamera.orthographicSize = Mathf.Max(initialSize, 10f / sceneCamera.aspect);
        var clock = game.Clock;
        int minute = clock.Hour * 60 + clock.Minute;
        if (lastMinute != minute)
        {
            date.text = $"{clock.CurrentMonth}  {clock.Day}    ·    {clock.Hour:00}:{clock.Minute:00}";
            lastMinute = minute;
        }
        if (game.HasEnded)
        {
            prompt.text = game.EndingId;
            return;
        }
        if (Time.time < resultUntil)
        {
            prompt.text = result;
            return;
        }

        bool cook = ingredient != null || kitchen.IsActive;
        Vector2 target = cook ? counter.position : plot.transform.position;
        if (Vector2.Distance(player.transform.position, target) > 2.1f)
        {
            prompt.text = cook ? "Lleva el tomate a la cocina  →" : "Acércate a la parcela  ·  WASD";
            return;
        }
        bool use = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        if (kitchen.IsActive)
        {
            prompt.text = kitchen.IsPaused ? "Respirando…" : kitchen.CurrentPhase switch
            {
                CookingSessionManager.Phase.Corte => "E   ·   Cortar",
                CookingSessionManager.Phase.Cocción => "E   ·   Cocer",
                _ => "E   ·   Emplatar"
            };
            if (use) kitchen.TryResolvePhase(true);
        }
        else if (ingredient != null)
        {
            prompt.text = "E   ·   Preparar sopa de tomate";
            if (use && ingredient == recipe.RequiredIngredients[0] && kitchen.TryStart(recipe, quality))
                ingredient = null;
        }
        else if (plot.IsEmpty)
        {
            prompt.text = "E   ·   Sembrar tomate";
            if (use) plot.TryPlant(recipe.RequiredIngredients[0]);
        }
        else if (plot.CanHarvest)
        {
            prompt.text = "E   ·   Cosechar";
            if (use) plot.TryHarvest(out ingredient, out quality);
        }
        else if (plot.HasPests || plot.IsWatered)
            prompt.text = plot.HasPests ? "Hay una plaga" : "Regado   ·   Crece al terminar el día";
        else
        {
            prompt.text = "E   ·   Regar";
            if (use) plot.TryWater();
        }
    }
}
