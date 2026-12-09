using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public class ShiftSmokeTests
{
    [UnityTest]
    public IEnumerator ShiftRunsFromTitleThroughAllAnomaliesToDawn()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(ShiftRunsFromTitleThroughAllAnomaliesToDawn));
#endif
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Title"));
        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
        Assert.That(menu.isActiveAndEnabled, Is.True);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
        // Enter through the same handler as the IMGUI start button.
        menu.StartGame();
        yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));

        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var anomalyTime = new ControlledAnomalyTime(clock);
        clock.ShiftDurationSeconds = 45f;
        var cat = Object.FindFirstObjectByType<CatController>();
        var ending = Object.FindFirstObjectByType<DawnEnding>();
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>().GetComponent<AudioSource>();
        var door = Object.FindFirstObjectByType<AutoDoorAnomaly>();
        var streetlight = Object.FindFirstObjectByType<ParkingLotLightAnomaly>();
        var bulb = streetlight.GetComponentInChildren<Light>();
        var outdoors = streetlight.GetComponent<AudioSource>();
        var normalHum = fridge.clip;
        var camera = Camera.main;
        Color nightSky = camera.backgroundColor;
        Assert.That(normalHum.name, Is.EqualTo("FridgeHumNormal"));
        Assert.That(ending.GetComponent<UIDocument>(), Is.Null);
        cat.enabled = false;

        yield return WalkPatrol(clock, cat);
        yield return anomalyTime.BeginNext();
        Assert.That(fridge.clip.name, Is.EqualTo("FridgeHumAltered"));
        yield return FridgeSoundAnomalyTests.WalkToFridge(cat);
        Assert.That(cat.HandleRepairInput(true), Is.True);
        yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, 0);
        AssertResolved(clock, 0);
        Assert.That(fridge.clip, Is.SameAs(normalHum));

        // Go around the shelf ends before walking down the center aisle.
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, 4.7f));
        yield return WalkPatrol(clock, cat);
        yield return anomalyTime.BeginNext();
        ParkingLotLightAnomalyTests.MoveCat(cat, new Vector3(0f, 0f, -3.2f));
        cat.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        yield return AutoDoorAnomalyTests.WaitForDoor(door, AutoDoorAnomalyTests.OpenX);
        Assert.That(clock.IsAnomalyResolved(1), Is.False);
        yield return AutoDoorAnomalyTests.WaitForDoor(door, AutoDoorAnomalyTests.ClosedX);
        yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, 1);
        AssertResolved(clock, 1);

        yield return WalkPatrol(clock, cat);
        yield return anomalyTime.BeginNext();
        Assert.That(outdoors.mute, Is.True);
        var safeArea = GameObject.Find("ParkingLotSafeArea");
        Assert.That(safeArea, Is.Not.Null);
        ParkingLotLightAnomalyTests.MoveCat(cat, new Vector3(2.5f, 0f, -10f));
#if NEKO_TEST_VIDEO
        camera.transform.rotation = Quaternion.LookRotation(bulb.transform.position - camera.transform.position);
#endif
        float deadline = Time.time + 4f;
        while (bulb.enabled && Time.time < deadline)
            yield return null;
        Assert.That(bulb.enabled, Is.False, "The streetlight should flicker before safe-area dwell.");

        ParkingLotLightAnomalyTests.MoveCat(cat, safeArea.transform.position);
        cat.enabled = true;
        yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, 2);
        yield return AutonomousClockTests.WaitForDawn(clock);
#if NEKO_TEST_VIDEO
        // Frame the storefront for the final shot after the cat has reached safety.
        var pose = Matrix4x4.TRS(new Vector3(0f, 1.55f, -2.2f),
            Quaternion.Euler(0f, 180f, 0f), Vector3.one);
        camera.fieldOfView = 65f;
        camera.worldToCameraMatrix = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * pose.inverse;
#endif
        AssertResolved(clock, 2);
        Assert.That(clock.IsDawn, Is.True);
        Assert.That(bulb.enabled, Is.True);
        Assert.That(outdoors.mute, Is.False);
        Assert.That(safeArea.activeSelf, Is.False);

        deadline = Time.time + 5f;
        while (ending.GetComponent<UIDocument>() == null && Time.time < deadline)
            yield return null;
        var panel = ending.GetComponent<UIDocument>();
        Assert.That(panel, Is.Not.Null);
        Assert.That(panel.rootVisualElement.Q<Label>("ending-message")?.text, Is.EqualTo("Dawn has come"));
        Assert.That(panel.rootVisualElement.Q<Button>("return-to-title"), Is.Not.Null);
        Assert.That(camera.backgroundColor, Is.Not.EqualTo(nightSky));
        Assert.That(cat.enabled, Is.False);
        Assert.That(clock.ClockText, Is.EqualTo("06:00"));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(2f);
        VideoCapture.MarkPreview();
#endif
    }

    private static IEnumerator WalkPatrol(PatrolClock clock, CatController cat)
    {
        for (int point = 1; point <= PatrolProgress.PointCount; point++)
        {
            var marker = clock.transform.Find($"PatrolPoint{point}").gameObject;
            Assert.That(marker.activeInHierarchy, Is.True, marker.name);
            yield return PatrolClockTests.WalkToPoint(cat, marker, 0.08f);
        }
        Assert.That(clock.IsAnomalyActive, Is.False, "A patrol lap must not trigger an anomaly.");
    }

    private static void AssertResolved(PatrolClock clock, int phase)
    {
        Assert.That(clock.IsAnomalyActive, Is.False);
        for (int index = 0; index < 3; index++)
            Assert.That(clock.IsAnomalyResolved(index), Is.EqualTo(index <= phase), $"Anomaly {index + 1}");
    }
}
