using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public class DawnEndingTests
{
    [UnityTest]
    public IEnumerator DawnBrightensStoreAndEndingButtonReturnsToTitle()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(DawnBrightensStoreAndEndingButtonReturnsToTitle));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var cat = Object.FindFirstObjectByType<CatController>();
        var ending = Object.FindFirstObjectByType<DawnEnding>();
        var storeLight = FindLight("Directional Light");
        var windowLight = FindLight("Window dawn spotlight");
        var parkingLight = FindLight("Parking lot dawn spotlight");
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        float nightIntensity = storeLight.intensity;
        Color nightSky = Camera.main.backgroundColor;

        for (int phase = 0; phase < 2; phase++)
        {
            yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
            if (phase == 0)
                ParkingLotLightAnomalyTests.MoveCat(cat, fridge.transform.position + Vector3.back * 0.5f);
            yield return ParkingLotLightAnomalyTests.WaitForClock(clock, phase == 0 ? "02:00" : "04:00");
        }

        yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(clock.IsDawn, Is.False);
        Assert.That(storeLight.intensity, Is.EqualTo(nightIntensity));
        Assert.That(storeLight.enabled, Is.True);
        Assert.That(windowLight.enabled, Is.False);
        Assert.That(parkingLight.enabled, Is.False);
        Assert.That(ending.GetComponent<UIDocument>(), Is.Null);
        Assert.That(cat.enabled, Is.True);

        var safeArea = GameObject.Find("ParkingLotSafeArea");
        ParkingLotLightAnomalyTests.MoveCat(cat, safeArea.transform.position);
        yield return ParkingLotLightAnomalyTests.WaitForClock(clock, "06:00");
#if NEKO_TEST_VIDEO
        // Frame the same pane, floor and parking lot throughout the dawn fade.
        ParkingLotLightAnomalyTests.MoveCat(cat, new Vector3(-4.65f, 0f, -3.7f));
        cat.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        Camera.main.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
#endif
        yield return null;
        Assert.That(clock.IsAnomalyResolved(2), Is.True);
        Assert.That(cat.enabled, Is.False);
        Assert.That(UnityEngine.Cursor.lockState, Is.EqualTo(CursorLockMode.None));
        Assert.That(UnityEngine.Cursor.visible, Is.True);
        Assert.That(windowLight.enabled, Is.True);
        Assert.That(parkingLight.enabled, Is.True);
        Assert.That(ending.GetComponent<UIDocument>(), Is.Null);

        float deadline = Time.time + 6f;
        while (windowLight.intensity <= 0f && Time.time < deadline)
            yield return null;
        Assert.That(storeLight.intensity, Is.EqualTo(nightIntensity));
        Assert.That(windowLight.intensity, Is.GreaterThan(0f));
        Assert.That(ending.GetComponent<UIDocument>(), Is.Null);
        while (ending.GetComponent<UIDocument>() == null && Time.time < deadline)
            yield return null;
        var panel = ending.GetComponent<UIDocument>();
        Assert.That(panel, Is.Not.Null);
        Assert.That(storeLight.enabled, Is.True);
        Assert.That(storeLight.intensity, Is.EqualTo(nightIntensity));
        Assert.That(windowLight.intensity, Is.GreaterThan(0f));
        Assert.That(parkingLight.intensity, Is.GreaterThan(0f));
        Assert.That(Camera.main.backgroundColor, Is.Not.EqualTo(nightSky));
        Assert.That(panel.rootVisualElement.Q<Label>("ending-message").text, Is.EqualTo("Dawn has come"));
        var button = panel.rootVisualElement.Q<Button>("return-to-title");
        Assert.That(button, Is.Not.Null);
        Assert.That(button.panel, Is.Not.Null);
        Assert.That(button.enabledInHierarchy, Is.True);
        float dawnIntensity = windowLight.intensity;
        yield return null;
        Assert.That(ending.GetComponents<UIDocument>().Length, Is.EqualTo(1));
        Assert.That(windowLight.intensity, Is.EqualTo(dawnIntensity));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.7f);
        VideoCapture.MarkPreview();
#endif
        using (var submit = NavigationSubmitEvent.GetPooled())
        {
            submit.target = button;
            button.SendEvent(submit);
        }

        deadline = Time.realtimeSinceStartup + 6f;
        while (SceneManager.GetActiveScene().name != "Title" && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Title"));
        Assert.That(UnityEngine.Cursor.visible, Is.True);
        var title = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(title, Is.Not.Null);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
        title.StartGame();
        yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
        Assert.That(Object.FindFirstObjectByType<PatrolClock>().ClockText, Is.EqualTo("00:00"));
        Assert.That(Object.FindFirstObjectByType<DawnEnding>().GetComponent<UIDocument>(), Is.Null);
        Assert.That(FindLight("Directional Light").intensity, Is.EqualTo(nightIntensity));
        Assert.That(FindLight("Window dawn spotlight").enabled, Is.False);
        Assert.That(FindLight("Parking lot dawn spotlight").enabled, Is.False);
        Assert.That(Camera.main.backgroundColor, Is.EqualTo(nightSky));
    }

    private static Light FindLight(string name) => GameObject.Find(name).GetComponent<Light>();
}
