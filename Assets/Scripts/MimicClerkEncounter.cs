using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MimicClerkEncounter : MonoBehaviour
{
    [SerializeField] private Transform playerView;
    [SerializeField] private Transform mimic;
    [SerializeField] private Transform lookTarget;
    [SerializeField] private GameObject revealedFace;
    // 「今夜も私とお前だけだね」, rasterized in Noto Sans CJK JP to avoid player font fallback.
    [SerializeField] private Texture2D openingLine;

    private const float OpeningLineSeconds = 4f;

    private const float RevealDistance = 2f;
    private const float LookDot = 0.94f;
    private const float TurnSeconds = 0.55f;

    private Quaternion startRotation;
    private Quaternion endRotation;
    private float elapsed;
    private float openingLineUntil;

    internal bool RevealStarted { get; private set; }
    internal bool OpeningLineVisible => openingLine != null && Time.time < openingLineUntil;

    private void OnEnable()
    {
        openingLineUntil = Time.time + OpeningLineSeconds;
    }

    private void OnGUI()
    {
        if (!OpeningLineVisible)
            return;

        float width = Mathf.Min(480f, Screen.width * 0.90f);
        float height = width * openingLine.height / openingLine.width;
        float bottomMargin = Mathf.Max(12f, Screen.height * 0.06f);
        var bounds = new Rect((Screen.width - width) * 0.5f, Screen.height - height - bottomMargin, width, height);
        GUI.DrawTexture(bounds, openingLine);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            SceneManager.LoadScene("Title");
            return;
        }

        if (!RevealStarted && CanReveal())
        {
            Vector3 towardPlayer = playerView.position - mimic.position;
            towardPlayer.y = 0f;
            if (towardPlayer.sqrMagnitude > 0.001f)
            {
                startRotation = mimic.rotation;
                // The clerk model faces its local negative Z axis.
                endRotation = Quaternion.LookRotation(-towardPlayer);
                RevealStarted = true;
            }
        }

        if (!RevealStarted || elapsed >= TurnSeconds)
            return;

        elapsed = Mathf.Min(elapsed + Time.deltaTime, TurnSeconds);
        float progress = Mathf.SmoothStep(0f, 1f, elapsed / TurnSeconds);
        mimic.rotation = Quaternion.Slerp(startRotation, endRotation, progress);
        if (progress >= 0.72f)
            revealedFace.SetActive(true);
    }

    private bool CanReveal()
    {
        Vector3 towardTarget = lookTarget.position - playerView.position;
        Vector3 horizontalOffset = new Vector3(towardTarget.x, 0f, towardTarget.z);
        if (horizontalOffset.sqrMagnitude > RevealDistance * RevealDistance ||
            Vector3.Dot(playerView.forward, towardTarget.normalized) < LookDot)
            return false;

        // Start beyond the cat capsule so a nearby shelf or wall can occlude the clerk.
        Vector3 origin = playerView.position + 0.18f * towardTarget.normalized;
        return !Physics.Linecast(origin, lookTarget.position, out RaycastHit hit,
                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
               hit.transform == mimic;
    }
}
