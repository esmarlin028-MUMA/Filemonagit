using System;
using UnityEngine;

[RequireComponent(typeof(TimeManager))]
[DisallowMultipleComponent]
public sealed class GameManager : MonoBehaviour
{
    [SerializeField, Min(0)] private int initialDebt = 0;

    public TimeManager Clock { get; private set; }
    public int CurrentChapter => (int)Clock.CurrentMonth;
    public int Money { get; private set; } = 300;
    public int Debt { get; private set; }
    public string EndingId { get; private set; }
    public bool HasEnded => EndingId != null;

    // Narrative can call EndGame during either check, before the date advances.
    public event Action<GameManager> DefeatCheckRequested;
    public event Action<GameManager> MonthClosing;
    public event Action<string> GameEnded;

    private void Awake()
    {
        Clock = GetComponent<TimeManager>();
        Debt = initialDebt;
    }

    private void OnEnable()
    {
        Clock.DayEnded += OnDayEnded;
    }

    private void OnDisable()
    {
        Clock.DayEnded -= OnDayEnded;
    }

    public void SetFinances(int money, int debt)
    {
        if (money < 0)
            throw new ArgumentOutOfRangeException(nameof(money));
        if (debt < 0)
            throw new ArgumentOutOfRangeException(nameof(debt));

        Money = money;
        Debt = debt;
        CheckDefeat();
    }

    public void CheckDefeat()
    {
        if (!HasEnded)
            DefeatCheckRequested?.Invoke(this);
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
