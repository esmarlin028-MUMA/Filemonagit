using NUnit.Framework;
using Phase = MilkingSession.Phase;
using Result = MilkingSession.Result;

public sealed class MilkingSessionTests
{
    [Test]
    public void FullRunAwardsOneBottlePerWindowAndStopsAtTen()
    {
        var game = new MilkingSession(0);
        double now = 0;
        for (int turn = 1; turn <= 10; turn++)
        {
            Assert.AreEqual(Phase.Cooldown, game.State);
            Assert.That(game.Deadline - now, Is.InRange(2.5, 5.0));
            Assert.IsFalse(game.Step(game.Deadline - .001));
            now = game.Deadline;
            Assert.IsTrue(game.Step(now));
            Assert.AreEqual(Phase.ActiveWindow, game.State);
            Assert.That(game.ActiveUdder, Is.InRange(0, 2));
            Assert.AreEqual(1.5, game.Deadline - now, 1e-9);
            int choice = game.ActiveUdder;
            game.Step(game.Deadline - .001, choice);
            Assert.AreEqual(Phase.Resolved, game.State);
            Assert.IsFalse(game.Step(game.Deadline - .01, choice));
            Assert.AreEqual(turn, game.Milk);
            Assert.AreEqual(turn, game.Attempts);
            now = game.Deadline;
            game.Step(now);
        }
        Assert.AreEqual(Phase.Ended, game.State);
        Assert.IsFalse(game.Failed);
        Assert.IsFalse(game.Step(now + 10, 1));
        Assert.AreEqual(10, game.Milk);
    }

    [TestCase(0.0)]
    [TestCase(0.001)]
    [TestCase(10.0)]
    public void LatePressAndTimeoutAreOneMistake(double late)
    {
        var game = new MilkingSession(0);
        game.Step(game.Deadline);
        double pressed = game.Deadline + late;
        game.Step(pressed, game.ActiveUdder);
        Assert.AreEqual(Result.Timeout, game.LastResult);
        Assert.AreEqual(-1, game.ActiveUdder);
        Assert.IsFalse(game.Step(pressed + .01, 1));
        Assert.AreEqual(1, game.Attempts);
        Assert.AreEqual(1, game.Errors);
        Assert.AreEqual(0, game.Milk);
    }

    [Test]
    public void EarlyWrongAndUnansweredEndTheSessionWithoutLosingMilk()
    {
        var game = new MilkingSession(0);
        game.Step(1, 0);
        Assert.AreEqual(Result.Early, game.LastResult);
        game.Step(game.Deadline);
        game.Step(game.Deadline);
        game.Step(game.Deadline - 1, game.ActiveUdder);
        Assert.AreEqual(Result.Milked, game.LastResult);
        game.Step(game.Deadline);
        game.Step(game.Deadline);
        game.Step(game.Deadline - 1, (game.ActiveUdder + 1) % 3);
        Assert.AreEqual(Result.Wrong, game.LastResult);
        game.Step(game.Deadline);
        game.Step(game.Deadline);
        game.Step(game.Deadline);
        Assert.AreEqual(Result.Timeout, game.LastResult);
        game.Step(game.Deadline);
        Assert.AreEqual(Phase.Ended, game.State);
        Assert.IsTrue(game.Failed);
        Assert.AreEqual(3, game.Errors);
        Assert.AreEqual(4, game.Attempts);
        Assert.AreEqual(1, game.Milk);
    }

    [TestCase(2, false)]
    [TestCase(3, true)]
    public void TenthAttemptIncludesMistakes(int errors, bool failed)
    {
        var game = new MilkingSession(0);
        for (int i = 0; i < 10; i++)
        {
            game.Step(game.Deadline);
            if (i < 10 - errors) game.Step(game.Deadline - 1, game.ActiveUdder);
            else game.Step(game.Deadline);
            game.Step(game.Deadline);
        }
        Assert.AreEqual(Phase.Ended, game.State);
        Assert.AreEqual(10, game.Attempts);
        Assert.AreEqual(10 - errors, game.Milk);
        Assert.AreEqual(failed, game.Failed);
    }
}
