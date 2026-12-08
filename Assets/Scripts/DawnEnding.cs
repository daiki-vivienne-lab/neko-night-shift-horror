using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public sealed class DawnEnding : MonoBehaviour
{
    [SerializeField] private PatrolClock clock;
    [SerializeField] private CatController cat;
    [SerializeField] private Camera view;
    [SerializeField] private Light[] windowLights;
    [SerializeField] private Light parkingLight;

    private readonly DawnSequence sequence = new DawnSequence();
    private Color nightSky;
    private PanelSettings panelSettings;
    private ThemeStyleSheet theme;
    private bool returning;
    private bool gameOverShown;

    private void Awake()
    {
        nightSky = view.backgroundColor;
    }

    private void LateUpdate()
    {
        if (clock.IsGameOver)
        {
            if (!gameOverShown)
            {
                gameOverShown = true;
                StopPlayer();
                BuildEndingPanel("Game over", "game-over-message");
            }
            return;
        }

        if (sequence.TryStart(clock.IsDawn))
        {
            StopPlayer();
            foreach (Light light in windowLights)
                light.enabled = true;
            parkingLight.enabled = true;
            return;
        }

        if (!sequence.HasStarted || sequence.ShowEnding)
            return;

        sequence.Tick(Time.deltaTime);
        float blend = Mathf.SmoothStep(0f, 1f, sequence.Brightness);
        foreach (Light light in windowLights)
            light.intensity = 3.2f * blend;
        parkingLight.intensity = 2.4f * blend;
        view.backgroundColor = Color.Lerp(nightSky, new Color(0.67f, 0.78f, 0.88f), blend);
        if (sequence.ShowEnding)
            BuildEndingPanel("Dawn has come", "ending-message");
    }

    private void StopPlayer()
    {
        cat.enabled = false;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
    }

    private void BuildEndingPanel(string caption, string messageName)
    {
        // All styles for the small ending panel are set here, without a theme asset.
        theme = ScriptableObject.CreateInstance<ThemeStyleSheet>();
        panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        panelSettings.themeStyleSheet = theme;
        var document = gameObject.AddComponent<UIDocument>();
        document.panelSettings = panelSettings;

        VisualElement root = document.rootVisualElement;
        root.pickingMode = PickingMode.Ignore;
        root.style.flexGrow = 1f;
        root.style.justifyContent = Justify.FlexEnd;
        root.style.alignItems = Align.Center;
        root.style.paddingBottom = 28f;
        root.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var panel = new VisualElement { name = "ending-panel" };
        panel.style.width = 270f;
        panel.style.paddingTop = 12f;
        panel.style.paddingBottom = 12f;
        panel.style.paddingLeft = 16f;
        panel.style.paddingRight = 16f;
        panel.style.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 0.9f);
        panel.style.color = Color.white;
        root.Add(panel);

        var message = new Label(caption) { name = messageName };
        message.style.fontSize = 23f;
        message.style.unityTextAlign = TextAnchor.MiddleCenter;
        panel.Add(message);

        var button = new Button(ReturnToTitle) { name = "return-to-title", text = "Return to title" };
        button.style.marginTop = 12f;
        button.style.height = 38f;
        button.style.fontSize = 17f;
        button.style.unityTextAlign = TextAnchor.MiddleCenter;
        button.style.color = new Color(0.10f, 0.12f, 0.14f);
        button.style.backgroundColor = new Color(0.95f, 0.87f, 0.68f);
        panel.Add(button);
        button.schedule.Execute(button.Focus);
    }

    private void ReturnToTitle()
    {
        if (returning)
            return;

        returning = true;
        SceneManager.LoadScene("Title");
    }

    private void OnDestroy()
    {
        if (panelSettings != null)
            Destroy(panelSettings);
        if (theme != null)
            Destroy(theme);
    }
}
