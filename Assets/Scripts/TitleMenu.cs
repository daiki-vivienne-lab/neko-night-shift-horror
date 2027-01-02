using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TitleMenu : MonoBehaviour
{
    // 版数はプロジェクト設定（bundleVersion）から自動取得する。手書きの複製文字列は持たない。
    // ビルド元コミットは CI が Assets/Resources/BuildCommit.txt に自動で刻む（手動更新不要）。
    // 刻印が無いローカルビルドでは版数のみ表示する。
    private static string cachedBuildCommitId;
    private Texture2D encounterMessages;
    private Texture2D nightMessages;

    private void Awake()
    {
        encounterMessages = Resources.Load<Texture2D>("T24EncounterMessages");
        nightMessages = Resources.Load<Texture2D>("T25NightMessages");
    }

    public static string BuildCommitId => cachedBuildCommitId ??= LoadBuildCommitId();

    public static string VersionText => string.IsNullOrEmpty(BuildCommitId)
        ? $"ver. {Application.version}"
        : $"ver. {Application.version} ({BuildCommitId})";

    private static string LoadBuildCommitId()
    {
        var stamp = Resources.Load<TextAsset>("BuildCommit");
        if (stamp == null)
        {
            return string.Empty;
        }

        var raw = stamp.text.Trim();
        if (raw.Length < 7)
        {
            return string.Empty;
        }

        var shortId = raw.Substring(0, 7).ToLowerInvariant();
        foreach (var c in shortId)
        {
            var isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f');
            if (!isHex)
            {
                return string.Empty;
            }
        }

        return shortId;
    }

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

        bounds.y += height + 8f;
        if (GUI.Button(bounds, encounterMessages == null ? "来店の試作" : string.Empty))
        {
            StartCustomerEncounter();
        }
        if (encounterMessages != null)
        {
            var label = new Rect(bounds.x + 15f, bounds.y + 5f, 150f, 38f);
            GUI.DrawTextureWithTexCoords(label, encounterMessages, new Rect(0.355f, 6f / 7f, 0.29f, 1f / 7f));
        }

        bounds.y += height + 8f;
        if (GUI.Button(bounds, nightMessages == null ? "一夜の試作" : string.Empty))
            StartNightPrototype();
        if (nightMessages != null)
        {
            var label = new Rect(bounds.x + 15f, bounds.y + 5f, 150f, 38f);
            GUI.DrawTextureWithTexCoords(label, nightMessages, new Rect(0.355f, 8f / 9f, 0.29f, 1f / 9f));
        }

        // 試遊時にどの版を開いているか分かるよう、右下に控えめに版数を表示する。
        // 開発版の右下に出る「Development Build」表示と重ならないよう、少し上に置く。
        const float versionWidth = 220f;
        const float versionHeight = 24f;
        var versionBounds = new Rect(
            Screen.width - versionWidth - 12f,
            Screen.height - versionHeight - 36f,
            versionWidth,
            versionHeight);
        var versionStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleRight,
            fontSize = 14,
        };
        GUI.Label(versionBounds, VersionText, versionStyle);
    }

    public void StartDoorPrototype()
    {
        SceneManager.LoadScene("InvisibleDoorPrototype");
    }

    public void StartCustomerEncounter()
    {
        SceneManager.LoadScene("CustomerEncounterPrototype");
    }

    public void StartMimicPrototype()
    {
        SceneManager.LoadScene("MimicPrototype");
    }

    public void StartNightPrototype()
    {
        SceneManager.LoadScene("NightPrototype");
    }

    public void StartGame()
    {
        SceneManager.LoadScene("Game");
    }
}
