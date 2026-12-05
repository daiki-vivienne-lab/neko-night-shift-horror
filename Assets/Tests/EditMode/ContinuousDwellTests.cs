using NUnit.Framework;

public class ContinuousDwellTests
{
    [Test]
    public void RequiresThreeContinuousSecondsAndResetsOnExit()
    {
        var dwell = new ContinuousDwell(3f);
        dwell.Update(true, 2f);
        Assert.That(dwell.IsComplete, Is.False);
        dwell.Update(false, 5f);
        Assert.That(dwell.IsComplete, Is.False);
        dwell.Update(true, 1f);
        Assert.That(dwell.IsComplete, Is.False);
        dwell.Update(true, 2f);
        Assert.That(dwell.IsComplete, Is.True);
        dwell.Reset();
        Assert.That(dwell.IsComplete, Is.False);
    }
}
