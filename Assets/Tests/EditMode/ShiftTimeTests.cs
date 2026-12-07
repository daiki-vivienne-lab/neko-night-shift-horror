using NUnit.Framework;

public class ShiftTimeTests
{
    [TestCase(0, 0)]
    [TestCase(0.49, 0)]
    [TestCase(0.5, 1)]
    [TestCase(30, 60)]
    [TestCase(90, 180)]
    [TestCase(179.99, 359)]
    [TestCase(180, 360)]
    [TestCase(200, 360)]
    public void ClockAdvancesAtConstantRateAndStopsAtDawn(double elapsed, int expectedMinute)
    {
        Assert.That(ShiftTime.MinuteAt(elapsed, 180), Is.EqualTo(expectedMinute));
    }
}
