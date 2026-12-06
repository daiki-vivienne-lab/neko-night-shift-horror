internal sealed class AutoDoorSequence
{
    private enum Stage { Settling, Waiting, Opening, Holding, Closing, Closed }

    private const float ClosedConfirmationSeconds = 0.25f;
    private readonly float triggerDelay;
    private readonly float slideSeconds;
    private readonly float holdSeconds;
    private readonly ContinuousDwell away;
    private Stage stage;
    private float elapsed;

    internal AutoDoorSequence(float triggerDelay, float slideSeconds, float holdSeconds, float resolveSeconds,
        float initialOpenFraction = 0f)
    {
        this.triggerDelay = triggerDelay;
        this.slideSeconds = slideSeconds;
        this.holdSeconds = holdSeconds;
        away = new ContinuousDwell(resolveSeconds);
        OpenFraction = initialOpenFraction;
        stage = initialOpenFraction > 0f ? Stage.Settling : Stage.Waiting;
    }

    internal float OpenFraction { get; private set; }
    internal bool CycleComplete => stage == Stage.Closed;
    internal bool CanResolve => CycleComplete && elapsed >= ClosedConfirmationSeconds && away.IsComplete;

    internal void Tick(bool isAway, float deltaTime, bool doorwayOccupied = false, bool sensorActive = false)
    {
        away.Update(isAway, deltaTime);
        elapsed += deltaTime;
        switch (stage)
        {
            case Stage.Settling:
                OpenFraction = sensorActive || doorwayOccupied
                    ? System.Math.Min(OpenFraction + deltaTime / slideSeconds, 1f)
                    : System.Math.Max(OpenFraction - deltaTime / slideSeconds, 0f);
                if (OpenFraction == 0f)
                    Advance(Stage.Waiting);
                break;
            case Stage.Waiting:
                if (!isAway)
                    elapsed = 0f;
                else if (elapsed >= triggerDelay)
                    Advance(Stage.Opening);
                break;
            case Stage.Opening:
                OpenFraction = System.Math.Min(elapsed / slideSeconds, 1f);
                if (OpenFraction == 1f)
                    Advance(Stage.Holding);
                break;
            case Stage.Holding:
                if (elapsed >= holdSeconds)
                    Advance(Stage.Closing);
                break;
            case Stage.Closing:
                OpenFraction = doorwayOccupied
                    ? System.Math.Min(OpenFraction + deltaTime / slideSeconds, 1f)
                    : System.Math.Max(OpenFraction - deltaTime / slideSeconds, 0f);
                if (OpenFraction == 0f)
                    Advance(Stage.Closed);
                break;
        }
    }

    private void Advance(Stage next)
    {
        stage = next;
        elapsed = 0f;
    }
}
