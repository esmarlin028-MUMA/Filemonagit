using NUnit.Framework;
using System.Reflection;
using UnityEngine;
using Month = TimeManager.Month;
using Ending = EndingManager.Ending;

public sealed class ChapterLoopTests
{
    private const double Day = 360;
    private const double Chapter = Day * TimeManager.DaysPerMonth;
    private GameManager game;
    private EndingManager endings;

    // En EditMode Unity bloquea SendMessage en comportamientos de Play Mode.
    internal static object Invoke(MonoBehaviour target, string method, params object[] arguments) =>
        target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(target, arguments);

    [SetUp]
    public void StartGame()
    {
        game = new GameObject("Partida de prueba").AddComponent<GameManager>();
        // EditMode no ejecuta el ciclo de vida de los MonoBehaviour del juego.
        Invoke(game, "Awake");
        endings = game.GetComponent<EndingManager>();
        Invoke(endings, "OnEnable");
        Invoke(game, "OnEnable");
    }

    [TearDown]
    public void Dispose()
    {
        Invoke(game, "OnDisable");
        Invoke(endings, "OnDisable");
        Object.DestroyImmediate(game.gameObject);
    }

    private void Advance(double seconds) => Invoke(game.Clock, "Advance", seconds);

    [Test]
    public void RestoreDoesNotReplayDayStartOrClearPenalties()
    {
        int starts = 0;
        game.Clock.DayStarted += () => starts++;
        Advance(Day);
        Assert.IsTrue(game.TrySacrifice());
        game.SubmitDish(42);
        game.Contaminate(WaterQuality.Leachate);
        var saved = Invoke(game, "Capture");
        var data = JsonUtility.FromJson(JsonUtility.ToJson(saved), saved.GetType());
        Invoke(game, "Restore", new object[] { null });
        Assert.AreEqual(0, game.Score(Month.Abril));
        Invoke(game, "Restore", data);
        Invoke(game.Clock, "Restore", Month.Abril, 2, 16, 0d);
        Assert.AreEqual(1, starts);
        Assert.AreEqual(TimeManager.DayPhase.Noche, game.Clock.Phase);
        Assert.AreEqual(42, game.Score(Month.Abril));
        Assert.IsTrue(game.NeedsCleaning);
        Assert.AreEqual(1, game.ForbiddenStock);
        Assert.IsFalse(game.TrySacrifice());
    }

    [Test]
    public void OneVerdictPerChapterUsesBestDishAndStopsAtNovember()
    {
        Assert.AreEqual(300, game.Money);
        int count = 0;
        int days = 0;
        game.Clock.OnDayEnded += () => days++;
        game.Judged += (month, score, passed) =>
        {
            Assert.AreEqual(++count, (int)month);
            Assert.AreEqual(22, game.Clock.Hour);
            Assert.AreEqual(4, game.Clock.Day);
            Assert.AreEqual(ChapterData.TargetFor(month), score);
            Assert.True(passed);
        };
        for (int i = 1; i <= 8; ++i)
        {
            game.SubmitDish(ChapterData.TargetFor((Month)i));
            game.SubmitDish(float.NaN);
            game.SubmitDish(1);
            Advance(Chapter);
        }
        Advance(Chapter);
        Assert.AreEqual(8, count);
        Assert.AreEqual(32, days);
        Assert.True(game.Clock.CalendarEnded && game.Clock.IsStopped);
        Assert.AreEqual(nameof(Ending.Puro), game.EndingId);
    }

    [Test]
    public void SacrificeIsChapterBoundAndForbiddenHistorySurvives()
    {
        Assert.True(game.TrySacrifice());
        Assert.False(game.TrySacrifice());
        game.Stats.ModifyHealth(100);
        Assert.AreEqual(75, game.Stats.Health);
        Assert.AreEqual(10, game.Stats.Suspicion);
        Assert.True(game.TryUseForbiddenIngredient());
        Assert.False(game.TryUseForbiddenIngredient());
        Advance(Chapter);
        Assert.AreEqual(100, game.Stats.MaxHealth);
        Assert.AreEqual(75, game.Stats.Health);
        Advance(7 * Chapter);
        Assert.AreEqual(nameof(Ending.Corrupción), game.EndingId);
    }

    [Test]
    public void RunoffReachesStreamAtDuskAndIsInspectedBeforeMonthAdvances()
    {
        Advance(3 * Chapter);
        game.Contaminate(WaterQuality.Leachate);
        Assert.AreEqual(WaterQuality.Clean, game.WaterQuality);
        Advance(Day);
        Assert.AreEqual(WaterQuality.Leachate, game.WaterQuality);
        Assert.False(game.HasEnded);
        game.Contaminate(WaterQuality.Blood);
        Advance(3 * Day);
        Assert.AreEqual(WaterQuality.Blood, game.WaterQuality);
        Assert.AreEqual(nameof(Ending.CierreSanitario), game.EndingId);
        Assert.AreEqual(Month.Julio, game.Clock.CurrentMonth);
    }

    [Test]
    public void ArrestAtOneHundredIsImmediateAndFinal()
    {
        int endings = 0;
        game.GameEnded += _ => endings++;
        game.Stats.ModifySuspicion(99);
        Assert.False(game.HasEnded);
        game.Stats.ModifySuspicion(1);
        game.Stats.ModifyHealth(-100);
        Advance(Chapter);
        Assert.AreEqual(1, endings);
        Assert.AreEqual(nameof(Ending.Arresto), game.EndingId);
        Assert.AreEqual(Month.Abril, game.Clock.CurrentMonth);
        Assert.False(game.TrySacrifice());
    }

    [Test]
    public void DebtRequiresTwoConsecutiveClosingsStrictlyAboveFiveHundred()
    {
        game.SetFinances(0, 501);
        Advance(Chapter);
        game.SetFinances(0, 500);
        Advance(Chapter);
        game.SetFinances(0, 501);
        Advance(Chapter);
        Assert.False(game.HasEnded);
        Advance(Chapter);
        Assert.AreEqual(nameof(Ending.Ruina), game.EndingId);
        Assert.AreEqual(Month.Julio, game.Clock.CurrentMonth);
    }
}
