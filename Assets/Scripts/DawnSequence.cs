internal sealed class DawnSequence
{
    internal const float TransitionSeconds = 1.4f;

    private float elapsed;
    internal bool HasStarted { get; private set; }
    internal bool ShowEnding => HasStarted && elapsed >= TransitionSeconds;
    internal float Brightness => elapsed / TransitionSeconds;

    internal bool TryStart(bool isDawn)
    {
        if (!isDawn || HasStarted)
            return false;

        HasStarted = true;
        return true;
    }

    internal void Tick(float deltaTime)
    {
        if (HasStarted)
            elapsed = System.Math.Min(elapsed + deltaTime, TransitionSeconds);
    }
}
