using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TitleMenu : MonoBehaviour
{
    // 版数はプロジェクト設定（bundleVersion）から自動取得する。手書きの複製文字列は持たない。
    public static string VersionText => $"ver. {Application.version}";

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

        // 試遊時にどの版を開いているか分かるよう、右下に控えめに版数を表示する。
        const float versionWidth = 160f;
        const float versionHeight = 24f;
        var versionBounds = new Rect(
            Screen.width - versionWidth - 12f,
            Screen.height - versionHeight - 8f,
            versionWidth,
            versionHeight);
        var versionStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleRight,
            fontSize = 14,
        };
        GUI.Label(versionBounds, VersionText, versionStyle);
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
