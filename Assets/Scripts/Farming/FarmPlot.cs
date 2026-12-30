using UnityEngine;

[DisallowMultipleComponent]
public sealed class FarmPlot : MonoBehaviour
{
    [SerializeField] private TimeManager clock;
    public event System.Action Changed;

    public CropData Crop { get; private set; }
    public int GrowthDaysCompleted { get; private set; }
    public bool IsEmpty => Crop == null;
    public bool IsPlanted => !IsEmpty;
    public bool IsWatered { get; private set; }
    public bool HasPests { get; private set; }
    public bool HasForbiddenCompost { get; private set; }
    public CropQuality Quality => HasForbiddenCompost ? CropQuality.Oro : CropQuality.Normal;
    private bool IsMature => IsPlanted && GrowthDaysCompleted >= Crop.GrowthDays;
    public bool CanHarvest => IsMature && !HasPests;

    internal void Restore(CropData crop, int days, bool watered, bool pests, bool forbiddenCompost)
    {
        Crop = crop;
        GrowthDaysCompleted = days;
        IsWatered = watered;
        HasPests = pests;
        HasForbiddenCompost = forbiddenCompost;
        Changed?.Invoke();
    }

    private void OnEnable()
    {
        if (clock == null)
            clock = FindFirstObjectByType<TimeManager>();

        if (clock != null)
            clock.OnDayEnded += AdvanceDay;
        else
            Debug.LogWarning("Asigna un TimeManager a la parcela para activar el crecimiento.", this);
    }

    private void OnDisable()
    {
        if (clock != null)
            clock.OnDayEnded -= AdvanceDay;
    }

    public bool TryPlant(CropData crop)
    {
        if (crop == null || !IsEmpty)
            return false;

        Crop = crop;
        Changed?.Invoke();
        return true;
    }

    public bool TryWater()
    {
        if (IsEmpty || IsMature || IsWatered)
            return false;

        IsWatered = true;
        Changed?.Invoke();
        return true;
    }

    public void SetPests(bool present)
    {
        if (IsEmpty || HasPests == present)
            return;
        HasPests = present;
        Changed?.Invoke();
    }

    public bool TryApplyForbiddenCompost()
    {
        if (IsEmpty || IsMature || HasForbiddenCompost)
            return false;

        HasForbiddenCompost = true;
        if (clock != null && clock.TryGetComponent(out EndingManager endings))
            endings.RegisterForbiddenAction();
        Changed?.Invoke();
        return true;
    }

    internal void AdvanceDay()
    {
        if (!IsWatered)
            return;
        if (IsPlanted && !HasPests && !IsMature)
        {
            int remaining = Crop.GrowthDays - GrowthDaysCompleted;
            GrowthDaysCompleted += Mathf.Min(remaining, HasForbiddenCompost ? 2 : 1);
        }

        IsWatered = false;
        Changed?.Invoke();
    }

    public bool TryHarvest(out CropData crop, out CropQuality quality)
    {
        crop = null;
        quality = CropQuality.Normal;
        if (!CanHarvest)
            return false;

        crop = Crop;
        quality = Quality;
        Crop = null;
        GrowthDaysCompleted = 0;
        IsWatered = false;
        HasPests = false;
        HasForbiddenCompost = false;
        Changed?.Invoke();
        return true;
    }
}
