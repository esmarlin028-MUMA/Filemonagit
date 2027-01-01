using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class CookingSessionManager : MonoBehaviour
{
    public enum Phase { Inactiva, Corte, Cocción, Emplatado }

    [SerializeField] private PlayerStats stats;
    [SerializeField] private TimeManager clock;

    private readonly Dictionary<RecipeData, int> completed = new();
    private readonly Batch batch = new();
    private GameManager game;

    public Phase CurrentPhase { get; private set; }
    public RecipeData Recipe { get; private set; }
    public int BreathsUsed => batch.BreathsUsed;
    public float Precision => batch.Precision;
    public bool IsPaused => IsActive && batch.Paused;
    public bool IsActive => CurrentPhase != Phase.Inactiva;
    private bool CanAct => IsActive && !IsPaused && !clock.IsStopped && !CharacterMenu.BlocksGameplay;

    internal const float TimingTolerance = .105f;
    internal static float Marker(float seconds) => Mathf.PingPong(seconds * .62f, 1f);
    internal static bool InRhythm(float seconds, float precision) =>
        Mathf.Abs(Marker(seconds) - .5f) <= TimingTolerance * precision;

    public event Action<Phase> OnPhaseChanged;
    public event Action<RecipeData, float> OnDishCompleted;
    public event Action OnBatchDiscarded;

    private void Awake()
    {
        if (stats == null)
            stats = FindFirstObjectByType<PlayerStats>();
        if (clock == null)
            clock = FindFirstObjectByType<TimeManager>();
        if (clock != null) game = clock.GetComponent<GameManager>();
    }

    private void Update()
    {
        if (CanAct && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            TryBreathe();
    }

    public bool TryStart(RecipeData recipe, CropQuality dishQuality,
        bool useSpecialMeat = false, bool useBloodWine = false)
    {
        if (IsActive || recipe == null || stats == null || clock == null || clock.IsStopped ||
            (useSpecialMeat && !recipe.AllowsSpecialMeat) ||
            (useBloodWine && !recipe.AllowsBloodWine) ||
            !Enum.IsDefined(typeof(CropQuality), dishQuality))
            return false;

        foreach (CropData ingredient in recipe.RequiredIngredients)
            if (ingredient == null)
                return false;

        batch.Begin(dishQuality);
        if ((useSpecialMeat || useBloodWine) && (!game || !batch.TrySeason(game))) return false;
        if (clock.IsStopped) return false;
        Recipe = recipe;
        SetPhase(Phase.Corte);
        return true;
    }

    // The phase minigame reports each attempt. A failure leaves the phase open.
    public bool TryResolvePhase(bool success)
    {
        if (!CanAct)
            return false;

        if (!success)
            batch.Miss(stats);
        else if (CurrentPhase == Phase.Corte)
            SetPhase(Phase.Cocción);
        else if (CurrentPhase == Phase.Cocción)
            SetPhase(Phase.Emplatado);
        else
            CompleteDish();
        return true;
    }

    public bool TryBreathe() => CanAct && batch.TryBreathe(stats);
    public bool TrySipWine(bool isBloodWine) => CanAct && batch.TrySipWine(stats, isBloodWine);

    public bool TryDiscardBatch()
    {
        if (!CanAct)
            return false;

        Recipe = null;
        batch.Begin(CropQuality.Normal);
        SetPhase(Phase.Inactiva);
        OnBatchDiscarded?.Invoke();
        return true;
    }

    private void CompleteDish()
    {
        RecipeData dish = Recipe;
        var month = clock.CurrentMonth;
        completed.TryGetValue(dish, out int history);
        float score = SatisfactionCalculator.Calculate(dish, batch.Quality, batch.Seasoned,
            SatisfactionCalculator.IsRepeat(history, month), month);
        completed[dish] = history | (1 << ((int)month - 1));
        Recipe = null;
        batch.Submit(game, score);
        SetPhase(Phase.Inactiva);
        OnDishCompleted?.Invoke(dish, score);
    }

    private void SetPhase(Phase phase)
    {
        CurrentPhase = phase;
        OnPhaseChanged?.Invoke(phase);
    }

    [Serializable]
    public class BatchSaveData
    {
        public CropQuality quality;
        public int breaths;
        public float pauseRemaining;
        public bool seasoned, bloodSip;

        internal bool ValidBatch(bool active) =>
            Enum.IsDefined(typeof(CropQuality), quality) && breaths >= 0 && breaths <= 2 &&
            pauseRemaining >= 0 && pauseRemaining <= 3 &&
            (pauseRemaining == 0 || breaths > 0) && (active || (!bloodSip && !seasoned && pauseRemaining == 0));
    }

    // Mismas reglas para la escena de prueba y los minijuegos de la casa.
    // El reloj del mundo se detiene en las estaciones, pero la respiración debe terminar.
    internal sealed class Batch
    {
        private double resumeAt;
        private bool bloodSip;
        public int BreathsUsed { get; private set; }
        public bool Seasoned { get; private set; }
        public CropQuality Quality { get; private set; }
        public bool Paused => Time.unscaledTimeAsDouble < resumeAt;
        public float Precision => bloodSip ? 1.2f : 1f;

        public void Begin(CropQuality quality)
        {
            Quality = quality;
            BreathsUsed = 0;
            resumeAt = 0;
            Seasoned = bloodSip = false;
        }

        public void Miss(PlayerStats stats) => stats.ModifyFrustration(15);

        public bool TryBreathe(PlayerStats stats)
        {
            if (BreathsUsed >= 2 || Paused) return false;
            BreathsUsed++;
            resumeAt = Time.unscaledTimeAsDouble + 3;
            stats.ModifyFrustration(-25);
            return true;
        }

        public bool TrySipWine(PlayerStats stats, bool blood)
        {
            if (Paused || (blood && bloodSip)) return false;
            if (blood)
            {
                bloodSip = true;
                if (stats.TryGetComponent(out EndingManager endings)) endings.RegisterForbiddenAction();
                stats.ModifySanity(-15);
            }
            stats.ModifyFrustration(-40);
            return true;
        }

        public bool TrySeason(GameManager game)
        {
            if (Paused || Seasoned || !game.TryUseForbiddenIngredient()) return false;
            Seasoned = true;
            game.Stats.ModifySanity(-20);
            game.Stats.ModifySuspicion(25);
            return true;
        }

        public void Submit(GameManager game, float score)
        {
            if (game)
            {
                if (Seasoned) game.Contaminate(WaterQuality.Blood);
                game.SubmitDish(score);
            }
            Begin(CropQuality.Normal);
        }

        public void Capture(BatchSaveData data)
        {
            data.quality = Quality;
            data.breaths = BreathsUsed;
            data.bloodSip = bloodSip;
            data.seasoned = Seasoned;
            data.pauseRemaining = Paused ? (float)(resumeAt - Time.unscaledTimeAsDouble) : 0;
        }

        public void Restore(BatchSaveData data)
        {
            Begin(data?.quality ?? CropQuality.Normal);
            if (data == null) return;
            BreathsUsed = data.breaths;
            bloodSip = data.bloodSip;
            Seasoned = data.seasoned;
            resumeAt = Time.unscaledTimeAsDouble + data.pauseRemaining;
        }
    }

    [Serializable]
    internal sealed class SaveData : BatchSaveData
    {
        public Phase phase;
        public int completedMonths;

        public bool IsValid(int chapter) =>
            Enum.IsDefined(typeof(Phase), phase) && ValidBatch(phase != Phase.Inactiva) &&
            completedMonths >= 0 && completedMonths < (1 << chapter);
    }

    // La escena de prueba tiene una sola receta. Conserva su historial para la
    // penalización por repetirla y usa la referencia de la escena al restaurarla.
    internal SaveData Capture(RecipeData recipe)
    {
        var data = new SaveData { phase = CurrentPhase };
        batch.Capture(data);
        completed.TryGetValue(recipe, out data.completedMonths);
        return data;
    }

    internal void Restore(RecipeData recipe, SaveData data)
    {
        completed.Clear();
        completed[recipe] = data.completedMonths;
        Recipe = data.phase == Phase.Inactiva ? null : recipe;
        batch.Restore(data);
        SetPhase(data.phase);
    }
}
