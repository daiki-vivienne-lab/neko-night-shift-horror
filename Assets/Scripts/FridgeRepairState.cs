internal sealed class FridgeRepairState
{
    internal const float RepairRadius = 1.35f;
    private const float HintSeconds = 3f;

    private bool active;
    private bool hintShown;
    private float hintUntil;

    internal bool Begin()
    {
        if (active)
            return false;

        active = true;
        return true;
    }

    internal bool CanRepair(float distanceSquared) =>
        active && distanceSquared <= RepairRadius * RepairRadius;

    internal void ObserveDistance(float distanceSquared, float now)
    {
        if (!CanRepair(distanceSquared))
        {
            hintUntil = 0f;
            return;
        }

        if (!hintShown)
        {
            hintShown = true;
            hintUntil = now + HintSeconds;
        }
    }

    internal bool IsHintVisible(float now) => active && now < hintUntil;

    internal void End()
    {
        active = false;
        hintUntil = 0f;
    }
}
