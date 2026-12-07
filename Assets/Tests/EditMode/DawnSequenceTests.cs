using NUnit.Framework;

public class DawnSequenceTests
{
    [Test]
    public void DawnStartsOnceAndRevealsEndingOnlyAfterTheTransition()
    {
        var dawn = new DawnSequence();
        Assert.That(dawn.TryStart(false), Is.False);
        dawn.Tick(10f);
        Assert.That(dawn.Brightness, Is.Zero);
        Assert.That(dawn.ShowEnding, Is.False);

        Assert.That(dawn.TryStart(true), Is.True);
        dawn.Tick(DawnSequence.TransitionSeconds / 2f);
        Assert.That(dawn.Brightness, Is.EqualTo(0.5f));
        Assert.That(dawn.ShowEnding, Is.False);
        Assert.That(dawn.TryStart(true), Is.False);

        dawn.Tick(DawnSequence.TransitionSeconds);
        Assert.That(dawn.Brightness, Is.EqualTo(1f));
        Assert.That(dawn.ShowEnding, Is.True);
        Assert.That(dawn.TryStart(true), Is.False);
        Assert.That(dawn.Brightness, Is.EqualTo(1f));
    }
}
