using NUnit.Framework;
using Phase = CrowRaid.Phase;

public sealed class CrowRaidTests
{
    private sealed class Rolls : System.Random
    {
        public int Calls, Value;

        public override int Next(int maxValue)
        {
            Assert.AreEqual(10, maxValue);
            Calls++;
            return Value;
        }
    }

    [Test]
    public void OnlyOneOfTenPossibleRollsStartsTheWholeFlock()
    {
        int raids = 0;
        for (int value = 0; value < 10; value++)
        {
            var rolls = new Rolls { Value = value };
            var raid = new CrowRaid(rolls);
            raid.Step(9.75, false);
            Assert.AreEqual(0, rolls.Calls);
            raid.Step(.25, false);
            Assert.AreEqual(1, rolls.Calls);
            if (raid.State == Phase.Descending) raids++;
        }
        Assert.AreEqual(1, raids);
    }

    [Test]
    public void TheftRequiresFiveFullSecondsOnTheGroundAndFiresOnlyOnce()
    {
        var rolls = new Rolls();
        var raid = new CrowRaid(rolls);
        raid.Step(10, false);
        Assert.IsFalse(raid.Step(CrowRaid.Descent, false));
        Assert.AreEqual(Phase.Stealing, raid.State);
        Assert.IsFalse(raid.Step(4.99, false));
        Assert.IsTrue(raid.Step(.01, false));
        Assert.AreEqual(Phase.Fleeing, raid.State);
        Assert.IsFalse(raid.Step(CrowRaid.Flight, false));
        Assert.AreEqual(Phase.Waiting, raid.State);
        Assert.AreEqual(1, rolls.Calls);
        raid.Step(10 - CrowRaid.Descent - 5 - CrowRaid.Flight, false);
        Assert.AreEqual(2, rolls.Calls);
    }

    [TestCase(false, .5)]
    [TestCase(true, 2)]
    [TestCase(true, 5)]
    public void StartlingTheBirdsProtectsAllCropsWithoutDelayingTheNextRoll(bool landed, double seconds)
    {
        var rolls = new Rolls();
        var raid = new CrowRaid(rolls);
        raid.Step(10, false);
        if (landed) raid.Step(CrowRaid.Descent, false);
        Assert.IsFalse(raid.Step(seconds, true));
        Assert.AreEqual(Phase.Fleeing, raid.State);
        Assert.IsFalse(raid.Step(CrowRaid.Flight, true));
        Assert.AreEqual(Phase.Waiting, raid.State);
        raid.Step(10 - (landed ? CrowRaid.Descent : 0) - seconds - CrowRaid.Flight, false);
        Assert.AreEqual(2, rolls.Calls);
    }

    [Test]
    public void LoadingClearsThePendingTheftAndStartsANewInterval()
    {
        var rolls = new Rolls();
        var raid = new CrowRaid(rolls);
        raid.Step(10, false);
        raid.Step(CrowRaid.Descent, false);
        raid.Reset();
        Assert.IsFalse(raid.Step(9.9, false));
        Assert.AreEqual(Phase.Waiting, raid.State);
        Assert.AreEqual(1, rolls.Calls);
    }
}
