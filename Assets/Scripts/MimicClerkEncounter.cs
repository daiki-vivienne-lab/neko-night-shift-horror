using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MimicClerkEncounter : MonoBehaviour
{
    [SerializeField] private Transform playerView;
    [SerializeField] private Transform mimic;
    [SerializeField] private Transform lookTarget;
    [SerializeField] private GameObject revealedFace;
    // Both lines are rasterized in Noto Sans CJK JP to avoid player font fallback.
    [SerializeField] private Texture2D openingLine;
    [SerializeField] private Texture2D reactionLine;
    [SerializeField] private Transform refrigeratedCase;
    [SerializeField] private GameObject caseLighting;
    [SerializeField] private AudioClip caseFault;
    [SerializeField, Min(0.1f)] private float quietSeconds = 2.5f;
    [SerializeField, Min(0.1f)] private float reactionSeconds = 5f;
    [SerializeField, Min(0.1f)] private float faceHoldSeconds = 1.2f;

    private const float OpeningLineSeconds = 4f;
    private const float ReactionDelay = 0.55f;
    private const float RevealDistance = 2f;
    private const float LookDot = 0.94f;
    private const float TurnSeconds = 0.55f;

    private static readonly int SurfaceTint = Shader.PropertyToID("_Color");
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

    private enum Beat { OpeningLine, Quiet, Knock, ReactionLine, WaitingForDiscovery, Discovery }

    private readonly Plane[] discoveryFrustum = new Plane[6];
    private Camera playerCamera;
    private AudioSource knockSource;
    private Light[] caseLights;
    private float[] caseLightIntensities;
    private Renderer[] caseSurfaces;
    private Color[] caseSurfaceTints;
    private MaterialPropertyBlock caseLightProperties;
    private float caseFlickerStartedAt = -1f;
    private Bounds mimicBounds;
    private Beat beat;
    private float nextBeatAt;
    private Quaternion startRotation;
    private Quaternion endRotation;
    private float revealElapsed;

    internal bool RevealStarted { get; private set; }
    internal bool OpeningLineVisible => beat == Beat.OpeningLine && openingLine != null;
    internal bool ReactionLineVisible => beat == Beat.ReactionLine && reactionLine != null;
    internal int KnockPlayCount { get; private set; }

    private void Awake()
    {
        playerCamera = playerView.GetComponent<Camera>();
        mimicBounds = mimic.GetComponentInChildren<Renderer>().bounds;
        foreach (var part in mimic.GetComponentsInChildren<Renderer>())
            mimicBounds.Encapsulate(part.bounds);
        mimic.gameObject.SetActive(false);

        var caseEmitter = new GameObject("Case fault emitter");
        caseEmitter.transform.SetParent(refrigeratedCase, false);
        caseEmitter.transform.localPosition = new Vector3(0.39f, 0.05f, -0.40f);
        knockSource = caseEmitter.AddComponent<AudioSource>();
        FridgeSoundAnomaly.ConfigureSpatialAudio(knockSource, 6f, 23f);
        knockSource.clip = caseFault;
        knockSource.dopplerLevel = 0f;
        knockSource.spread = 0f;
        knockSource.volume = 0.95f;
        caseLights = caseLighting.GetComponentsInChildren<Light>();
        caseLightIntensities = new float[caseLights.Length];
        for (int i = 0; i < caseLights.Length; i++)
            caseLightIntensities[i] = caseLights[i].intensity;
        caseSurfaces = caseLighting.GetComponentsInChildren<Renderer>();
        caseSurfaceTints = new Color[caseSurfaces.Length];
        for (int i = 0; i < caseSurfaces.Length; i++)
            caseSurfaceTints[i] = caseSurfaces[i].sharedMaterial.GetColor(SurfaceTint);
        caseLightProperties = new MaterialPropertyBlock();
        SetCaseLightLevel(1f);

        AdvanceTo(Beat.OpeningLine, OpeningLineSeconds);
    }

    private void OnGUI()
    {
        Texture2D line = OpeningLineVisible ? openingLine : ReactionLineVisible ? reactionLine : null;
        if (line == null)
            return;

        float width = Mathf.Min(line == openingLine ? 480f : 720f, Screen.width * 0.90f);
        float height = width * line.height / line.width;
        float bottomMargin = Mathf.Max(12f, Screen.height * 0.06f);
        var bounds = new Rect((Screen.width - width) * 0.5f, Screen.height - height - bottomMargin, width, height);
        GUI.DrawTexture(bounds, line);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            SceneManager.LoadScene("Title");
            return;
        }

        UpdateCaseLight();

        if (beat != Beat.Discovery)
        {
            UpdateOpening();
            return;
        }

        if (!mimic.gameObject.activeSelf)
            return;

        if (!RevealStarted)
        {
            if (!CanReveal())
                return;

            Vector3 towardPlayer = playerView.position - mimic.position;
            towardPlayer.y = 0f;
            if (towardPlayer.sqrMagnitude <= 0.001f)
                return;

            startRotation = mimic.rotation;
            // The clerk model faces its local negative Z axis.
            endRotation = Quaternion.LookRotation(-towardPlayer);
            RevealStarted = true;
        }

        revealElapsed += Time.deltaTime;
        float progress = Mathf.SmoothStep(0f, 1f, revealElapsed / TurnSeconds);
        mimic.rotation = Quaternion.Slerp(startRotation, endRotation, progress);
        if (revealElapsed >= TurnSeconds + faceHoldSeconds)
            mimic.gameObject.SetActive(false);
        else if (progress >= 0.72f && !revealedFace.activeSelf)
            revealedFace.SetActive(true);
    }

    private void UpdateOpening()
    {
        if (Time.time < nextBeatAt)
            return;

        switch (beat)
        {
            case Beat.OpeningLine:
                AdvanceTo(Beat.Quiet, quietSeconds);
                break;
            case Beat.Quiet:
                knockSource.Play();
                KnockPlayCount++;
                caseFlickerStartedAt = Time.time;
                AdvanceTo(Beat.Knock, ReactionDelay);
                break;
            case Beat.Knock:
                AdvanceTo(Beat.ReactionLine, reactionSeconds);
                break;
            case Beat.ReactionLine:
                AdvanceTo(Beat.WaitingForDiscovery, 0f);
                break;
            case Beat.WaitingForDiscovery:
                // Early visitors can look away or walk back past the shelf before the clerk appears.
                if (!MimicPositionIsWatched())
                {
                    mimic.gameObject.SetActive(true);
                    AdvanceTo(Beat.Discovery, 0f);
                }
                break;
        }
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

    private void AdvanceTo(Beat next, float duration)
    {
        beat = next;
        nextBeatAt = Time.time + duration;
    }

    private bool MimicPositionIsWatched()
    {
        // Leave the occupied spot clear and avoid introducing the clerk in front of the camera.
        Vector3 offset = Vector3.ProjectOnPlane(mimic.position - playerView.position, Vector3.up);
        if (offset.sqrMagnitude < 0.36f)
            return true;

        GeometryUtility.CalculateFrustumPlanes(playerCamera, discoveryFrustum);
        if (!GeometryUtility.TestPlanesAABB(discoveryFrustum, mimicBounds))
            return false;

        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            Vector3 corner = mimicBounds.center + Vector3.Scale(mimicBounds.extents, new Vector3(x, y, z));
            if (HasClearSight(corner))
                return true;
        }

        return HasClearSight(mimicBounds.center);
    }

    private bool CanReveal()
    {
        Vector3 towardTarget = lookTarget.position - playerView.position;
        Vector3 horizontalOffset = Vector3.ProjectOnPlane(towardTarget, Vector3.up);
        return horizontalOffset.sqrMagnitude <= RevealDistance * RevealDistance &&
               Vector3.Dot(playerView.forward, towardTarget.normalized) >= LookDot &&
               HasClearSight(lookTarget.position);
    }

    private bool HasClearSight(Vector3 target)
    {
        // Start beyond the cat capsule so a nearby shelf or wall can occlude the clerk.
        Vector3 origin = playerView.position + 0.18f * (target - playerView.position).normalized;
        return !Physics.Linecast(origin, target, out RaycastHit hit,
                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
               hit.transform == mimic;
    }
}
