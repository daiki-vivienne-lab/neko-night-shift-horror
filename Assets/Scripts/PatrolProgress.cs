using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Neko.EditModeTests")]

internal sealed class PatrolProgress
{
    internal const int PointCount = 3;
    internal const int FinalPhase = 3;

    internal int Phase { get; private set; }
    internal int NextPoint { get; private set; }
    internal bool IsComplete => Phase == FinalPhase;

    internal bool TryReach(int point)
    {
        if (IsComplete || point != NextPoint)
            return false;

        NextPoint++;
        if (NextPoint == PointCount)
        {
            Phase++;
            NextPoint = IsComplete ? -1 : 0;
        }
        return true;
    }
}
