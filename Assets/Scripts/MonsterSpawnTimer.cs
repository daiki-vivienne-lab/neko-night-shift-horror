using System;

internal sealed class MonsterSpawnTimer
{
    private readonly double normalInterval;
    private readonly double neglectedInterval;
    private readonly double neglectDelay;
    private readonly Func<double> nextMultiplier;
    private double intervalMultiplier;
    private double sinceSpawn;
    private double activeAnomalyTime;

    internal MonsterSpawnTimer(double normalInterval, double neglectedInterval, double neglectDelay,
        Func<double> nextMultiplier = null)
    {
        if (normalInterval <= 0)
            throw new ArgumentOutOfRangeException(nameof(normalInterval));
        if (neglectedInterval <= 0 || neglectedInterval >= normalInterval)
            throw new ArgumentOutOfRangeException(nameof(neglectedInterval));
        if (neglectDelay <= 0)
            throw new ArgumentOutOfRangeException(nameof(neglectDelay));

        this.normalInterval = normalInterval;
        this.neglectedInterval = neglectedInterval;
        this.neglectDelay = neglectDelay;
        this.nextMultiplier = nextMultiplier;
        intervalMultiplier = nextMultiplier?.Invoke() ?? 1d;
    }

    internal bool IsAccelerated => activeAnomalyTime >= neglectDelay;
    internal double CurrentInterval => (IsAccelerated ? neglectedInterval : normalInterval) * intervalMultiplier;

    internal bool Tick(double deltaSeconds, bool anomalyActive)
    {
        sinceSpawn += deltaSeconds;
        activeAnomalyTime = anomalyActive ? activeAnomalyTime + deltaSeconds : 0d;
        if (sinceSpawn < CurrentInterval)
            return false;

        sinceSpawn = 0d;
        intervalMultiplier = nextMultiplier?.Invoke() ?? 1d;
        return true;
    }
}
