using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public class AutonomousClockTests
{
    [UnityTest]
    public IEnumerator IdleShiftReachesDawnAndShowsEnding()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(IdleShiftReachesDawnAndShowsEnding));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var cat = Object.FindFirstObjectByType<CatController>();
        var ending = Object.FindFirstObjectByType<DawnEnding>();
        clock.ShiftDurationSeconds = 6f;
        Vector3 spawn = cat.transform.position;

        yield return new WaitForSeconds(1f);
        Assert.That(clock.MinuteOfShift, Is.GreaterThan(0));
        Assert.That(clock.IsDawn, Is.False);
        Assert.That(ending.GetComponent<UIDocument>(), Is.Null);
        Assert.That(clock.transform.Find("PatrolPoint1").gameObject.activeSelf, Is.True);

        yield return WaitForDawn(clock);
        yield return WaitForEnding(ending);
        Assert.That(clock.IsAnomalyResolved(0), Is.False);
        Assert.That(clock.IsAnomalyActive, Is.False);
        Assert.That(clock.transform.Find("PatrolPoint1").gameObject.activeSelf, Is.False);
        Assert.That(cat.enabled, Is.False);
        Assert.That(cat.transform.position.x, Is.EqualTo(spawn.x).Within(0.01f));
        Assert.That(cat.transform.position.z, Is.EqualTo(spawn.z).Within(0.01f));
        Assert.That(clock.ClockText, Is.EqualTo("06:00"));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
        VideoCapture.MarkPreview();
#endif
    }

    [UnityTest]
    public IEnumerator ResolvingFridgeDoesNotChangeClockRate()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(ResolvingFridgeDoesNotChangeClockRate));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var anomalyTime = new ControlledAnomalyTime(clock);
        var cat = Object.FindFirstObjectByType<CatController>();
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        var audio = fridge.GetComponent<AudioSource>();
        clock.ShiftDurationSeconds = 16f;
        yield return null;

        int startingMinute = clock.MinuteOfShift;
        double startedAt = Now;
        yield return new WaitForSeconds(0.75f);
        AssertClockRate(clock, startingMinute, startedAt);
        yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
        yield return anomalyTime.BeginNext();
        Assert.That(audio.clip.name, Is.EqualTo("FridgeHumAltered"));
        AssertClockRate(clock, startingMinute, startedAt);

        ParkingLotLightAnomalyTests.MoveCat(cat, fridge.transform.position + Vector3.back * 0.5f);
        cat.transform.rotation = Quaternion.identity;
        yield return new WaitForSeconds(1f);
        Assert.That(clock.IsAnomalyResolved(0), Is.False);
        AssertClockRate(clock, startingMinute, startedAt);
        Assert.That(cat.HandleRepairInput(true), Is.True);
        yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, 0);
        Assert.That(audio.clip.name, Is.EqualTo("FridgeHumNormal"));
        AssertClockRate(clock, startingMinute, startedAt);

        yield return new WaitForSeconds(0.75f);
        AssertClockRate(clock, startingMinute, startedAt);
        Assert.That(clock.IsDawn, Is.False);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
    }

    [UnityTest]
    public IEnumerator UnresolvedFridgeIsClearedAtDawn()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(UnresolvedFridgeIsClearedAtDawn));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var anomalyTime = new ControlledAnomalyTime(clock);
        var cat = Object.FindFirstObjectByType<CatController>();
        var ending = Object.FindFirstObjectByType<DawnEnding>();
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        var audio = fridge.GetComponent<AudioSource>();
        var alert = fridge.transform.Find("Fridge directional alert").GetComponent<AudioSource>();
        clock.ShiftDurationSeconds = 6f;

        yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
        yield return anomalyTime.BeginNext();
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(audio.clip.name, Is.EqualTo("FridgeHumAltered"));
        yield return new WaitForSeconds(1f);
        Assert.That(fridge.AlertPlayCount, Is.GreaterThan(0));

        yield return WaitForDawn(clock);
        int finalAlertCount = fridge.AlertPlayCount;
        Assert.That(alert.isPlaying, Is.False);
        Assert.That(fridge.AlertEnabled, Is.False);
        Assert.That(clock.IsAnomalyResolved(0), Is.False);
        Assert.That(clock.IsAnomalyActive, Is.False);
        Assert.That(audio.clip.name, Is.EqualTo("FridgeHumNormal"));
        yield return WaitForEnding(ending);
        yield return new WaitForSeconds(1.7f);
        Assert.That(fridge.AlertPlayCount, Is.EqualTo(finalAlertCount));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
        VideoCapture.MarkPreview();
#endif
    }

    private static double Now => Time.captureFramerate > 0 ? Time.timeAsDouble : Time.unscaledTimeAsDouble;

    internal static IEnumerator WaitForDawn(PatrolClock clock)
    {
        double deadline = Now + clock.ShiftDurationSeconds + 2d;
        while (!clock.IsDawn && Now < deadline)
            yield return null;
        Assert.That(clock.ClockText, Is.EqualTo("06:00"));
    }

    private static void AssertClockRate(PatrolClock clock, int startingMinute, double startedAt)
    {
        double expectedChange = 360d * (Now - startedAt) / clock.ShiftDurationSeconds;
        // Two integer minute samples can differ from the continuous estimate by one minute.
        Assert.That((double)(clock.MinuteOfShift - startingMinute), Is.EqualTo(expectedChange).Within(1.01d));
    }

    private static IEnumerator WaitForEnding(DawnEnding ending)
    {
        float deadline = Time.time + 5f;
        while (ending.GetComponent<UIDocument>() == null && Time.time < deadline)
            yield return null;
        var panel = ending.GetComponent<UIDocument>();
        Assert.That(panel, Is.Not.Null);
        Assert.That(panel.rootVisualElement.Q<Label>("ending-message")?.text, Is.EqualTo("Dawn has come"));
    }
}
