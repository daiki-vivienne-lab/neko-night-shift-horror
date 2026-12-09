using System.Collections;
using NUnit.Framework;

// These tests isolate a known anomaly without coupling its start to a patrol lap.
internal sealed class ControlledAnomalyTime
{
    internal const int InOrderSeed = 9;
    private readonly PatrolClock clock;
    private double elapsed;

    internal ControlledAnomalyTime(PatrolClock clock)
    {
        this.clock = clock;
        clock.ConfigureAnomalies(new AnomalySchedule(InOrderSeed, 3, 1, 1, 1, 1), () => elapsed);
    }

    internal IEnumerator BeginNext()
    {
        Assert.That(clock.IsAnomalyActive, Is.False);
        elapsed = clock.NextAnomalyTime;
        yield return null;
        Assert.That(clock.IsAnomalyActive, Is.True);
    }

    internal void Advance(double seconds) => elapsed += seconds;
}
