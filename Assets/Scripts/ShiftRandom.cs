using System;
using System.Globalization;

// Separate instances keep each stream independent of input, frames, and other draws.
internal sealed class ShiftRandom
{
    private uint state;

    internal ShiftRandom(int seed, uint stream)
    {
        state = unchecked((uint)seed + 0x9e3779b9u * stream);
        // Mix neighboring seeds before stepping the stream.
        state ^= state >> 16;
        state = unchecked(state * 0x7feb352du);
        state ^= state >> 15;
        state = unchecked(state * 0x846ca68bu);
        state ^= state >> 16;
        if (state == 0)
            state = 0x6d2b79f5u;
    }

    internal double NextUnit()
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state / 4294967296d;
    }

    internal int NextIndex(int count) => (int)(NextUnit() * count);

    internal double Between(double min, double max) => min + NextUnit() * (max - min);

    internal static int ReadSeed(string[] args, Func<int> newSeed)
    {
        for (int i = 0; i + 1 < args.Length; i++)
        {
            if (args[i] == "-shift-seed" &&
                int.TryParse(args[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed))
                return seed;
        }

        return newSeed();
    }
}
