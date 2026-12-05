using UnityEngine;

public sealed class PatrolClock : MonoBehaviour
{
    [SerializeField] private Transform cat;
    [SerializeField] private GameObject[] markers;

    private const float ReachRadius = 0.5f;
    private readonly PatrolProgress progress = new PatrolProgress();
    private GUIStyle clockStyle;

    public bool IsDawn => progress.IsComplete;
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

        Vector3 offset = cat.position - markers[progress.NextPoint].transform.position;
        if (offset.sqrMagnitude <= ReachRadius * ReachRadius && progress.TryReach(progress.NextPoint))
            UpdateHighlights();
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
    }
}
