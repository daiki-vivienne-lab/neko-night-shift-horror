using UnityEngine;

public sealed class PrototypeCaseFault : MonoBehaviour
{
    [SerializeField] private Transform refrigeratedCase;
    [SerializeField] private AudioClip caseFault;
    [SerializeField] private float fullVolumeDistance = 6f;
    [SerializeField] private float audibleDistance = 23f;

    // Seconds after the knock. The first and fourth short outages start more than one second apart.
    private const float FirstBlinkStart = 0.10f;
    private const float FirstBlinkEnd = 0.28f;
    private const float SecondBlinkStart = 0.56f;
    private const float SecondBlinkEnd = 0.82f;
    private const float ThirdBlinkStart = 1.03f;
    private const float ThirdBlinkEnd = 1.27f;
    private const float FourthBlinkStart = 1.56f;
    private const float FourthBlinkEnd = 1.78f;
    private const float BlackoutStart = 3.98f;
    private const float BlackoutEnd = 5.68f;
    private const float UnpoweredCaseLight = 0.02f;
    private static readonly int SurfaceTint = Shader.PropertyToID("_Color");

    private AudioSource knockSource;
    private Light[] caseLights;
    private float[] caseLightIntensities;
    private Renderer[] caseSurfaces;
    private Color[] caseSurfaceTints;
    private MaterialPropertyBlock caseLightProperties;
    private float caseFlickerStartedAt = -1f;

    internal int PlayCount { get; private set; }

    private void Awake()
    {
        var caseEmitter = new GameObject("Case fault emitter");
        caseEmitter.transform.SetParent(refrigeratedCase, false);
        caseEmitter.transform.localPosition = new Vector3(0.39f, 0.05f, -0.40f);
        knockSource = caseEmitter.AddComponent<AudioSource>();
        FridgeSoundAnomaly.ConfigureSpatialAudio(knockSource, fullVolumeDistance, audibleDistance);
        knockSource.clip = caseFault;
        knockSource.dopplerLevel = 0f;
        knockSource.spread = 0f;
        knockSource.volume = 0.95f;
        caseLights = GetComponentsInChildren<Light>();
        caseLightIntensities = new float[caseLights.Length];
        for (int i = 0; i < caseLights.Length; i++)
            caseLightIntensities[i] = caseLights[i].intensity;
        caseSurfaces = GetComponentsInChildren<Renderer>();
        caseSurfaceTints = new Color[caseSurfaces.Length];
        for (int i = 0; i < caseSurfaces.Length; i++)
            caseSurfaceTints[i] = caseSurfaces[i].sharedMaterial.GetColor(SurfaceTint);
        caseLightProperties = new MaterialPropertyBlock();
        SetCaseLightLevel(1f);
    }

    internal void Play()
    {
        if (PlayCount != 0)
            return;

        knockSource.Play();
        PlayCount++;
        caseFlickerStartedAt = Time.time;
    }

    private void Update()
    {
        UpdateCaseLight();
    }

    private void UpdateCaseLight()
    {
        if (caseFlickerStartedAt < 0f)
            return;

        float elapsed = Time.time - caseFlickerStartedAt;
        bool unpowered = (elapsed >= FirstBlinkStart && elapsed < FirstBlinkEnd) ||
                         (elapsed >= SecondBlinkStart && elapsed < SecondBlinkEnd) ||
                         (elapsed >= ThirdBlinkStart && elapsed < ThirdBlinkEnd) ||
                         (elapsed >= FourthBlinkStart && elapsed < FourthBlinkEnd) ||
                         (elapsed >= BlackoutStart && elapsed < BlackoutEnd);
        SetCaseLightLevel(unpowered ? UnpoweredCaseLight : 1f);
        if (elapsed >= BlackoutEnd)
            caseFlickerStartedAt = -1f;
    }

    private void SetCaseLightLevel(float level)
    {
        for (int i = 0; i < caseLights.Length; i++)
            caseLights[i].intensity = caseLightIntensities[i] * level;
        for (int i = 0; i < caseSurfaces.Length; i++)
        {
            Color tint = caseSurfaceTints[i];
            tint.a *= level;
            caseSurfaces[i].GetPropertyBlock(caseLightProperties);
            caseLightProperties.SetColor(SurfaceTint, tint);
            caseSurfaces[i].SetPropertyBlock(caseLightProperties);
        }
    }
}
