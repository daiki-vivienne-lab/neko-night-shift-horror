using NUnit.Framework;

public class MonsterSpawnTimerTests
{
    [Test]
    public void InactiveAnomalyKeepsTheFullIntervalBetweenSpawns()
    {
        var timer = new MonsterSpawnTimer(30, 12, 8);
        Assert.That(timer.Tick(29, false), Is.False);
        Assert.That(timer.CurrentInterval, Is.EqualTo(30));
        Assert.That(timer.Tick(1, false), Is.True);
        Assert.That(timer.Tick(29, false), Is.False);
        Assert.That(timer.Tick(1, false), Is.True);
    }

    [Test]
    public void ActiveAnomalyShortensIntervalAtTheNeglectBoundary()
    {
        var timer = new MonsterSpawnTimer(30, 12, 8);
        Assert.That(timer.Tick(5, false), Is.False);
        Assert.That(timer.Tick(7, true), Is.False, "Inactive time must not count as neglect.");
        Assert.That(timer.CurrentInterval, Is.EqualTo(30));
        Assert.That(timer.Tick(1, true), Is.True, "The shortened interval is already due.");
        Assert.That(timer.CurrentInterval, Is.EqualTo(12));
        Assert.That(timer.Tick(11, true), Is.False);
        Assert.That(timer.Tick(1, true), Is.True);
    }

    [Test]
    public void ClearingAnomalyRestoresFullIntervalAndResetsGracePeriod()
    {
        var timer = new MonsterSpawnTimer(30, 12, 8);
        Assert.That(timer.Tick(8, true), Is.False);
        Assert.That(timer.CurrentInterval, Is.EqualTo(12));
        Assert.That(timer.Tick(4, false), Is.False);
        Assert.That(timer.CurrentInterval, Is.EqualTo(30));
        Assert.That(timer.Tick(7, true), Is.False);
        Assert.That(timer.CurrentInterval, Is.EqualTo(30));
        Assert.That(timer.Tick(1, true), Is.True);
    }
}
