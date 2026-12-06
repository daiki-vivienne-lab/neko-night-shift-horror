using NUnit.Framework;

public class ParkingLotLightStateTests
{
    [Test]
    public void LightAlternatesAtUnequalIntervals()
    {
        var state = new ParkingLotLightState(3f);
        Assert.That(state.IsLit, Is.True);
        state.Tick(false, 0.9f);
        Assert.That(state.IsLit, Is.False);
        state.Tick(false, 1f);
        Assert.That(state.IsLit, Is.False);
        state.Tick(false, 0.25f);
        Assert.That(state.IsLit, Is.True);
        state.Tick(false, 1.2f);
        Assert.That(state.IsLit, Is.False);
        Assert.That(state.IsComplete, Is.False);
    }

    [Test]
    public void SafeAreaRequiresContinuousDwell()
    {
        var state = new ParkingLotLightState(3f);
        state.Tick(false, 8f);
        Assert.That(state.IsComplete, Is.False);
        state.Tick(true, 2f);
        Assert.That(state.IsComplete, Is.False);
        state.Tick(false, 0.1f);
        state.Tick(true, 1f);
        Assert.That(state.IsComplete, Is.False);
        state.Tick(true, 2f);
        Assert.That(state.IsComplete, Is.True);
    }
}
