using UnityEngine;

public sealed class AutoDoorAnomaly : PatrolAnomaly
{
    [SerializeField, Min(0.01f)] private float awayRadius = 2.5f;
    [SerializeField, Min(0.01f)] private float triggerDelay = 0.65f;
    [SerializeField, Min(0.01f)] private float slideSeconds = 0.45f;
    [SerializeField, Min(0.01f)] private float holdSeconds = 2f;
    [SerializeField, Min(0.01f)] private float resolveSeconds = 4.5f;
    [SerializeField, Min(0.01f)] private float sensorRadius = 1.8f;
    [SerializeField] private Transform cat;
    [SerializeField] private Vector3 openPosition = new Vector3(2.9f, 1.3f, -6.65f);

    private Vector3 closedPosition;
    private float openFraction;
    private AutoDoorSequence sequence;

    internal override bool RequiresInteraction => false;

    private void Awake()
    {
        closedPosition = transform.localPosition;
    }

    private void LateUpdate()
    {
        if (sequence != null)
            return;

        Vector3 offset = OffsetFromEntrance(cat.position);
        bool open = IsNear(offset) || IsInDoorway(offset);
        SetOpening(Mathf.MoveTowards(openFraction, open ? 1f : 0f, Time.deltaTime / slideSeconds));
    }

    public override void Begin()
    {
        sequence = new AutoDoorSequence(triggerDelay, slideSeconds, holdSeconds, resolveSeconds, openFraction);
    }

    internal override void Tick(Vector3 catPosition, float deltaTime)
    {
        Vector3 offset = OffsetFromEntrance(catPosition);
        sequence.Tick(IsAway(offset), deltaTime, IsInDoorway(offset), IsNear(offset));
        SetOpening(sequence.OpenFraction);
    }

    public override bool CanResolve(Vector3 catPosition)
    {
        return sequence != null && sequence.CanResolve && IsAway(OffsetFromEntrance(catPosition));
    }

    public override void End()
    {
        sequence = null;
    }

    private void SetOpening(float fraction)
    {
        openFraction = fraction;
        transform.localPosition = Vector3.Lerp(closedPosition, openPosition, fraction);
    }

    private bool IsNear(Vector3 offset) => offset.sqrMagnitude <= sensorRadius * sensorRadius;
    private bool IsAway(Vector3 offset) => offset.sqrMagnitude > awayRadius * awayRadius;

    private static bool IsInDoorway(Vector3 offset)
    {
        return Mathf.Abs(offset.x) <= 1.5f && Mathf.Abs(offset.z) <= 0.55f;
    }

    private Vector3 OffsetFromEntrance(Vector3 catPosition)
    {
        Vector3 doorCenter = transform.parent == null ? closedPosition : transform.parent.TransformPoint(closedPosition);
        Vector3 offset = catPosition - doorCenter;
        offset.y = 0f;
        return offset;
    }
}
