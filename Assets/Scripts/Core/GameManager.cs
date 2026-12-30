using System;
using UnityEngine;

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

    // Narrative can call EndGame during either check, before the date advances.
    public event Action<GameManager> DefeatCheckRequested;
    public event Action<GameManager> MonthClosing;
    public event Action<string> GameEnded;
    public event Action<int> DebtChanged;

    private void Awake()
    {
        Clock = GetComponent<TimeManager>();
        Stats = GetComponent<PlayerStats>();
        Debt = initialDebt;
    }

    private void OnEnable()
    {
        Clock.OnDayEnded += OnDayEnded;
    }

    private void OnDisable()
    {
        Clock.OnDayEnded -= OnDayEnded;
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
        CheckDefeat();
        if (!HasEnded && Clock.Day == TimeManager.DaysPerMonth)
            MonthClosing?.Invoke(this);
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
