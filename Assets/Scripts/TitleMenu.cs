using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TitleMenu : MonoBehaviour
{
    private void OnGUI()
    {
        const float width = 180f;
        const float height = 48f;
        var bounds = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
        if (GUI.Button(bounds, "はじめる"))
        {
            StartGame();
        }

        bounds.y += height + 8f;
        if (GUI.Button(bounds, "店員の試作"))
        {
            StartMimicPrototype();
        }

        bounds.y += height + 8f;
        if (GUI.Button(bounds, "足跡の試作"))
        {
            StartDoorPrototype();
        }
    }

    public void StartDoorPrototype()
    {
        SceneManager.LoadScene("InvisibleDoorPrototype");
    }

    public void StartMimicPrototype()
    {
        SceneManager.LoadScene("MimicPrototype");
    }

    public void StartGame()
    {
        SceneManager.LoadScene("Game");
    }
}
