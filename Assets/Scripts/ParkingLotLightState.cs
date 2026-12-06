internal sealed class ParkingLotLightState
{
    private static readonly float[] Intervals = { 0.8f, 1.3f, 1.15f, 0.95f, 1.65f, 0.7f };

    private readonly ContinuousDwell dwell;
    private int interval;
    private float elapsed;

    internal ParkingLotLightState(float dwellSeconds)
    {
        dwell = new ContinuousDwell(dwellSeconds);
    }

    internal bool IsLit => interval % 2 == 0;
    internal bool IsComplete => dwell.IsComplete;

    internal void Tick(bool isInSafeArea, float deltaTime)
    {
        dwell.Update(isInSafeArea, deltaTime);
        elapsed += deltaTime;
        while (elapsed >= Intervals[interval])
        {
            elapsed -= Intervals[interval];
            interval = (interval + 1) % Intervals.Length;
        }
    }
}
