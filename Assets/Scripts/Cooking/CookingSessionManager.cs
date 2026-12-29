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

    private readonly HashSet<(RecipeData recipe, int month)> completed = new();
    private float resumeAt;
    private CropQuality quality;
    private bool specialMeat;
    private bool bloodWine;

    public Phase CurrentPhase { get; private set; }
    public RecipeData Recipe { get; private set; }
    public int BreathsUsed { get; private set; }
    public bool IsPaused => IsActive && Time.unscaledTime < resumeAt;
    public bool IsActive => CurrentPhase != Phase.Inactiva;
    private bool CanAct => IsActive && !IsPaused;

    public event Action<Phase> OnPhaseChanged;
    public event Action<RecipeData, float> OnDishCompleted;
    public event Action OnBatchDiscarded;

    private void Awake()
    {
        if (stats == null)
            stats = FindFirstObjectByType<PlayerStats>();
        if (clock == null)
            clock = FindFirstObjectByType<TimeManager>();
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

        Recipe = recipe;
        quality = dishQuality;
        specialMeat = useSpecialMeat;
        bloodWine = useBloodWine;
        if ((specialMeat || bloodWine) && clock.TryGetComponent(out EndingManager endings))
            endings.RegisterForbiddenAction();
        BreathsUsed = 0;
        SetPhase(Phase.Corte);
        return true;
    }

    // The phase minigame reports each attempt. A failure leaves the phase open.
    public bool TryResolvePhase(bool success)
    {
        if (!CanAct)
            return false;

        if (!success)
            stats.ModifyFrustration(15);
        else if (CurrentPhase == Phase.Corte)
            SetPhase(Phase.Cocción);
        else if (CurrentPhase == Phase.Cocción)
            SetPhase(Phase.Emplatado);
        else
            CompleteDish();
        return true;
    }

    public bool TryBreathe()
    {
        if (!CanAct || BreathsUsed >= 2)
            return false;

        BreathsUsed++;
        resumeAt = Time.unscaledTime + 3f;
        stats.ModifyFrustration(-25);
        return true;
    }

    public bool TrySipWine(bool isBloodWine)
    {
        if (!CanAct)
            return false;

        if (isBloodWine)
        {
            if (clock.TryGetComponent(out EndingManager endings))
                endings.RegisterForbiddenAction();
            stats.ModifySanity(-15);
        }
        else
            stats.ModifyFrustration(-40);
        return true;
    }

    public bool TryDiscardBatch()
    {
        if (!CanAct)
            return false;

        Recipe = null;
        SetPhase(Phase.Inactiva);
        OnBatchDiscarded?.Invoke();
        return true;
    }

    private void CompleteDish()
    {
        RecipeData dish = Recipe;
        int month = (int)clock.CurrentMonth;
        bool repeated = completed.Contains((dish, month - 1));
        float score = SatisfactionCalculator.Calculate(dish, quality, specialMeat, bloodWine, repeated);
        completed.Add((dish, month));
        Recipe = null;
        SetPhase(Phase.Inactiva);
        OnDishCompleted?.Invoke(dish, score);
    }

    private void SetPhase(Phase phase)
    {
        CurrentPhase = phase;
        OnPhaseChanged?.Invoke(phase);
    }
}
