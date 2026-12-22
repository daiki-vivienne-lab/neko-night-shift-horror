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
        var anomalyTime = new ControlledAnomalyTime(clock);
        clock.ShiftDurationSeconds = 17f;
        var cat = Object.FindFirstObjectByType<CatController>();
        var ending = Object.FindFirstObjectByType<DawnEnding>();
        var storeLight = FindLight("Directional Light");
        var leftWindowLight = FindLight("Left window dawn spotlight");
        var rightWindowLight = FindLight("Right window dawn spotlight");
        var parkingLight = FindLight("Parking lot dawn spotlight");
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        float nightIntensity = storeLight.intensity;
        Color nightSky = Camera.main.backgroundColor;
        AssertStorefrontLayout();

        for (int phase = 0; phase < 2; phase++)
        {
            yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
            yield return anomalyTime.BeginNext();
            if (phase == 0)
            {
                ParkingLotLightAnomalyTests.MoveCat(cat, fridge.transform.position + Vector3.back * 0.5f);
                Assert.That(cat.HandleRepairInput(true), Is.True);
            }
            yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, phase);
        }

        yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
        yield return anomalyTime.BeginNext();
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(clock.IsDawn, Is.False);
        Assert.That(storeLight.intensity, Is.EqualTo(nightIntensity));
        Assert.That(storeLight.enabled, Is.True);
        Assert.That(leftWindowLight.enabled, Is.False);
        Assert.That(rightWindowLight.enabled, Is.False);
        Assert.That(parkingLight.enabled, Is.False);
        Assert.That(ending.GetComponent<UIDocument>(), Is.Null);
        Assert.That(cat.enabled, Is.True);

#if NEKO_TEST_VIDEO
        // Freeze the recorded viewpoint independently of the cat's safe area dwell.
        FrameStorefront(Camera.main);
        float nightShotStart = Time.time;
        yield return new WaitForSeconds(0.5f);
#endif
        var safeArea = GameObject.Find("ParkingLotSafeArea");
        ParkingLotLightAnomalyTests.MoveCat(cat, safeArea.transform.position);
        yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, 2);
        yield return AutonomousClockTests.WaitForDawn(clock);
#if NEKO_TEST_VIDEO
        // The existing three-second dwell contributes to the night hold.
        Assert.That(Time.time - nightShotStart, Is.GreaterThanOrEqualTo(3f));
#endif
        yield return null;
        Assert.That(clock.IsAnomalyResolved(2), Is.True);
        Assert.That(cat.enabled, Is.False);
        Assert.That(UnityEngine.Cursor.lockState, Is.EqualTo(CursorLockMode.None));
        Assert.That(UnityEngine.Cursor.visible, Is.True);
        Assert.That(leftWindowLight.enabled, Is.True);
        Assert.That(rightWindowLight.enabled, Is.True);
        Assert.That(parkingLight.enabled, Is.True);
        Assert.That(ending.GetComponent<UIDocument>(), Is.Null);

        float deadline = Time.time + 6f;
        while (leftWindowLight.intensity <= 0f && Time.time < deadline)
            yield return null;
        Assert.That(storeLight.intensity, Is.EqualTo(nightIntensity));
        Assert.That(leftWindowLight.intensity, Is.GreaterThan(0f));
        Assert.That(ending.GetComponent<UIDocument>(), Is.Null);
        while (ending.GetComponent<UIDocument>() == null && Time.time < deadline)
            yield return null;
        var panel = ending.GetComponent<UIDocument>();
        Assert.That(panel, Is.Not.Null);
        Assert.That(storeLight.enabled, Is.True);
        Assert.That(storeLight.intensity, Is.EqualTo(nightIntensity));
        Assert.That(leftWindowLight.intensity, Is.GreaterThan(0f));
        Assert.That(rightWindowLight.intensity, Is.GreaterThan(0f));
        Assert.That(parkingLight.intensity, Is.GreaterThan(0f));
        Assert.That(Camera.main.backgroundColor, Is.Not.EqualTo(nightSky));
        Assert.That(panel.rootVisualElement.Q<Label>("ending-message").text, Is.EqualTo("Dawn has come"));
        var button = panel.rootVisualElement.Q<Button>("return-to-title");
        Assert.That(button, Is.Not.Null);
        Assert.That(button.panel, Is.Not.Null);
        Assert.That(button.enabledInHierarchy, Is.True);
        float dawnIntensity = leftWindowLight.intensity;
        yield return null;
        Assert.That(ending.GetComponents<UIDocument>().Length, Is.EqualTo(1));
        Assert.That(leftWindowLight.intensity, Is.EqualTo(dawnIntensity));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(3.25f);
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
        Assert.That(Object.FindFirstObjectByType<PatrolClock>().MinuteOfShift, Is.LessThan(60));
        Assert.That(Object.FindFirstObjectByType<DawnEnding>().GetComponent<UIDocument>(), Is.Null);
        Assert.That(FindLight("Directional Light").intensity, Is.EqualTo(nightIntensity));
        Assert.That(FindLight("Left window dawn spotlight").enabled, Is.False);
        Assert.That(FindLight("Right window dawn spotlight").enabled, Is.False);
        Assert.That(FindLight("Parking lot dawn spotlight").enabled, Is.False);
        Assert.That(Camera.main.backgroundColor, Is.EqualTo(nightSky));
    }

    private static void AssertStorefrontLayout()
    {
        var floor = GameObject.Find("StoreFloor").GetComponent<MeshRenderer>().bounds;
        var ceiling = GameObject.Find("Store ceiling").GetComponent<MeshRenderer>();
        Assert.That(ceiling.enabled, Is.True);
        Assert.That(ceiling.sharedMaterial.renderQueue, Is.LessThan(3000));
        Assert.That(ceiling.bounds.size.x, Is.EqualTo(floor.size.x).Within(0.01f));
        Assert.That(ceiling.bounds.size.z, Is.EqualTo(floor.size.z).Within(0.01f));
        Assert.That(ceiling.bounds.min.y, Is.EqualTo(3f).Within(0.01f));

        foreach (string side in new[] { "Left", "Right" })
        {
            var pane = GameObject.Find($"{side} storefront glass").GetComponent<MeshRenderer>();
            var wall = GameObject.Find($"FrontWall{side}").GetComponent<BoxCollider>();
            Assert.That(pane.enabled, Is.True);
            Assert.That(pane.sharedMaterial.renderQueue, Is.GreaterThanOrEqualTo(3000));
            Assert.That(pane.bounds.size.x, Is.GreaterThan(7f));
            Assert.That(pane.bounds.min.y, Is.LessThan(0.15f));
            Assert.That(pane.bounds.max.y, Is.GreaterThan(2.85f));
            Assert.That(wall.Raycast(new Ray(pane.bounds.center + Vector3.forward, Vector3.back), out _, 2f),
                Is.True, $"The {side.ToLowerInvariant()} glass must still block movement.");
        }
    }

#if NEKO_TEST_VIDEO
    private static void FrameStorefront(Camera camera)
    {
        camera.fieldOfView = 65f;
        var pose = Matrix4x4.TRS(new Vector3(0f, 1.55f, -2.2f),
            Quaternion.Euler(0f, 180f, 0f), Vector3.one);
        // Unity camera space faces negative Z.
        camera.worldToCameraMatrix = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * pose.inverse;
    }
#endif

    private static Light FindLight(string name) => GameObject.Find(name).GetComponent<Light>();
}
