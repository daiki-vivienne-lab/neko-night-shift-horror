using UnityEngine;

public sealed class PrototypeToyTask : MonoBehaviour
{
    [SerializeField] private GameObject toy;
    [SerializeField] private Texture2D instruction;

    internal bool Active { get; private set; }
    internal bool IsComplete { get; private set; }

    internal void Begin()
    {
        Active = true;
        toy.SetActive(true);
    }

    internal void TryComplete(Vector3 playerPosition)
    {
        Vector3 planarOffset = Vector3.ProjectOnPlane(toy.transform.position - playerPosition, Vector3.up);
        if (!Active || planarOffset.sqrMagnitude > 0.45f * 0.45f)
            return;

        IsComplete = true;
        Active = false;
        toy.SetActive(false);
    }

    private void OnGUI()
    {
        if (!Active || instruction == null)
            return;

        float width = Mathf.Min(350f, Screen.width * 0.9f);
        float height = width * instruction.height / instruction.width;
        GUI.DrawTexture(new Rect((Screen.width - width) / 2f, Screen.height * 0.89f - height, width, height),
            instruction);
    }
}
