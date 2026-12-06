using UnityEngine;

public sealed class ParkingLotLightAnomaly : PatrolAnomaly
{
    [SerializeField] private MeshRenderer lampHead;
    [SerializeField] private GameObject safeAreaMarker;
    [SerializeField] private AudioClip outdoorLoop;
    [SerializeField] private Transform listener;
    [SerializeField] private float doorwayZ = -7f;
    [SerializeField, Min(0.01f)] private float outdoorFadeDistance = 0.85f;

    private const float OutdoorVolume = 0.65f;

    [SerializeField, Min(0.01f)] private float dwellSeconds = 3f;

    private ParkingLotLightState state;
    private Light parkingLight;
    private AudioSource ambience;
    private Material lampMaterial;

    internal override bool RequiresInteraction => false;

    private void Awake()
    {
        parkingLight = lampHead.gameObject.AddComponent<Light>();
        parkingLight.type = LightType.Point;
        parkingLight.range = 8f;
        parkingLight.intensity = 2.5f;
        parkingLight.color = new Color(1f, 0.87f, 0.65f);

        lampMaterial = lampHead.material;
        lampMaterial.EnableKeyword("_EMISSION");

        var markerColor = new MaterialPropertyBlock();
        markerColor.SetColor("_Color", new Color(0.35f, 0.75f, 0.48f));
        safeAreaMarker.GetComponent<MeshRenderer>().SetPropertyBlock(markerColor);
        safeAreaMarker.SetActive(false);

        ambience = gameObject.AddComponent<AudioSource>();
        ambience.playOnAwake = false;
        ambience.loop = true;
        ambience.spatialBlend = 1f;
        ambience.rolloffMode = AudioRolloffMode.Linear;
        ambience.minDistance = 4f;
        ambience.maxDistance = 14f;
        UpdateAmbienceVolume();
        ambience.clip = outdoorLoop;
        ambience.Play();
        SetLit(true);
    }

    private void LateUpdate()
    {
        UpdateAmbienceVolume();
    }

    private void UpdateAmbienceVolume()
    {
        ambience.volume = OutdoorVolume * OutdoorAmbienceLevel.AtPosition(listener.position.z, doorwayZ, outdoorFadeDistance);
    }

    public override void Begin()
    {
        state = new ParkingLotLightState(dwellSeconds);
        ambience.mute = true;
        safeAreaMarker.SetActive(true);
        SetLit(true);
    }

    internal override void Tick(Vector3 catPosition, float deltaTime)
    {
        state.Tick(IsSafe(catPosition), deltaTime);
        if (parkingLight.enabled != state.IsLit)
            SetLit(state.IsLit);
    }

    public override bool CanResolve(Vector3 catPosition)
    {
        return state != null && state.IsComplete && IsSafe(catPosition);
    }

    public override void End()
    {
        state = null;
        ambience.mute = false;
        safeAreaMarker.SetActive(false);
        SetLit(true);
    }

    private bool IsSafe(Vector3 catPosition)
    {
        Transform marker = safeAreaMarker.transform;
        Vector3 relative = marker.InverseTransformPoint(catPosition);
        return Mathf.Abs(relative.x) <= 0.5f && Mathf.Abs(relative.z) <= 0.5f &&
            Mathf.Abs(catPosition.y - marker.position.y) <= 0.5f;
    }

    private void SetLit(bool lit)
    {
        parkingLight.enabled = lit;
        lampMaterial.color = lit ? new Color(1f, 0.9f, 0.64f) : new Color(0.16f, 0.15f, 0.13f);
        lampMaterial.SetColor("_EmissionColor", lit ? new Color(1f, 0.67f, 0.24f) : Color.black);
    }

    private void OnDestroy()
    {
        if (lampMaterial != null)
            Destroy(lampMaterial);
    }
}
