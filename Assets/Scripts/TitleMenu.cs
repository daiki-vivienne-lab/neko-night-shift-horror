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
    }

    public void StartGame()
    {
        SceneManager.LoadScene("Game");
    }
}
