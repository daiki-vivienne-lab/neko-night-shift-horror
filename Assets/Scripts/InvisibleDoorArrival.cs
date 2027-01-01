using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class InvisibleDoorArrival : MonoBehaviour
{
    [SerializeField] private CatController cat;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PrototypeCaseFault caseFault;
    [SerializeField] private Transform clerkWorkArm;
    [SerializeField] private Transform glimpse;
    [SerializeField] private Texture2D openingLine;
    [SerializeField] private Texture2D returnObjective;
    [SerializeField] private PrototypeToyTask toyTask;
    [SerializeField] private Transform checkout;
    [SerializeField] private Transform leftDoor;
    [SerializeField] private Transform rightDoor;
    [SerializeField] private GameObject footprintTemplate;

    private enum Beat { Opening, WaitingForGlimpse, Glimpse, Retreat, InspectBehindCase, ReturnToCheckout, Task }

    private static readonly Vector3[] RetreatPath = {
        new Vector3(3.97f, 0f, 6.48f), new Vector3(3.97f, 0f, 9.86f),
        new Vector3(2.45f, 0f, 9.86f)
    };
    private const float TaskReadingTime = 0.95f;
    private const float FirstStepTime = 0.48f;
    private const float StepInterval = 0.38f;
    private const float GuideSeconds = 0.36f;
    private const float FootprintHoldSeconds = 4.5f;
    private const float FootprintFadeSeconds = 1.8f;
    private static readonly int FootprintTint = Shader.PropertyToID("_Color");
    private static readonly Vector3[] FootprintTrail = {
        new Vector3(-1.48f, 0.012f, -2.35f), new Vector3(-1.00f, 0.012f, -2.14f),
        new Vector3(-0.36f, 0.012f, -1.93f), new Vector3(0.22f, 0.012f, -1.64f),
        new Vector3(0.75f, 0.012f, -1.30f), new Vector3(1.28f, 0.012f, -0.99f)
    };

    private Beat beat;
    private float startedAt;
    private float retreatAt = -1f;
    private int retreatPoint;
    private float arrivalAt = -1f;
    private float taskStartedAt;
    private float initialToyDistance;
    private Vector3 initialGaze;
    private Vector3 closedLeft;
    private Vector3 closedRight;
    private AudioSource steps;
    private AudioClip wetStep;

    internal int FootprintCount { get; private set; }
    internal int FootstepPlayCount { get; private set; }
    internal int GuideCount { get; private set; }
    internal bool ArrivalStarted => arrivalAt >= 0f;
    internal bool ReturnObjectiveVisible => beat == Beat.ReturnToCheckout && returnObjective != null;
    internal bool WaitingForBehindInspection => beat == Beat.InspectBehindCase;

    private void Awake()
    {
        startedAt = Time.time;
        closedLeft = leftDoor.localPosition;
        closedRight = rightDoor.localPosition;
        glimpse.gameObject.SetActive(false);
        var source = new GameObject("Wet steps");
        source.transform.SetParent(transform, false);
        steps = source.AddComponent<AudioSource>();
        FridgeSoundAnomaly.ConfigureSpatialAudio(steps, 1.4f, 12f);
        steps.volume = 0.75f;
        wetStep = CreateWetStep();
    }

    private void OnDisable()
    {
        if (cat != null && GuideCount > 0 && FootprintCount == 0)
            cat.InputSuppressed = false;
    }

    private void OnDestroy()
    {
        if (wetStep != null)
            Destroy(wetStep);
    }

    private void OnGUI()
    {
        Texture2D line = ReturnObjectiveVisible ? returnObjective : Time.time - startedAt < 4f ? openingLine : null;
        if (line == null)
            return;

        float width = Mathf.Min(ReturnObjectiveVisible ? 250f : 480f, Screen.width * 0.90f);
        float height = width * line.height / line.width;
        float bottom = Screen.height * (ReturnObjectiveVisible ? 0.89f : 0.94f);
        GUI.DrawTexture(new Rect((Screen.width - width) * 0.5f, bottom - height, width, height), line);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            SceneManager.LoadScene("Title");
            return;
        }

        clerkWorkArm.localRotation = Quaternion.Euler(-18f + Mathf.Sin(Time.time * 5f) * 8f, 0f, -30f);
        AdvanceStory();
        if (ArrivalStarted)
            UpdateArrival();
    }

    private void AdvanceStory()
    {
        Vector3 player = cat.transform.position;
        switch (beat)
        {
            case Beat.Opening:
                if (Time.time - startedAt >= 6.5f)
                {
                    caseFault.Play();
                    beat = Beat.WaitingForGlimpse;
                }
                break;
            case Beat.WaitingForGlimpse:
                if (PlanarDistanceSquared(player, glimpse.position) >= 0.36f && !CanSeeGlimpse())
                {
                    glimpse.gameObject.SetActive(true);
                    beat = Beat.Glimpse;
                }
                break;
            case Beat.Glimpse:
                if (retreatAt < 0f && CanSeeGlimpse())
                    retreatAt = Time.time + 0.24f;
                if (retreatAt >= 0f && Time.time >= retreatAt)
                    beat = Beat.Retreat;
                break;
            case Beat.Retreat:
                RetreatBehindCase();
                break;
            case Beat.InspectBehindCase:
                if (player.z >= 7.82f && Mathf.Abs(player.x - 2.25f) < 1.45f)
                    beat = Beat.ReturnToCheckout;
                break;
            case Beat.ReturnToCheckout:
                if (PlanarDistanceSquared(player, checkout.position) < 1.25f * 1.25f)
                {
                    taskStartedAt = Time.time;
                    initialToyDistance = toyTask.DistanceToToy(player);
                    toyTask.Begin();
                    beat = Beat.Task;
                }
                break;
            case Beat.Task:
                if (!ArrivalStarted && Time.time - taskStartedAt >= TaskReadingTime &&
                    initialToyDistance - toyTask.DistanceToToy(player) >= 0.55f)
                {
                    bool firstPrintInSight = HasClearSight(FootprintPosition(0));
                    if (firstPrintInSight || toyTask.IsWithinReach(player))
                        StartArrival(firstPrintInSight);
                }

                toyTask.UpdatePickupHint(player, FootprintCount > 0 && !cat.InputSuppressed);
                if (Input.GetKeyDown(KeyCode.E))
                    toyTask.TryComplete(player);
                break;
        }
    }

    private void RetreatBehindCase()
    {
        if (retreatPoint < RetreatPath.Length)
        {
            Vector3 target = RetreatPath[retreatPoint];
            Vector3 offset = target - glimpse.position;
            if (offset.sqrMagnitude > 0.0001f)
            {
                var heading = Quaternion.LookRotation(-offset);
                glimpse.rotation = Quaternion.RotateTowards(glimpse.rotation, heading, 420f * Time.deltaTime);
            }

            glimpse.position = Vector3.MoveTowards(glimpse.position, target, 2.15f * Time.deltaTime);
            if (glimpse.position == target)
                retreatPoint++;
        }

        if (retreatPoint == RetreatPath.Length && !CanSeeGlimpse())
        {
            glimpse.gameObject.SetActive(false);
            beat = Beat.InspectBehindCase;
        }
    }

    private bool CanSeeGlimpse()
    {
        Vector3 head = glimpse.position + Vector3.up * 1.45f;
        Vector3 torso = glimpse.position + Vector3.up;
        return (IsInView(head) && HasClearSight(head, glimpse)) ||
               (IsInView(torso) && HasClearSight(torso, glimpse));
    }

    private bool HasClearSight(Vector3 point, Transform target = null)
    {
        Vector3 eye = playerCamera.transform.position;
        Vector3 origin = eye + 0.18f * (point - eye).normalized;
        return !Physics.Linecast(origin, point, out RaycastHit hit, Physics.DefaultRaycastLayers,
                   QueryTriggerInteraction.Ignore) ||
               hit.transform == target;
    }

    private void StartArrival(bool firstPrintInSight)
    {
        arrivalAt = Time.time;
        if (!firstPrintInSight || IsInView(new Vector3(0f, 0.62f, -4.47f), 0.08f))
            return;

        initialGaze = playerCamera.transform.forward;
        cat.InputSuppressed = true;
        GuideCount++;
    }

    private void UpdateArrival()
    {
        float elapsed = Time.time - arrivalAt;
        float slide = Mathf.SmoothStep(0f, 1f, elapsed / 0.34f) *
            (1f - Mathf.SmoothStep(0f, 1f, (elapsed - 2.6f) / 0.42f));
        leftDoor.localPosition = closedLeft + Vector3.left * (slide * 0.91f);
        rightDoor.localPosition = closedRight + Vector3.right * (slide * 0.91f);

        if (GuideCount > 0 && FootprintCount == 0)
        {
            Vector3 target = FootprintPosition(0) + new Vector3(0f, 0.16f, -0.25f);
            Vector3 towardDoor = (target - playerCamera.transform.position).normalized;
            cat.PointView(Vector3.Slerp(initialGaze, towardDoor, Mathf.SmoothStep(0f, 1f, elapsed / GuideSeconds)));
        }

        if (FootprintCount < FootprintTrail.Length && elapsed >= FirstStepTime + FootprintCount * StepInterval)
            PlaceFootprint();
    }

    private void PlaceFootprint()
    {
        int index = FootprintCount;
        Vector3 point = FootprintPosition(index);
        Vector3 direction = FootprintTrail[Mathf.Min(index + 1, FootprintTrail.Length - 1)] -
            FootprintTrail[Mathf.Max(index - 1, 0)];
        float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        var mark = Instantiate(footprintTemplate, point,
            Quaternion.Euler(90f, yaw + (index % 2 == 0 ? -8f : 7f), 0f), transform);
        if (index % 2 != 0)
            mark.transform.localScale = Vector3.Scale(mark.transform.localScale, new Vector3(-1f, 1f, 1f));
        mark.name = $"Wet footprint {index + 1}";
        mark.SetActive(true);
        StartCoroutine(FadeFootprint(mark.GetComponent<Renderer>()));
        steps.transform.position = point;
        steps.pitch = index % 2 == 0 ? 0.96f : 1.05f;
        steps.PlayOneShot(wetStep);
        FootstepPlayCount++;
        FootprintCount++;
        if (FootprintCount == 1 && GuideCount > 0)
            cat.InputSuppressed = false;
    }

    private bool IsInView(Vector3 point, float margin = 0f)
    {
        Vector3 projected = playerCamera.WorldToViewportPoint(point);
        return projected.z > 0f && projected.x >= margin && projected.x <= 1f - margin &&
               projected.y >= margin && projected.y <= 1f - margin;
    }

    private static Vector3 FootprintPosition(int index) => FootprintTrail[index];

    private static IEnumerator FadeFootprint(Renderer mark)
    {
        yield return new WaitForSeconds(FootprintHoldSeconds);

        var properties = new MaterialPropertyBlock();
        mark.GetPropertyBlock(properties);
        Color tint = mark.sharedMaterial.GetColor(FootprintTint);
        float originalAlpha = tint.a;
        float startedFading = Time.time;
        while (mark != null)
        {
            float progress = (Time.time - startedFading) / FootprintFadeSeconds;
            if (progress >= 1f)
                break;

            tint.a = originalAlpha * (1f - progress);
            properties.SetColor(FootprintTint, tint);
            mark.SetPropertyBlock(properties);
            yield return null;
        }

        if (mark != null)
            Destroy(mark.gameObject);
    }

    private static float PlanarDistanceSquared(Vector3 a, Vector3 b) =>
        Vector3.ProjectOnPlane(a - b, Vector3.up).sqrMagnitude;

    private static AudioClip CreateWetStep()
    {
        const int rate = 24000;
        var samples = new float[4320];
        var random = new System.Random(708);
        float filtered = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float noise = (float)(random.NextDouble() * 2d - 1d);
            filtered += (noise - filtered) * 0.22f;
            float attack = Mathf.Min(t * 380f, 1f);
            float heel = Mathf.Sin(t * 2f * Mathf.PI * 138f) * Mathf.Exp(-t * 38f);
            float splash = filtered * Mathf.Exp(-Mathf.Abs(t - 0.026f) * 45f)
                + (noise - filtered) * Mathf.Exp(-t * 62f) * 0.32f;
            samples[i] = attack * (heel * 0.38f + splash * 0.48f) * Mathf.Clamp01((0.18f - t) * 25f);
        }

        var clip = AudioClip.Create("Wet invisible footstep", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
