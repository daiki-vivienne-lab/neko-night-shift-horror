using UnityEngine;

public sealed class FridgeSoundAnomaly : PatrolAnomaly
{
    [SerializeField] private AudioClip normalHum;
    [SerializeField] private AudioClip alteredHum;

    internal const float DwellSeconds = 3f;
    private const float ResolveRadius = 1.35f;
    private readonly ContinuousDwell dwell = new ContinuousDwell(DwellSeconds);
    private AudioSource source;

    internal override bool RequiresInteraction => false;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 0.6f;
        source.maxDistance = 4f;
        Play(normalHum);
    }

    public override void Begin()
    {
        dwell.Reset();
        Play(alteredHum);
    }

    internal override void Tick(Vector3 catPosition, float deltaTime)
    {
        dwell.Update(IsNear(catPosition), deltaTime);
    }

    public override bool CanResolve(Vector3 catPosition) => dwell.IsComplete && IsNear(catPosition);

    public override void End()
    {
        dwell.Reset();
        Play(normalHum);
    }

    private bool IsNear(Vector3 catPosition)
    {
        return (catPosition - transform.position).sqrMagnitude <= ResolveRadius * ResolveRadius;
    }

    private void Play(AudioClip clip)
    {
        source.clip = clip;
        source.Play();
    }
}
