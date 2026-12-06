internal static class OutdoorAmbienceLevel
{
    internal static float AtPosition(float z, float doorwayZ, float fadeDistance)
    {
        float fraction = (doorwayZ - z) / fadeDistance;
        fraction = System.Math.Max(0f, System.Math.Min(1f, fraction));
        return fraction * fraction * (3f - 2f * fraction);
    }
}
