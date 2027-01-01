using NUnit.Framework;
using Phase = SeedExtractionSession.Phase;

public sealed class SeedExtractionTests
{
    [Test]
    public void TenSecondsAccumulateAcrossRepeatedExitsWithOneResult()
    {
        var round = new SeedExtractionSession(100);
        Assert.IsFalse(round.TrackContact(4.0, true));
        Assert.IsFalse(round.TrackContact(2.999, false));
        Assert.AreEqual(4.0, round.InsideSeconds);
        Assert.IsFalse(round.TrackContact(.5, true));
        Assert.AreEqual(0, round.OutsideSeconds);
        Assert.IsFalse(round.TrackContact(2.999, false));
        Assert.IsFalse(round.TrackContact(5.499, true));
        Assert.IsTrue(round.TrackContact(.001, true));
        Assert.AreEqual(10, round.InsideSeconds);
        Assert.IsFalse(round.TrackContact(10, true));
        Assert.IsFalse(round.Step(2, false));
        round.Abort();
        Assert.AreEqual(Phase.Success, round.State);
    }

    [TestCase(0)]
    [TestCase(35)]
    [TestCase(100)]
    public void ThreeConsecutiveSecondsOutsideFailExactlyOnce(int anxiety)
    {
        var round = new SeedExtractionSession(anxiety);
        Assert.IsFalse(round.TrackContact(2.999, false));
        Assert.AreEqual(Phase.Playing, round.State);
        Assert.IsTrue(round.TrackContact(.001, false));
        Assert.AreEqual(3, round.OutsideSeconds);
        Assert.AreEqual(Phase.Failure, round.State);
        Assert.IsFalse(round.TrackContact(3, false));
    }

    [Test]
    public void CancelNeverTriggersAResult()
    {
        var round = new SeedExtractionSession(0);
        Assert.IsFalse(round.TrackContact(9.99, true));
        round.Abort();
        Assert.IsFalse(round.TrackContact(1, true));
        Assert.IsFalse(round.Step(4, true));
        Assert.AreEqual(Phase.Cancelled, round.State);
    }

    [TestCase(0, 1)]
    [TestCase(33, 1)]
    [TestCase(34, 2)]
    [TestCase(66, 2)]
    [TestCase(67, 3)]
    [TestCase(100, 3)]
    public void AnxietyAcceleratesOnlyTheBand(int anxiety, int expected)
    {
        var round = new SeedExtractionSession(anxiety, 42);
        var reference = new SeedExtractionSession(0, 42);
        Assert.AreEqual(expected, round.Multiplier);
        for (int i = 0; i < 12; i++)
        {
            round.Step(1.0 / 120, true);
            for (int j = 0; j < expected; j++) reference.Step(1.0 / 120, true);
        }
        Assert.AreEqual(reference.BandCenter, round.BandCenter, 1e-9);
        Assert.AreEqual(.568, round.Indicator, 1e-9);
        Assert.AreEqual(.1, round.InsideSeconds, 1e-9);
        round.Step(.1, false);
        Assert.AreEqual(.5, round.Indicator, 1e-9);
    }

    [Test]
    public void RandomPathsPauseTurnAndAccelerateButStayReachable()
    {
        bool paused = false, turned = false, accelerated = false;
        var paths = new System.Collections.Generic.HashSet<double>();
        for (int seed = 0; seed < 4; seed++)
        {
            var round = new SeedExtractionSession(100, seed);
            double previous = 0;
            const double edge = SeedExtractionSession.BandWidth * .5;
            for (int frame = 0; frame < 1200; frame++)
            {
                double before = round.BandCenter;
                bool result = round.Step(1.0 / 120, round.Indicator < before);
                Assert.AreEqual(frame == 1199, result);
                double motion = round.BandCenter - before;
                paused |= motion == 0;
                turned |= previous * motion < 0;
                accelerated |= previous != 0 && System.Math.Abs(motion) > System.Math.Abs(previous);
                previous = motion;
                Assert.That(round.BandCenter, Is.InRange(edge, 1 - edge));
                if (frame == 30) paths.Add(round.BandCenter);
            }
            Assert.AreEqual(Phase.Success, round.State);
        }
        Assert.IsTrue(paths.Count > 1 && paused && turned && accelerated);
    }
}
