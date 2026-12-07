using System;

internal static class ShiftTime
{
    internal const int DawnMinute = 6 * 60;

    internal static int MinuteAt(double elapsedSeconds, double shiftDurationSeconds)
    {
        if (elapsedSeconds <= 0)
            return 0;
        if (elapsedSeconds >= shiftDurationSeconds)
            return DawnMinute;
        return Math.Min(DawnMinute - 1, (int)(DawnMinute * elapsedSeconds / shiftDurationSeconds));
    }
}
