using NUnit.Framework;

public class PatrolProgressTests
{
    [Test]
    public void OnlyTheNextPointCountsAndACompletedLapRequiresResolution()
    {
        var patrol = new PatrolProgress();
        Assert.That(patrol.TryResolveAnomaly(), Is.False);
        Assert.That(patrol.NextPoint, Is.Zero);
        Assert.That(patrol.Phase, Is.Zero);
        Assert.That(patrol.TryReach(2), Is.False);
        Assert.That(patrol.TryReach(-1), Is.False);
        Assert.That(patrol.TryReach(0), Is.True);
        Assert.That(patrol.TryReach(0), Is.False);
        Assert.That(patrol.TryReach(2), Is.False);
        Assert.That(patrol.NextPoint, Is.EqualTo(1));
        Assert.That(patrol.TryReach(1), Is.True);
        Assert.That(patrol.Phase, Is.Zero);
        Assert.That(patrol.TryReach(2), Is.True);
        Assert.That(patrol.IsAnomalyActive, Is.True);
        Assert.That(patrol.Phase, Is.Zero);
        Assert.That(patrol.IsAnomalyResolved(0), Is.False);
        Assert.That(patrol.TryReach(0), Is.False);
        Assert.That(patrol.TryReach(2), Is.False);
        Assert.That(patrol.TryReach(-1), Is.False);
        Assert.That(patrol.TryResolveAnomaly(), Is.True);
        Assert.That(patrol.IsAnomalyResolved(0), Is.True);
        Assert.That(patrol.TryResolveAnomaly(), Is.False);
        Assert.That(patrol.Phase, Is.EqualTo(1));
        Assert.That(patrol.NextPoint, Is.Zero);
        Assert.That(patrol.TryReach(2), Is.False);
        Assert.That(patrol.Phase, Is.EqualTo(1));
    }

    [Test]
    public void FinalResolutionSignalsDawnAndPreventsAnyFurtherProgress()
    {
        var patrol = new PatrolProgress();
        for (int phase = 0; phase < PatrolProgress.FinalPhase; phase++)
        {
            Assert.That(patrol.IsComplete, Is.False);
            for (int point = 0; point < PatrolProgress.PointCount; point++)
                Assert.That(patrol.TryReach(point), Is.True);
            Assert.That(patrol.IsAnomalyActive, Is.True);
            Assert.That(patrol.Phase, Is.EqualTo(phase));
            Assert.That(patrol.TryResolveAnomaly(), Is.True);
            Assert.That(patrol.Phase, Is.EqualTo(phase + 1));
        }

        Assert.That(patrol.IsComplete, Is.True);
        Assert.That(patrol.IsAnomalyActive, Is.False);
        Assert.That(patrol.TryResolveAnomaly(), Is.False);
        Assert.That(patrol.NextPoint, Is.EqualTo(-1));
        for (int point = -1; point < PatrolProgress.PointCount; point++)
            Assert.That(patrol.TryReach(point), Is.False);
        Assert.That(patrol.Phase, Is.EqualTo(PatrolProgress.FinalPhase));
    }
}
