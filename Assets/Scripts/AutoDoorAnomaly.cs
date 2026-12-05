using UnityEngine;

public sealed class AutoDoorAnomaly : PatrolAnomaly
{
    [SerializeField, Min(0.01f)] private float awayRadius = 2.5f;
    [SerializeField, Min(0.01f)] private float triggerDelay = 0.65f;
    [SerializeField, Min(0.01f)] private float slideSeconds = 0.45f;
    [SerializeField, Min(0.01f)] private float holdSeconds = 2f;
    [SerializeField, Min(0.01f)] private float resolveSeconds = 4.5f;
    [SerializeField] private Vector3 closedPosition = new Vector3(0f, 1.3f, -6.65f);

    private Vector3 openPosition;
    private AutoDoorSequence sequence;

    internal override bool RequiresInteraction => false;

    private void Awake()
    {
        openPosition = transform.localPosition;
    }

    public override void Begin()
    {
        sequence = new AutoDoorSequence(triggerDelay, slideSeconds, holdSeconds, resolveSeconds);
        transform.localPosition = closedPosition;
    }

    internal override void Tick(Vector3 catPosition, float deltaTime)
    {
        sequence.Tick(IsAway(catPosition), deltaTime);
        transform.localPosition = Vector3.Lerp(closedPosition, openPosition, sequence.OpenFraction);
    }

    public override bool CanResolve(Vector3 catPosition)
    {
        return sequence != null && sequence.CanResolve && IsAway(catPosition);
    }

    public override void End()
    {
        sequence = null;
        transform.localPosition = openPosition;
    }

    private bool IsAway(Vector3 catPosition)
    {
        Vector3 doorCenter = transform.parent == null ? closedPosition : transform.parent.TransformPoint(closedPosition);
        Vector3 offset = catPosition - doorCenter;
        offset.y = 0f;
        return offset.sqrMagnitude > awayRadius * awayRadius;
    }
}
