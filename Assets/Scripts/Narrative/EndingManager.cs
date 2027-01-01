using UnityEngine;

[RequireComponent(typeof(GameManager))]
[DisallowMultipleComponent]
public sealed class EndingManager : MonoBehaviour
{
    public enum Ending { Puro, Corrupción, Arresto, Ruina, CierreSanitario }

    private GameManager game;
    private PlayerStats stats;
    private int lastHighDebtChapter;
    public bool HasUsedForbiddenActions { get; private set; }
    internal int LastHighDebtChapter => lastHighDebtChapter;

    internal void Restore(bool usedForbiddenActions, int highDebtChapter)
    {
        HasUsedForbiddenActions = usedForbiddenActions;
        lastHighDebtChapter = highDebtChapter;
    }

    private void OnEnable()
    {
        game = GetComponent<GameManager>();
        stats = GetComponent<PlayerStats>();
        game.DefeatCheckRequested += Evaluate;
        game.MonthClosing += CloseChapter;
        stats.OnHealthChanged += OnCriticalStatChanged;
        stats.OnSanityChanged += OnCriticalStatChanged;
        stats.SuspicionChanged += OnCriticalStatChanged;
    }

    private void Start() => Evaluate(game);

    private void OnDisable()
    {
        game.DefeatCheckRequested -= Evaluate;
        game.MonthClosing -= CloseChapter;
        stats.OnHealthChanged -= OnCriticalStatChanged;
        stats.OnSanityChanged -= OnCriticalStatChanged;
        stats.SuspicionChanged -= OnCriticalStatChanged;
    }

    public void RegisterForbiddenAction() => HasUsedForbiddenActions = true;

    private void OnCriticalStatChanged(int value) => Evaluate(game);

    private void Evaluate(GameManager session)
    {
        if (session.HasEnded)
            return;

        if (stats.Suspicion >= 100)
            session.EndGame(nameof(Ending.Arresto));
        else if (stats.Health <= 0 || stats.Sanity <= 0)
            session.EndGame(nameof(Ending.Ruina));
    }

    private void CloseChapter(GameManager session)
    {
        if (session.HasEnded)
            return;

        int chapter = session.CurrentChapter;
        if (session.Debt > 500 && lastHighDebtChapter > 0 && lastHighDebtChapter == chapter - 1)
        {
            session.EndGame(nameof(Ending.Ruina));
            return;
        }

        lastHighDebtChapter = session.Debt > 500 ? chapter : 0;
        if (session.WaterQuality != WaterQuality.Clean)
        {
            session.EndGame(nameof(Ending.CierreSanitario));
            return;
        }
        if (session.Clock.CurrentMonth == TimeManager.Month.Noviembre)
            session.EndGame(HasUsedForbiddenActions ? nameof(Ending.Corrupción) : nameof(Ending.Puro));
    }
}
