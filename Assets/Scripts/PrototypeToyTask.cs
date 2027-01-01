using UnityEngine;

public sealed class PrototypeToyTask : MonoBehaviour
{
    [SerializeField] private GameObject toy;
    [SerializeField] private Texture2D instruction;
    [SerializeField] private Texture2D pickupHint;

    internal bool Active { get; private set; }
    internal bool IsComplete { get; private set; }
    internal bool PickupHintVisible { get; private set; }
    internal Vector3 ToyPosition => toy.transform.position;

    internal void Begin()
    {
        Active = true;
        toy.SetActive(true);
    }

    internal float DistanceToToy(Vector3 playerPosition) =>
        Vector3.ProjectOnPlane(ToyPosition - playerPosition, Vector3.up).magnitude;

    internal bool IsWithinReach(Vector3 playerPosition) => DistanceToToy(playerPosition) <= 0.55f;

    internal void UpdatePickupHint(Vector3 playerPosition, bool canInteract)
    {
        PickupHintVisible = Active && canInteract && IsWithinReach(playerPosition);
    }

    internal void TryComplete(Vector3 playerPosition)
    {
        if (!PickupHintVisible || !IsWithinReach(playerPosition))
            return;

        IsComplete = true;
        Active = false;
        PickupHintVisible = false;
        toy.SetActive(false);
    }

    private void OnGUI()
    {
        if (!Active)
            return;

        DrawLine(instruction, 500f, 0.89f);
        if (PickupHintVisible)
            DrawLine(pickupHint, 210f, 0.78f);
    }

    private static void DrawLine(Texture2D line, float maxWidth, float screenHeight)
    {
        if (line == null)
            return;

        float width = Mathf.Min(maxWidth, Screen.width * 0.9f);
        float height = width * line.height / line.width;
        GUI.DrawTexture(new Rect((Screen.width - width) / 2f, Screen.height * screenHeight - height, width, height),
            line);
    }
}
