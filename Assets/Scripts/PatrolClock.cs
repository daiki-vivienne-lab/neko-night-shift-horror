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
    private int? shiftSeed;
    private AnomalySchedule anomalies;
    private System.Func<double> anomalyTime;
    private bool useCaptureTime;
    private double shiftStartedAt;

    internal int Seed
    {
        get
        {
            if (!shiftSeed.HasValue)
                shiftSeed = ShiftRandom.ReadSeed(System.Environment.GetCommandLineArgs(),
                    () => System.Guid.NewGuid().GetHashCode());
            return shiftSeed.Value;
        }
    }

    public bool IsDawn => MinuteOfShift == ShiftTime.DawnMinute;
    public bool IsGameOver { get; private set; }
    internal bool IsShiftOver => IsDawn || IsGameOver;
    public bool IsAnomalyResolved(int index) => anomalies.IsResolved(index);

    internal bool IsAnomalyActive => !IsShiftOver && anomalies.ActiveIndex >= 0;
    internal int ActiveAnomalyIndex => anomalies.ActiveIndex;
    internal double NextAnomalyTime => anomalies.DueAt;
    private double AnomalyElapsed => anomalyTime == null ? Now - shiftStartedAt : anomalyTime();

    internal int MinuteOfShift { get; private set; }
    internal string ClockText => $"{MinuteOfShift / 60:00}:{MinuteOfShift % 60:00}";

    internal float ShiftDurationSeconds
    {
        get => shiftDurationSeconds;
        set => shiftDurationSeconds = Mathf.Max(1f, value);
    }

    private double Now => useCaptureTime ? Time.timeAsDouble : Time.unscaledTimeAsDouble;

    internal void ConfigureAnomalies(AnomalySchedule schedule, System.Func<double> elapsed = null)
    {
        anomalies = schedule;
        anomalyTime = elapsed;
    }

    private void Awake()
    {
        // Fixed-framerate recording advances Unity's playback clock, not wall time.
        useCaptureTime = Time.captureFramerate > 0;
        shiftStartedAt = Now;
        ConfigureAnomalies(new AnomalySchedule(Seed, phaseAnomalies.Length));
        Debug.Log($"Shift seed: {Seed}");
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

        if (anomalies.TryBegin(AnomalyElapsed))
        {
            phaseAnomalies[anomalies.ActiveIndex].Begin();
        }
        else if (IsAnomalyActive)
        {
            PatrolAnomaly anomaly = phaseAnomalies[anomalies.ActiveIndex];
            anomaly.Tick(cat.position, Time.deltaTime);
            if (!(anomaly is FridgeSoundAnomaly) && (!anomaly.RequiresInteraction || Input.GetKeyDown(KeyCode.E)))
                TryResolveAnomaly();
        }

        int next = progress.NextPoint;
        Vector3 offset = cat.position - markers[next].transform.position;
        if (offset.sqrMagnitude <= ReachRadius * ReachRadius && progress.TryReach(next))
            UpdateHighlights();
    }

    internal bool TryResolveAnomaly()
    {
        if (!IsAnomalyActive)
            return false;

        PatrolAnomaly anomaly = phaseAnomalies[anomalies.ActiveIndex];
        return !(anomaly is FridgeSoundAnomaly) && Resolve(anomaly);
    }

    internal bool TryRepairFridge()
    {
        return IsAnomalyActive && phaseAnomalies[anomalies.ActiveIndex] is FridgeSoundAnomaly fridge
            && Resolve(fridge);
    }

    private bool Resolve(PatrolAnomaly anomaly)
    {
        if (!anomaly.CanResolve(cat.position))
            return false;

        anomaly.End();
        anomalies.Resolve(AnomalyElapsed);
        return true;
    }

    private void FinishPatrol()
    {
        if (anomalies.ActiveIndex >= 0)
            phaseAnomalies[anomalies.ActiveIndex].End();
        anomalies.End();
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
        if (IsAnomalyActive && !(phaseAnomalies[anomalies.ActiveIndex] is FridgeSoundAnomaly) &&
            phaseAnomalies[anomalies.ActiveIndex].RequiresInteraction &&
            phaseAnomalies[anomalies.ActiveIndex].CanResolve(cat.position))
            GUI.Box(new Rect((Screen.width - 100f) / 2f, Screen.height - 64f, 100f, 36f), "E", clockStyle);
    }
}
