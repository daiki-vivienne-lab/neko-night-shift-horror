using NUnit.Framework;

public class SeededShiftTests
{
    [Test]
    public void ExplicitSeedIsParsedAndInvalidOrMissingValueFallsBack()
    {
        Assert.That(ShiftRandom.ReadSeed(new[] { "Game.exe", "-shift-seed", "-42" }, () => 3), Is.EqualTo(-42));
        Assert.That(ShiftRandom.ReadSeed(new[] { "Game.exe", "-shift-seed", "oops" }, () => 3), Is.EqualTo(3));
        Assert.That(ShiftRandom.ReadSeed(new[] { "Game.exe", "-shift-seed" }, () => 3), Is.EqualTo(3));
    }

    [Test]
    public void SameSeedRepeatsTypeAndTimingWithNoOverlapOrRepeat()
    {
        var a = new AnomalySchedule(71, 3);
        var b = new AnomalySchedule(71, 3);
        var other = new AnomalySchedule(113, 3);
        Assert.That(a.DueAt, Is.InRange(8d, 14d));
        Assert.That(other.DueAt, Is.Not.EqualTo(a.DueAt));
        Assert.That(other.TryBegin(other.DueAt), Is.True);
        var seen = new bool[3];

        for (int i = 0; i < 3; i++)
        {
            double due = a.DueAt;
            Assert.That(due, Is.EqualTo(b.DueAt));
            Assert.That(a.TryBegin(due - 0.001), Is.False);
            Assert.That(a.TryBegin(due), Is.True);
            Assert.That(b.TryBegin(due), Is.True);
            Assert.That(a.ActiveIndex, Is.EqualTo(b.ActiveIndex));
            if (i == 0)
                Assert.That(a.ActiveIndex, Is.Not.EqualTo(other.ActiveIndex));
            int index = a.ActiveIndex;
            Assert.That(seen[index], Is.False);
            seen[index] = true;
            Assert.That(a.IsResolved(index), Is.False);
            Assert.That(a.TryBegin(due + 30d), Is.False);
            double resolvedAt = due + 30d;
            a.Resolve(resolvedAt);
            b.Resolve(resolvedAt);
            Assert.That(a.IsResolved(index), Is.True);
            if (i < 2)
                Assert.That(a.DueAt - resolvedAt, Is.InRange(9d, 15d));
        }
        Assert.That(a.TryBegin(a.DueAt + 200d), Is.False);
    }

    [Test]
    public void EndingClearsActiveAnomalyWithoutMarkingItResolved()
    {
        var schedule = new AnomalySchedule(17, 3);
        Assert.That(schedule.TryBegin(schedule.DueAt), Is.True);
        int active = schedule.ActiveIndex;
        schedule.End();
        Assert.That(schedule.ActiveIndex, Is.EqualTo(-1));
        Assert.That(schedule.IsResolved(active), Is.False);
        Assert.That(schedule.TryBegin(schedule.DueAt + 200d), Is.False);
    }

    [Test]
    public void LocationAndIntervalStreamsDoNotConsumeOneAnothersDraws()
    {
        var positions = new ShiftRandom(17, 3);
        var replayPositions = new ShiftRandom(17, 3);
        var intervals = new ShiftRandom(17, 4);
        var replayIntervals = new ShiftRandom(17, 4);
        for (int i = 0; i < 12; i++)
            Assert.That(positions.NextIndex(3), Is.EqualTo(replayPositions.NextIndex(3)));
        for (int i = 0; i < 12; i++)
        {
            positions.NextIndex(3);
            Assert.That(intervals.Between(0.9d, 1.1d), Is.EqualTo(replayIntervals.Between(0.9d, 1.1d)));
        }
    }

    [Test]
    public void JitterDrawsOncePerSpawnAndKeepsPairedNeglectThresholds()
    {
        int draws = 0;
        var timer = new MonsterSpawnTimer(30, 12, 8, () => ++draws == 1 ? 0.9d : 1.1d);
        Assert.That(timer.CurrentInterval, Is.EqualTo(27d).Within(0.00001d));
        Assert.That(timer.Tick(8d, true), Is.False);
        Assert.That(timer.CurrentInterval, Is.EqualTo(10.8d).Within(0.00001d));
        Assert.That(timer.Tick(1d, false), Is.False);
        Assert.That(timer.CurrentInterval, Is.EqualTo(27d).Within(0.00001d));
        Assert.That(draws, Is.EqualTo(1));
        Assert.That(timer.Tick(18d, false), Is.True);
        Assert.That(draws, Is.EqualTo(2));
        Assert.That(timer.CurrentInterval, Is.EqualTo(33d).Within(0.00001d));
    }
}
