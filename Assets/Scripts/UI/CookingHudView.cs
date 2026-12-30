using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CookingHudView : MonoBehaviour
{
    [SerializeField] private CookingSessionManager kitchen;
    [SerializeField] private PlayerStats stats;
    [SerializeField] private Slider frustrationBar;
    [SerializeField] private Text frustrationLabel;
    [SerializeField] private Button breathe;
    [SerializeField] private Button discard;
    [SerializeField] private Button wine;
    [SerializeField] private Button bloodWine;
    [SerializeField] private Text shortcutLabel;

    private void OnEnable()
    {
        if (kitchen == null) kitchen = FindFirstObjectByType<CookingSessionManager>();
        if (stats == null) stats = FindFirstObjectByType<PlayerStats>();
        if (frustrationBar != null)
        {
            frustrationBar.interactable = false;
            frustrationBar.minValue = 0;
            frustrationBar.maxValue = 100;
            frustrationBar.wholeNumbers = true;
        }
        if (stats != null)
        {
            stats.OnFrustrationChanged += ShowFrustration;
            ShowFrustration(stats.Frustration);
        }
        if (breathe != null) breathe.onClick.AddListener(Breathe);
        if (discard != null) discard.onClick.AddListener(Discard);
        if (wine != null) wine.onClick.AddListener(DrinkWine);
        if (bloodWine != null) bloodWine.onClick.AddListener(DrinkBloodWine);
        if (shortcutLabel != null)
            shortcutLabel.text = "Espacio · Respirar hondo    Retroceso · Descartar lote\n" +
                                 "V · Sorbo de vino    Mayús + V · Vino de Sangre";
        RefreshControls();
    }

    private void OnDisable()
    {
        if (stats != null) stats.OnFrustrationChanged -= ShowFrustration;
        if (breathe != null) breathe.onClick.RemoveListener(Breathe);
        if (discard != null) discard.onClick.RemoveListener(Discard);
        if (wine != null) wine.onClick.RemoveListener(DrinkWine);
        if (bloodWine != null) bloodWine.onClick.RemoveListener(DrinkBloodWine);
    }

    private bool CanAct => !CharacterMenu.BlocksGameplay && kitchen != null && kitchen.isActiveAndEnabled &&
                           kitchen.IsActive && !kitchen.IsPaused;

    private void Update()
    {
        var keys = Keyboard.current;
        // Space is already handled by CookingSessionManager.
        if (!CanAct || keys == null || keys.spaceKey.wasPressedThisFrame)
            return;

        if (keys.backspaceKey.wasPressedThisFrame)
            Discard();
        else if (keys.vKey.wasPressedThisFrame)
        {
            if (keys.shiftKey.isPressed) DrinkBloodWine();
            else DrinkWine();
        }
    }

    // The timed pause can expire without a phase or a stat change.
    private void LateUpdate() => RefreshControls();

    private void RefreshControls()
    {
        bool ready = CanAct;
        if (breathe != null) breathe.interactable = ready && kitchen.BreathsUsed < 2;
        if (discard != null) discard.interactable = ready;
        if (wine != null) wine.interactable = ready;
        if (bloodWine != null) bloodWine.interactable = ready;
    }

    private void ShowFrustration(int value)
    {
        if (frustrationBar != null) frustrationBar.SetValueWithoutNotify(value);
        if (frustrationLabel != null) frustrationLabel.text = $"Frustración: {value}%";
    }

    private void Breathe() { if (CanAct) kitchen.TryBreathe(); }
    private void Discard() { if (CanAct) kitchen.TryDiscardBatch(); }
    private void DrinkWine() { if (CanAct) kitchen.TrySipWine(false); }
    private void DrinkBloodWine() { if (CanAct) kitchen.TrySipWine(true); }
}
