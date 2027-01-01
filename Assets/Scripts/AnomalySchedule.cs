internal sealed class AnomalySchedule
{
    private readonly int[] order;
    private readonly bool[] resolved;
    private readonly ShiftRandom timing;
    private readonly double minGap;
    private readonly double maxGap;
    private double dueAt;
    private int next;
    private bool ended;

    internal int ActiveIndex { get; private set; } = -1;
    internal double DueAt => dueAt;

    internal AnomalySchedule(int seed, int count, double firstMin = 8d, double firstMax = 14d,
        double minGap = 9d, double maxGap = 15d)
    {
        this.minGap = minGap;
        this.maxGap = maxGap;
        order = new int[count];
        resolved = new bool[count];
        for (int i = 0; i < count; i++)
            order[i] = i;

        var types = new ShiftRandom(seed, 1);
        for (int i = count - 1; i > 0; i--)
        {
            int other = types.NextIndex(i + 1);
            (order[i], order[other]) = (order[other], order[i]);
        }

        timing = new ShiftRandom(seed, 2);
        dueAt = timing.Between(firstMin, firstMax);
    }

    internal bool TryBegin(double elapsedSeconds)
    {
        if (ended || ActiveIndex >= 0 || next == order.Length || elapsedSeconds < dueAt)
            return false;

        ActiveIndex = order[next++];
        return true;
    }

    internal void Resolve(double elapsedSeconds)
    {
        resolved[ActiveIndex] = true;
        ActiveIndex = -1;
        if (next < order.Length)
            dueAt = elapsedSeconds + timing.Between(minGap, maxGap);
    }

    internal bool IsResolved(int index) => index >= 0 && index < resolved.Length && resolved[index];

    internal void End()
    {
        ended = true;
        ActiveIndex = -1;
    }
}
