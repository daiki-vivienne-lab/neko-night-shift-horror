using UnityEngine;

public sealed class FridgeSoundAnomaly : PatrolAnomaly
{
    [SerializeField] private AudioClip normalHum;
    [SerializeField] private AudioClip alteredHum;

    private readonly FridgeRepairState repair = new FridgeRepairState();
    private AudioSource source;
    private AudioSource startCue;
    private AudioClip impact;

    internal int StartCuePlayCount { get; private set; }
    internal bool HintVisible => repair.IsHintVisible(Time.time);

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        ConfigureSpatialAudio(source, 0.6f, 4f);
        source.loop = true;
        Play(normalHum);

        var emitter = new GameObject("Fridge start cue");
        emitter.transform.SetParent(transform, false);
        startCue = emitter.AddComponent<AudioSource>();
        ConfigureSpatialAudio(startCue, 3.5f, 16f);
        startCue.volume = 0.85f;
    }

    public override void Begin()
    {
        if (!repair.Begin())
            return;

        if (impact == null)
            impact = MakeStartCue();
        startCue.PlayOneShot(impact);
        StartCuePlayCount++;
        Play(alteredHum);
    }

    internal override void Tick(Vector3 catPosition, float deltaTime)
    {
        repair.ObserveDistance((catPosition - transform.position).sqrMagnitude, Time.time);
    }

    public override bool CanResolve(Vector3 catPosition) =>
        repair.CanRepair((catPosition - transform.position).sqrMagnitude);

    public override void End()
    {
        repair.End();
        Play(normalHum);
    }

    private void Play(AudioClip clip)
    {
        source.clip = clip;
        source.Play();
    }

    private void OnGUI()
    {
        if (HintVisible)
            GUI.Box(new Rect((Screen.width - 210f) / 2f, Screen.height - 64f, 210f, 36f), "右クリックで直す");
    }

    private static void ConfigureSpatialAudio(AudioSource audio, float near, float far)
    {
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.rolloffMode = AudioRolloffMode.Linear;
        audio.minDistance = near;
        audio.maxDistance = far;
    }

    private static AudioClip MakeStartCue()
    {
        const int rate = 24000;
        const float duration = 0.32f;
        var samples = new float[Mathf.RoundToInt(rate * duration)];
        var random = new System.Random(1801);
        float smoothNoise = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float noise = (float)(2d * random.NextDouble() - 1d);
            smoothNoise += 0.22f * (noise - smoothNoise);
            float edge = Mathf.Clamp01(t / 0.002f) * Mathf.Clamp01((duration - t) / 0.03f);
            // Cabinet knock, a short metallic ring, and the rattle of a loose panel.
            float knock = 0.42f * Mathf.Sin(2f * Mathf.PI * 137f * t) * Mathf.Exp(-t / 0.045f);
            float ring = (0.23f * Mathf.Sin(2f * Mathf.PI * 509f * t)
                + 0.13f * Mathf.Sin(2f * Mathf.PI * 893f * t)) * Mathf.Exp(-t / 0.069f);
            float rattle = 0.20f * smoothNoise * Mathf.Exp(-t / 0.040f);
            samples[i] = edge * (knock + ring + rattle);
        }

        var clip = AudioClip.Create("Fridge anomaly start knock", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        Destroy(impact);
    }
}
