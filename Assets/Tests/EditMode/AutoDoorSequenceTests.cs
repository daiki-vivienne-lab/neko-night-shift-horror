using NUnit.Framework;

public class AutoDoorSequenceTests
{
    [Test]
    public void NearbyCatResetsTheOpeningDelay()
    {
        var door = new AutoDoorSequence(1f, 0.5f, 2f, 5f);
        door.Tick(true, 0.75f);
        door.Tick(false, 20f);
        door.Tick(true, 0.75f);
        Assert.That(door.OpenFraction, Is.Zero);
        Assert.That(door.CanResolve, Is.False);
        door.Tick(true, 0.25f);
        door.Tick(true, 0.25f);
        Assert.That(door.OpenFraction, Is.EqualTo(0.5f));
    }

    [Test]
    public void ResolvesOnlyAfterOpeningClosingAndContinuousAbsence()
    {
        var door = new AutoDoorSequence(1f, 0.5f, 2f, 5f);
        door.Tick(true, 5f);
        Assert.That(door.CanResolve, Is.False, "Distance alone cannot skip the door cycle.");
        door.Tick(true, 0.5f);
        Assert.That(door.OpenFraction, Is.EqualTo(1f));
        Assert.That(door.CanResolve, Is.False);
        door.Tick(true, 1.875f);
        Assert.That(door.OpenFraction, Is.EqualTo(1f));
        door.Tick(false, 0.125f);
        door.Tick(false, 0.5f);
        Assert.That(door.OpenFraction, Is.Zero);
        Assert.That(door.CycleComplete, Is.True);
        Assert.That(door.CanResolve, Is.False);
        door.Tick(true, 4f);
        Assert.That(door.CanResolve, Is.False);
        door.Tick(true, 1f);
        Assert.That(door.CanResolve, Is.True);
    }

    [Test]
    public void DoorRemainsClosedBrieflyEvenIfTheAbsenceTimerHasElapsed()
    {
        var door = new AutoDoorSequence(1f, 0.5f, 2f, 3f);
        door.Tick(true, 1f);
        door.Tick(true, 0.5f);
        door.Tick(true, 2f);
        door.Tick(true, 0.5f);
        Assert.That(door.CycleComplete, Is.True);
        Assert.That(door.CanResolve, Is.False);
        door.Tick(true, 0.25f);
        Assert.That(door.CanResolve, Is.True);
    }

    [Test]
    public void OpenDoorSettlesClosedBeforeStartingAnomalousOpening()
    {
        var door = new AutoDoorSequence(1f, 0.5f, 2f, 5f, initialOpenFraction: 1f);
        door.Tick(false, 1f, sensorActive: true);
        Assert.That(door.OpenFraction, Is.EqualTo(1f));
        door.Tick(true, 0.25f);
        Assert.That(door.OpenFraction, Is.EqualTo(0.5f));
        door.Tick(true, 0.25f);
        Assert.That(door.OpenFraction, Is.Zero);
        door.Tick(true, 0.75f);
        Assert.That(door.OpenFraction, Is.Zero);
        door.Tick(true, 0.25f);
        door.Tick(true, 0.25f);
        Assert.That(door.OpenFraction, Is.EqualTo(0.5f));
    }

    [Test]
    public void AnomalousClosingWaitsUntilTheDoorwayIsClear()
    {
        var door = new AutoDoorSequence(1f, 0.5f, 2f, 5f);
        door.Tick(true, 1f);
        door.Tick(true, 0.5f);
        door.Tick(true, 2f);
        door.Tick(false, 1f, doorwayOccupied: true);
        Assert.That(door.OpenFraction, Is.EqualTo(1f));
        Assert.That(door.CycleComplete, Is.False);
        door.Tick(false, 0.5f);
        Assert.That(door.OpenFraction, Is.Zero);
        Assert.That(door.CanResolve, Is.False);
    }
}
