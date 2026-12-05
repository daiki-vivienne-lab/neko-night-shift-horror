using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Neko.EditModeTests")]

internal sealed class PatrolProgress
{
    internal const int PointCount = 3;
    internal const int FinalPhase = 3;

    internal int Phase { get; private set; }
    internal int NextPoint { get; private set; }
    internal bool IsComplete => Phase == FinalPhase;
    internal bool IsAnomalyActive => !IsComplete && NextPoint == -1;

    internal bool TryReach(int point)
    {
        if (NextPoint < 0 || point != NextPoint)
            return false;

        NextPoint++;
        if (NextPoint == PointCount)
            NextPoint = -1;
        return true;
    }

    internal bool TryResolveAnomaly()
    {
        if (!IsAnomalyActive)
            return false;

        Phase++;
        NextPoint = IsComplete ? -1 : 0;
        return true;
    }

    internal bool IsAnomalyResolved(int phase) => phase >= 0 && phase < Phase;
}
