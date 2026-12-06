using NUnit.Framework;

public class OutdoorAmbienceLevelTests
{
    [Test]
    public void AmbienceFadesAcrossTheDoorwayAndClampsAtBothEnds()
    {
        Assert.That(OutdoorAmbienceLevel.AtPosition(-6.9f, -7f, 1f), Is.Zero);
        Assert.That(OutdoorAmbienceLevel.AtPosition(-7f, -7f, 1f), Is.Zero);
        Assert.That(OutdoorAmbienceLevel.AtPosition(-7.25f, -7f, 1f), Is.EqualTo(0.15625f));
        Assert.That(OutdoorAmbienceLevel.AtPosition(-7.5f, -7f, 1f), Is.EqualTo(0.5f));
        Assert.That(OutdoorAmbienceLevel.AtPosition(-8f, -7f, 1f), Is.EqualTo(1f));
        Assert.That(OutdoorAmbienceLevel.AtPosition(-12f, -7f, 1f), Is.EqualTo(1f));
    }
}
