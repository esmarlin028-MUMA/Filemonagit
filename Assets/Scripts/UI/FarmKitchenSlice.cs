using UnityEngine;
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
    [SerializeField, Range(3f, 6f)] private float followSize = 4.2f;
    private Vignette ring;
    private ChromaticAberration aberration;
    private CropData ingredient;
    private CropQuality quality;
    private string result;
    private float resultUntil;
    private int lastMinute = -1;
    private PlayerStats stats;
    private Camera sceneCamera;
    private Bounds playfield;
    private Vector2 cameraVelocity;
    public string CarriedItem => ingredient != null ? ingredient.CropName : null;

    private void Awake()
    {
        stats = game.GetComponent<PlayerStats>();
        sceneCamera = Camera.main;
        var ground = GameObject.Find("Ground");
        if (ground != null && ground.TryGetComponent(out SpriteRenderer groundView))
        {
            // La escena conserva el tamaño del terreno aunque falte su sprite.
            playfield = groundView.sprite != null ? groundView.bounds :
                new Bounds(ground.transform.position, groundView.size);
        }
        effects.profile.TryGet(out ring);
        effects.profile.TryGet(out aberration);
        FollowPlayer(true);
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
        if (CharacterMenu.BlocksGameplay) return;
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
        bool use = CharacterMenu.InteractPressed;
        if (kitchen.IsActive)
        {
            prompt.text = kitchen.IsPaused ? "Respirando…" : kitchen.CurrentPhase switch
            {
                CookingSessionManager.Phase.Corte => "Enter   ·   Cortar",
                CookingSessionManager.Phase.Cocción => "Enter   ·   Cocer",
                _ => "Enter   ·   Emplatar"
            };
            if (use) kitchen.TryResolvePhase(true);
        }
        else if (ingredient != null)
        {
            prompt.text = "Enter   ·   Preparar sopa de tomate";
            if (use && ingredient == recipe.RequiredIngredients[0] && kitchen.TryStart(recipe, quality))
                ingredient = null;
        }
        else if (plot.IsEmpty)
        {
            prompt.text = "Enter   ·   Sembrar tomate";
            if (use) plot.TryPlant(recipe.RequiredIngredients[0]);
        }
        else if (plot.CanHarvest)
        {
            prompt.text = "Enter   ·   Cosechar";
            if (use) plot.TryHarvest(out ingredient, out quality);
        }
        else if (plot.HasPests || plot.IsWatered)
            prompt.text = plot.HasPests ? "Hay una plaga" : "Regado   ·   Crece al terminar el día";
        else
        {
            prompt.text = "Enter   ·   Regar";
            if (use) plot.TryWater();
        }
    }

    private void LateUpdate()
    {
        if (!CharacterMenu.BlocksGameplay) FollowPlayer(false);
    }

    [System.Serializable]
    internal sealed class SaveData
    {
        public bool planted, watered, pests, compost, carrying;
        public int days;
        public CropQuality quality;
        public CookingSessionManager.SaveData cooking;
    }

    internal SaveData Capture() => new()
    {
        planted = plot.IsPlanted, watered = plot.IsWatered, pests = plot.HasPests,
        compost = plot.HasForbiddenCompost, days = plot.GrowthDaysCompleted,
        carrying = ingredient != null, quality = quality, cooking = kitchen.Capture(recipe)
    };

    internal bool CanRestore(SaveData data, int chapter, Vector2 position)
    {
        if (data == null || data.cooking == null || !data.cooking.IsValid(chapter) ||
            !System.Enum.IsDefined(typeof(CropQuality), data.quality) ||
            !playfield.Contains(new Vector3(position.x, position.y, playfield.center.z)))
            return false;
        bool cooking = data.cooking.phase != CookingSessionManager.Phase.Inactiva;
        if (data.carrying && cooking) return false;
        if (!data.planted)
            return data.days == 0 && !data.watered && !data.pests && !data.compost;
        int maturity = recipe.RequiredIngredients[0].GrowthDays;
        return !data.carrying && !cooking && data.days >= 0 && data.days <= maturity &&
               (!data.watered || data.days < maturity);
    }

    internal void Restore(SaveData data)
    {
        CropData tomato = recipe.RequiredIngredients[0];
        ingredient = data.carrying ? tomato : null;
        quality = data.quality;
        plot.Restore(data.planted ? tomato : null, data.days, data.watered, data.pests, data.compost);
        kitchen.Restore(recipe, data.cooking);
        resultUntil = 0;
        lastMinute = -1;
        cameraVelocity = Vector2.zero;
        FollowPlayer(true);
    }

    private void FollowPlayer(bool snap)
    {
        if (sceneCamera == null || player == null || playfield.size == Vector3.zero)
            return;

        float halfHeight = Mathf.Min(followSize, playfield.extents.y,
            playfield.extents.x / sceneCamera.aspect);
        float halfWidth = halfHeight * sceneCamera.aspect;
        sceneCamera.orthographicSize = halfHeight;

        Vector2 center = playfield.center;
        Vector2 target = player.transform.position;
        target.y += .5f;
        target.x = Mathf.Clamp(target.x, center.x - playfield.extents.x + halfWidth,
            center.x + playfield.extents.x - halfWidth);
        target.y = Mathf.Clamp(target.y, center.y - playfield.extents.y + halfHeight,
            center.y + playfield.extents.y - halfHeight);

        Vector2 current = sceneCamera.transform.position;
        Vector2 position = snap ? target : Vector2.SmoothDamp(current, target,
            ref cameraVelocity, .16f);
        position.x = Mathf.Clamp(position.x, center.x - playfield.extents.x + halfWidth,
            center.x + playfield.extents.x - halfWidth);
        position.y = Mathf.Clamp(position.y, center.y - playfield.extents.y + halfHeight,
            center.y + playfield.extents.y - halfHeight);
        sceneCamera.transform.position = new Vector3(position.x, position.y,
            sceneCamera.transform.position.z);
    }
}
