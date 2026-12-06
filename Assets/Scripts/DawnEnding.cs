using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public sealed class DawnEnding : MonoBehaviour
{
    [SerializeField] private PatrolClock clock;
    [SerializeField] private CatController cat;
    [SerializeField] private Camera view;
    [SerializeField] private Light sceneLight;

    private readonly DawnSequence sequence = new DawnSequence();
    private float nightIntensity;
    private Color nightSky;
    private Light interiorFill;
    private PanelSettings panelSettings;
    private ThemeStyleSheet theme;
    private bool returning;

    private void Awake()
    {
        nightIntensity = sceneLight.intensity;
        nightSky = view.backgroundColor;
        var fill = new GameObject("Dawn interior light");
        fill.transform.SetParent(transform, false);
        fill.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        interiorFill = fill.AddComponent<Light>();
        interiorFill.type = LightType.Point;
        interiorFill.range = 12f;
        interiorFill.color = new Color(1f, 0.87f, 0.70f);
        interiorFill.intensity = 0f;
        interiorFill.enabled = false;
    }

    private void LateUpdate()
    {
        if (sequence.TryStart(clock.IsDawn))
        {
            cat.enabled = false;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            interiorFill.enabled = true;
            return;
        }

        if (!sequence.HasStarted || sequence.ShowEnding)
            return;

        sequence.Tick(Time.deltaTime);
        float blend = Mathf.SmoothStep(0f, 1f, sequence.Brightness);
        sceneLight.intensity = Mathf.Lerp(nightIntensity, nightIntensity * 1.65f, blend);
        interiorFill.intensity = 3.2f * blend;
        view.backgroundColor = Color.Lerp(nightSky, new Color(0.67f, 0.78f, 0.88f), blend);
        if (sequence.ShowEnding)
            BuildEndingPanel();
    }

    private void BuildEndingPanel()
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

        var message = new Label("Dawn has come") { name = "ending-message" };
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
