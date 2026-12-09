using UnityEngine;

public sealed class PatrolClock : MonoBehaviour
{
    [SerializeField] private Transform cat;
    [SerializeField] private StoreEmployee employee;
    [SerializeField] private GameObject[] markers;
    [SerializeField] private PatrolAnomaly[] phaseAnomalies;
    [SerializeField, Min(1f)] private float shiftDurationSeconds = 180f;

    private const float ReachRadius = 0.5f;
    private readonly PatrolProgress progress = new PatrolProgress();
    private GUIStyle clockStyle;
    private bool useCaptureTime;
    private double shiftStartedAt;

    public bool IsDawn => MinuteOfShift == ShiftTime.DawnMinute;
    public bool IsGameOver { get; private set; }
    internal bool IsShiftOver => IsDawn || IsGameOver;
    public bool IsAnomalyResolved(int phase) => progress.IsAnomalyResolved(phase);

    internal bool IsAnomalyActive => !IsShiftOver && progress.IsAnomalyActive;
    internal int MinuteOfShift { get; private set; }
    internal string ClockText => $"{MinuteOfShift / 60:00}:{MinuteOfShift % 60:00}";

    internal float ShiftDurationSeconds
    {
        get => shiftDurationSeconds;
        set => shiftDurationSeconds = Mathf.Max(1f, value);
    }

    private double Now => useCaptureTime ? Time.timeAsDouble : Time.unscaledTimeAsDouble;

    private void Awake()
    {
        // Fixed-framerate recording advances Unity's playback clock, not wall time.
        useCaptureTime = Time.captureFramerate > 0;
        shiftStartedAt = Now;
        var color = new MaterialPropertyBlock();
        color.SetColor("_Color", new Color(1f, 0.82f, 0.12f));
        foreach (GameObject marker in markers)
            marker.GetComponent<MeshRenderer>().SetPropertyBlock(color);
        UpdateHighlights();
    }

    private void Update()
    {
        if (IsShiftOver)
            return;

        if (employee.IsDead)
        {
            IsGameOver = true;
            FinishPatrol();
            return;
        }

        MinuteOfShift = ShiftTime.MinuteAt(Now - shiftStartedAt, Mathf.Max(1f, shiftDurationSeconds));
        if (IsDawn)
        {
            FinishPatrol();
            return;
        }

        // The last anomaly can resolve before dawn, leaving no next patrol point.
        if (progress.IsComplete)
            return;

        if (IsAnomalyActive)
        {
            PatrolAnomaly anomaly = phaseAnomalies[progress.Phase];
            anomaly.Tick(cat.position, Time.deltaTime);
            if (!(anomaly is FridgeSoundAnomaly) && (!anomaly.RequiresInteraction || Input.GetKeyDown(KeyCode.E)))
                TryResolveAnomaly();
            return;
        }

        int next = progress.NextPoint;
        Vector3 offset = cat.position - markers[next].transform.position;
        if (offset.sqrMagnitude > ReachRadius * ReachRadius || !progress.TryReach(next))
            return;

        UpdateHighlights();
        if (IsAnomalyActive)
            phaseAnomalies[progress.Phase].Begin();
    }

    internal bool TryResolveAnomaly()
    {
        if (!IsAnomalyActive)
            return false;

        PatrolAnomaly anomaly = phaseAnomalies[progress.Phase];
        return !(anomaly is FridgeSoundAnomaly) && Resolve(anomaly);
    }

    internal bool TryRepairFridge()
    {
        return IsAnomalyActive && phaseAnomalies[progress.Phase] is FridgeSoundAnomaly fridge
            && Resolve(fridge);
    }

    private bool Resolve(PatrolAnomaly anomaly)
    {
        if (!anomaly.CanResolve(cat.position))
            return false;

        anomaly.End();
        progress.TryResolveAnomaly();
        UpdateHighlights();
        return true;
    }

    private void FinishPatrol()
    {
        if (progress.IsAnomalyActive)
            phaseAnomalies[progress.Phase].End();
        UpdateHighlights();
    }

    private void UpdateHighlights()
    {
        for (int i = 0; i < markers.Length; i++)
            markers[i].SetActive(!IsShiftOver && i == progress.NextPoint);
    }

    private void OnGUI()
    {
        if (clockStyle == null)
        {
            clockStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 20
            };
        }
        GUI.Box(new Rect(Screen.width - 112f, 12f, 100f, 36f), ClockText, clockStyle);
        if (IsAnomalyActive && !(phaseAnomalies[progress.Phase] is FridgeSoundAnomaly) &&
            phaseAnomalies[progress.Phase].RequiresInteraction &&
            phaseAnomalies[progress.Phase].CanResolve(cat.position))
            GUI.Box(new Rect((Screen.width - 100f) / 2f, Screen.height - 64f, 100f, 36f), "E", clockStyle);
    }
}
