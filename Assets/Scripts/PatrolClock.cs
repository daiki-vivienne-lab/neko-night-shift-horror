using UnityEngine;

public sealed class PatrolClock : MonoBehaviour
{
    [SerializeField] private Transform cat;
    [SerializeField] private GameObject[] markers;
    [SerializeField] private PatrolAnomaly[] phaseAnomalies;

    private const float ReachRadius = 0.5f;
    private readonly PatrolProgress progress = new PatrolProgress();
    private GUIStyle clockStyle;

    public bool IsDawn => progress.IsComplete;
    public bool IsAnomalyResolved(int phase) => progress.IsAnomalyResolved(phase);

    internal bool IsAnomalyActive => progress.IsAnomalyActive;
    internal string ClockText => $"{progress.Phase * 2:00}:00";

    private void Awake()
    {
        var color = new MaterialPropertyBlock();
        color.SetColor("_Color", new Color(1f, 0.82f, 0.12f));
        foreach (GameObject marker in markers)
            marker.GetComponent<MeshRenderer>().SetPropertyBlock(color);
        UpdateHighlights();
    }

    private void Update()
    {
        if (IsDawn)
            return;

        if (IsAnomalyActive)
        {
            PatrolAnomaly anomaly = phaseAnomalies[progress.Phase];
            anomaly.Tick(cat.position, Time.deltaTime);
            if (!anomaly.RequiresInteraction || Input.GetKeyDown(KeyCode.E))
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
        if (!anomaly.CanResolve(cat.position))
            return false;

        anomaly.End();
        progress.TryResolveAnomaly();
        UpdateHighlights();
        return true;
    }

    private void UpdateHighlights()
    {
        for (int i = 0; i < markers.Length; i++)
            markers[i].SetActive(i == progress.NextPoint);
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
        if (IsAnomalyActive && phaseAnomalies[progress.Phase].RequiresInteraction &&
            phaseAnomalies[progress.Phase].CanResolve(cat.position))
            GUI.Box(new Rect((Screen.width - 100f) / 2f, Screen.height - 64f, 100f, 36f), "E", clockStyle);
    }
}
