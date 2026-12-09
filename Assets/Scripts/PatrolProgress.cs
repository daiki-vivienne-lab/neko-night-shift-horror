using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Neko.EditModeTests")]

internal sealed class PatrolProgress
{
    internal const int PointCount = 3;

    internal int NextPoint { get; private set; }

    internal bool TryReach(int point)
    {
        if (point != NextPoint)
            return false;

        NextPoint = (NextPoint + 1) % PointCount;
        return true;
    }
}
