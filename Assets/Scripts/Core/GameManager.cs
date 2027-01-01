using System;
using UnityEngine;

public enum WaterQuality { Clean, Leachate, Blood }

[RequireComponent(typeof(TimeManager), typeof(PlayerStats))]
[DisallowMultipleComponent]
public sealed class GameManager : MonoBehaviour
{
    [SerializeField, Min(0)] private int initialDebt = 0;

    public TimeManager Clock { get; private set; }
    public int CurrentChapter => (int)Clock.CurrentMonth;
    public PlayerStats Stats { get; private set; }
    public int Money => Stats.Money;
    public int Debt { get; private set; }
    public string EndingId { get; private set; }
    public bool HasEnded => EndingId != null;
    private EndingManager endings;
    private readonly float[] scores = new float[(int)TimeManager.Month.Noviembre];
    public float Score(TimeManager.Month month) => scores[(int)month - 1];
    public bool Passed(TimeManager.Month month) => Score(month) >= ChapterData.TargetFor(month);
    public int ForbiddenStock { get; private set; }
    public bool CommissionDelivered { get; private set; }
    public WaterQuality WaterQuality { get; private set; }
    public WaterQuality Runoff { get; private set; }
    public bool NeedsCleaning => WaterQuality != WaterQuality.Clean || Runoff != WaterQuality.Clean;
    public bool MarketOpen => !Clock.IsStopped && Clock.Phase == TimeManager.DayPhase.Noche;

    // Narrative can call EndGame during either check, before the date advances.
    public event Action<GameManager> DefeatCheckRequested;
    public event Action<GameManager> MonthClosing;
    public event Action<TimeManager.Month, float, bool> Judged;
    public event Action<string> GameEnded;
    public event Action<int> DebtChanged;

    private void Awake()
    {
        Clock = GetComponent<TimeManager>();
        Stats = GetComponent<PlayerStats>();
        Debt = initialDebt;
        if (!TryGetComponent(out endings)) endings = gameObject.AddComponent<EndingManager>();
        if (Application.isPlaying) FrustrationEffects.Bind(this);
    }

    private void OnEnable()
    {
        Clock.OnDayEnded += OnDayEnded;
        Clock.DayStarted += StartDay;
    }

    private void OnDisable()
    {
        Clock.OnDayEnded -= OnDayEnded;
        Clock.DayStarted -= StartDay;
    }

    public void SubmitDish(float score)
    {
        if (Clock.IsStopped || !float.IsFinite(score) || score <= 0) return;
        int index = CurrentChapter - 1;
        scores[index] = Mathf.Max(scores[index], score);
    }

    public bool TrySacrifice()
    {
        if (Clock.IsStopped || Stats.MaxHealth < 100 || ForbiddenStock == int.MaxValue) return false;
        Stats.SetSacrifice(true);
        ForbiddenStock++;
        endings.RegisterForbiddenAction();
        Stats.ModifySuspicion(10);
        return true;
    }

    public bool TryUseForbiddenIngredient()
    {
        if (Clock.IsStopped || ForbiddenStock <= 0) return false;
        ForbiddenStock--;
        endings.RegisterForbiddenAction();
        return true;
    }

    public void Contaminate(WaterQuality source)
    {
        if (!Clock.IsStopped && source > Runoff) Runoff = source;
    }

    internal void FlushWell()
    {
        if (!Clock.IsStopped) Runoff = WaterQuality = WaterQuality.Clean;
    }

    private void StartDay()
    {
        if (Clock.Day == 1)
        {
            Stats.SetSacrifice(false);
            CommissionDelivered = false;
        }
        if (Clock.CurrentMonth == TimeManager.Month.Julio && Clock.Day == 3 && !CommissionDelivered &&
            HasWell)
            Contaminate(WaterQuality.Leachate);
    }

    // El campo de pruebas de una parcela no tiene pozo ni visitas.
    internal bool HasWell { get; set; }

    internal bool TryCommission(PlayerInventory bag)
    {
        if (!bag || Clock.IsStopped || Clock.Day != 2 || CommissionDelivered ||
            Money > int.MaxValue - bag.Price(0) || !bag.TryTakeTomato()) return false;
        CommissionDelivered = true;
        Stats.ModifyMoney(bag.Price(0));
        return true;
    }

    internal bool TryBuyForbidden(PlayerInventory bag, bool credit)
    {
        if (!bag || !MarketOpen || ForbiddenStock == int.MaxValue) return false;
        int price = bag.BuyPrice(0);
        if (price <= 0 || (credit ? Debt > int.MaxValue - price : Money < price)) return false;
        ForbiddenStock++;
        SetFinances(credit ? Money : Money - price, credit ? Debt + price : Debt);
        return true;
    }

    internal void PayDebt()
    {
        if (Clock.IsStopped) return;
        int payment = Math.Min(Money, Debt);
        SetFinances(Money - payment, Debt - payment);
    }

    [Serializable]
    internal sealed class Progress
    {
        public float[] scores;
        public int stock;
        public bool sacrificed, delivered;
        public WaterQuality water, runoff;

        public bool IsValid(int chapter, int day, int health)
        {
            if (scores?.Length != (int)TimeManager.Month.Noviembre || stock < 0 ||
                (sacrificed && health > 75) || (delivered && day < 2) ||
                !Enum.IsDefined(typeof(WaterQuality), water) || !Enum.IsDefined(typeof(WaterQuality), runoff))
                return false;
            for (int i = 0; i < scores.Length; i++)
                if (!float.IsFinite(scores[i]) || scores[i] < 0 || (i >= chapter && scores[i] != 0))
                    return false;
            return true;
        }
    }

    internal Progress Capture() => new()
    {
        scores = (float[])scores.Clone(), stock = ForbiddenStock, sacrificed = Stats.MaxHealth < 100,
        delivered = CommissionDelivered, water = WaterQuality, runoff = Runoff
    };

    internal void Restore(Progress progress)
    {
        Array.Clear(scores, 0, scores.Length);
        progress?.scores.CopyTo(scores, 0);
        Stats.SetSacrifice(progress?.sacrificed ?? false);
        CommissionDelivered = progress?.delivered ?? false;
        ForbiddenStock = progress?.stock ?? 0;
        WaterQuality = progress?.water ?? WaterQuality.Clean;
        Runoff = progress?.runoff ?? WaterQuality.Clean;
    }

    public void SetFinances(int money, int debt)
    {
        if (money < 0)
            throw new ArgumentOutOfRangeException(nameof(money));
        if (debt < 0)
            throw new ArgumentOutOfRangeException(nameof(debt));

        bool debtChanged = Debt != debt;
        Debt = debt;
        Stats.ModifyMoney(money - Money);
        if (debtChanged)
            DebtChanged?.Invoke(Debt);
        CheckDefeat();
    }

    public void CheckDefeat()
    {
        if (!HasEnded)
            DefeatCheckRequested?.Invoke(this);
    }

    internal void RestoreFinances(int money, int debt)
    {
        EndingId = null;
        SetFinances(money, debt);
    }

    private void OnDayEnded()
    {
        // La escorrentía de la ladera llega al arroyo antes de la inspección.
        if (Runoff > WaterQuality) WaterQuality = Runoff;
        Runoff = WaterQuality.Clean;
        CheckDefeat();
        if (!HasEnded && Clock.Day == TimeManager.DaysPerMonth)
        {
            var month = Clock.CurrentMonth;
            Judged?.Invoke(month, Score(month), Passed(month));
            MonthClosing?.Invoke(this);
        }
    }

    public void EndGame(string endingId)
    {
        if (HasEnded)
            return;
        if (string.IsNullOrWhiteSpace(endingId))
            throw new ArgumentException("Se requiere un identificador de final.", nameof(endingId));

        EndingId = endingId;
        Clock.StopClock();
        GameEnded?.Invoke(endingId);
    }
}
