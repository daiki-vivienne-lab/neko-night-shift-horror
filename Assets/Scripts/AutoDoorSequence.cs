internal sealed class AutoDoorSequence
{
    private enum Stage { Waiting, Opening, Holding, Closing, Closed }

    private const float ClosedConfirmationSeconds = 0.25f;
    private readonly float triggerDelay;
    private readonly float slideSeconds;
    private readonly float holdSeconds;
    private readonly ContinuousDwell away;
    private Stage stage;
    private float elapsed;

    internal AutoDoorSequence(float triggerDelay, float slideSeconds, float holdSeconds, float resolveSeconds)
    {
        this.triggerDelay = triggerDelay;
        this.slideSeconds = slideSeconds;
        this.holdSeconds = holdSeconds;
        away = new ContinuousDwell(resolveSeconds);
    }

    internal float OpenFraction { get; private set; }
    internal bool CycleComplete => stage == Stage.Closed;
    internal bool CanResolve => CycleComplete && elapsed >= ClosedConfirmationSeconds && away.IsComplete;

    internal void Tick(bool isAway, float deltaTime)
    {
        away.Update(isAway, deltaTime);
        elapsed += deltaTime;
        switch (stage)
        {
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
                OpenFraction = System.Math.Max(1f - elapsed / slideSeconds, 0f);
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
