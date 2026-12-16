using UnityEngine;

public sealed class FridgeSoundAnomaly : PatrolAnomaly
{
    [SerializeField] private AudioClip normalHum;
    [SerializeField] private AudioClip alteredHum;

    private readonly FridgeRepairState repair = new FridgeRepairState();
    private AudioSource source;
    private AudioSource startCue;
    private AudioClip impact;
    private AudioSource directionalAlert;
    private bool alertEnabled;
    private float nextAlertTime;

    private const float AlertDelay = 0.65f;
    private const float AlertInterval = 1.6f;
    private const float AlertReentryMargin = 0.35f;

    internal int StartCuePlayCount { get; private set; }
    internal int AlertPlayCount { get; private set; }
    internal bool AlertEnabled => alertEnabled;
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

        var alertEmitter = new GameObject("Fridge directional alert");
        alertEmitter.transform.SetParent(transform, false);
        directionalAlert = alertEmitter.AddComponent<AudioSource>();
        ConfigureSpatialAudio(directionalAlert, startCue.minDistance, startCue.maxDistance);
        directionalAlert.volume = 0.42f;
    }

    public override void Begin()
    {
        if (!repair.Begin())
            return;

        if (impact == null)
            impact = MakeStartCue();
        startCue.PlayOneShot(impact);
        StartCuePlayCount++;
        alertEnabled = true;
        nextAlertTime = Time.time + AlertDelay;
        Play(alteredHum);
    }

    internal override void Tick(Vector3 catPosition, float deltaTime)
    {
        float distanceSquared = (catPosition - transform.position).sqrMagnitude;
        repair.ObserveDistance(distanceSquared, Time.time);
        UpdateAlert(distanceSquared);
    }

    public override bool CanResolve(Vector3 catPosition) =>
        repair.CanRepair((catPosition - transform.position).sqrMagnitude);

    public override void End()
    {
        repair.End();
        alertEnabled = false;
        directionalAlert.Stop();
        Play(normalHum);
    }

    private void UpdateAlert(float distanceSquared)
    {
        float humRange = source.maxDistance;
        if (distanceSquared <= humRange * humRange)
        {
            if (alertEnabled)
                directionalAlert.Stop();
            alertEnabled = false;
            return;
        }

        if (!alertEnabled)
        {
            float resumeDistance = humRange + AlertReentryMargin;
            if (distanceSquared < resumeDistance * resumeDistance)
                return;

            alertEnabled = true;
            nextAlertTime = Time.time + AlertDelay;
        }

        if (Time.time < nextAlertTime)
            return;

        if (directionalAlert.clip == null)
            directionalAlert.clip = MakeDirectionalAlert();
        directionalAlert.Play();
        AlertPlayCount++;
        nextAlertTime = Time.time + AlertInterval;
    }

    private static AudioClip MakeDirectionalAlert()
    {
        const int rate = 24000;
        const float length = 0.24f;
        var samples = new float[Mathf.RoundToInt(rate * length)];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            bool second = t >= 0.13f;
            float age = second ? t - 0.13f : t;
            if (age >= 0.085f)
                continue;

            float envelope = Mathf.Clamp01(age / 0.008f)
                * Mathf.Clamp01((0.085f - age) / 0.02f);
            float frequency = second ? 790f : 960f;
            float phase = 2f * Mathf.PI * frequency * age;
            samples[i] = envelope * (0.50f * Mathf.Sin(phase) + 0.12f * Mathf.Sin(2f * phase));
        }

        var clip = AudioClip.Create("Fridge directional warning", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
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

    internal static void ConfigureSpatialAudio(AudioSource audio, float near, float far)
    {
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.rolloffMode = AudioRolloffMode.Linear;
        audio.minDistance = near;
        audio.maxDistance = far;
    }

    internal static AudioClip MakeStartCue()
    {
        const int rate = 24000;
        const float duration = 0.36f;
        var samples = new float[Mathf.RoundToInt(rate * duration)];
        var random = new System.Random(1801);
        float lowNoise = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float noise = (float)(2d * random.NextDouble() - 1d);
            lowNoise += 0.18f * (noise - lowNoise);

            // The loose metal catches first, then the weight of the panel lands.
            float landing = t - 0.047f;
            float metalCatch = 0.18f * Resonance(t, 317f, 0.024f)
                + 0.12f * Resonance(t, 733f, 0.018f)
                + 0.10f * Resonance(t, 1217f, 0.022f)
                + 0.06f * Resonance(t, 2311f, 0.017f);
            float body = 0.31f * Resonance(landing, 83f, 0.057f)
                + 0.20f * Resonance(landing, 151f, 0.048f)
                + 0.11f * Resonance(landing, 267f, 0.052f);
            float panel = 0.17f * Resonance(landing, 619f, 0.048f)
                + 0.13f * Resonance(landing, 1039f, 0.041f)
                + 0.08f * Resonance(landing, 1747f, 0.028f);
            float rattle = (noise - lowNoise) * (0.17f * ImpactEnvelope(t, 0.007f)
                + 0.19f * ImpactEnvelope(landing, 0.010f)
                + 0.14f * ImpactEnvelope(t - 0.081f, 0.006f)
                + 0.10f * ImpactEnvelope(t - 0.109f, 0.005f)
                + 0.06f * ImpactEnvelope(t - 0.142f, 0.004f));
            float tail = Mathf.Clamp01((duration - t) / 0.025f);
            samples[i] = tail * (metalCatch + body + panel + rattle);
        }

        var clip = AudioClip.Create("Fridge anomaly start knock", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float Resonance(float time, float frequency, float decay) =>
        Mathf.Sin(2f * Mathf.PI * frequency * time) * ImpactEnvelope(time, decay);

    private static float ImpactEnvelope(float time, float decay) =>
        time <= 0f ? 0f : Mathf.Clamp01(time / 0.0015f) * Mathf.Exp(-time / decay);

    private void OnDestroy()
    {
        Destroy(impact);
        if (directionalAlert != null)
            Destroy(directionalAlert.clip);
    }
}
