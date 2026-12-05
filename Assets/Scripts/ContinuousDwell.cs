internal sealed class ContinuousDwell
{
    private readonly float duration;
    private float elapsed;

    internal ContinuousDwell(float duration)
    {
        this.duration = duration;
    }

    internal bool IsComplete => elapsed >= duration;

    internal void Update(bool isInside, float deltaTime)
    {
        elapsed = isInside ? elapsed + deltaTime : 0f;
    }

    internal void Reset()
    {
        elapsed = 0f;
    }
}
