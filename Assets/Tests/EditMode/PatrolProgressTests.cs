using NUnit.Framework;

public class PatrolProgressTests
{
    [Test]
    public void OnlyTheNextPointCountsAndPatrolWrapsAfterALap()
    {
        var patrol = new PatrolProgress();
        for (int lap = 0; lap < 2; lap++)
        {
            Assert.That(patrol.NextPoint, Is.Zero);
            Assert.That(patrol.TryReach(-1), Is.False);
            Assert.That(patrol.TryReach(2), Is.False);
            Assert.That(patrol.TryReach(0), Is.True);
            Assert.That(patrol.TryReach(0), Is.False);
            Assert.That(patrol.NextPoint, Is.EqualTo(1));
            Assert.That(patrol.TryReach(1), Is.True);
            Assert.That(patrol.TryReach(2), Is.True);
        }
        Assert.That(patrol.NextPoint, Is.Zero);
    }
}
