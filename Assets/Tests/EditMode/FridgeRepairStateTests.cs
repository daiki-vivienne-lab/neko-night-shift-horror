using NUnit.Framework;

public class FridgeRepairStateTests
{
    [Test]
    public void RepairRequiresAnActiveAnomalyAndInclusiveNearRange()
    {
        var state = new FridgeRepairState();
        float boundary = FridgeRepairState.RepairRadius * FridgeRepairState.RepairRadius;
        Assert.That(state.CanRepair(0f), Is.False);
        Assert.That(state.Begin(), Is.True);
        Assert.That(state.Begin(), Is.False, "The start cue must not replay while active.");
        Assert.That(state.CanRepair(boundary), Is.True);
        Assert.That(state.CanRepair(boundary + 0.001f), Is.False);
        state.End();
        Assert.That(state.CanRepair(0f), Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void HintAppearsOnceAndEndsOnLeavingOrTimeout(bool leaveEarly)
    {
        var state = new FridgeRepairState();
        state.ObserveDistance(0f, 1f);
        Assert.That(state.IsHintVisible(1f), Is.False);
        state.Begin();
        state.ObserveDistance(4f, 2f);
        Assert.That(state.IsHintVisible(2f), Is.False);
        state.ObserveDistance(0f, 3f);
        Assert.That(state.IsHintVisible(3f), Is.True);
        if (leaveEarly)
        {
            state.ObserveDistance(4f, 4f);
            Assert.That(state.IsHintVisible(4f), Is.False);
        }
        else
        {
            state.ObserveDistance(0f, 5.9f);
            Assert.That(state.IsHintVisible(5.9f), Is.True);
            Assert.That(state.IsHintVisible(6f), Is.False);
        }

        state.ObserveDistance(0f, 7f);
        Assert.That(state.IsHintVisible(7f), Is.False);
        state.End();
        Assert.That(state.Begin(), Is.True);
        state.ObserveDistance(0f, 8f);
        Assert.That(state.IsHintVisible(8f), Is.False);
    }
}
