using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PatrolAnomalyTests
{
    [UnityTest]
    public IEnumerator PatrolAnomaliesResolveInOrderAndNoMoreAreScheduled()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(PatrolAnomaliesResolveInOrderAndNoMoreAreScheduled));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var anomalyTime = new ControlledAnomalyTime(clock);
        var cat = Object.FindFirstObjectByType<CatController>();
        cat.enabled = false;

        for (int phase = 0; phase < 3; phase++)
        {
            Assert.That(clock.IsAnomalyActive, Is.False);
            Assert.That(clock.TryResolveAnomaly(), Is.False);
            for (int point = 1; point <= PatrolProgress.PointCount; point++)
            {
                var marker = clock.transform.Find($"PatrolPoint{point}").gameObject;
                Assert.That(marker.activeSelf, Is.True);
                yield return PatrolClockTests.WalkToPoint(cat, marker, 0.1f);
            }

            Assert.That(clock.IsAnomalyActive, Is.False);
            yield return anomalyTime.BeginNext();
            Assert.That(clock.ActiveAnomalyIndex, Is.EqualTo(phase));
            Assert.That(clock.IsAnomalyResolved(phase), Is.False);
            if (phase == 0)
            {
                yield return FridgeSoundAnomalyTests.WalkToFridge(cat);
                Assert.That(cat.HandleRepairInput(true), Is.True);
                yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, 4.2f));
            }
            else if (phase == 1)
            {
                var door = Object.FindFirstObjectByType<AutoDoorAnomaly>();
                float deadline = Time.time + 7f;
                while (!clock.IsAnomalyResolved(phase) && Time.time < deadline)
                    yield return null;
                Assert.That(clock.IsAnomalyResolved(phase), Is.True);
                Assert.That(door.transform.localPosition.x, Is.EqualTo(AutoDoorAnomalyTests.ClosedX).Within(0.01f));
            }
            else
            {
                var safeArea = GameObject.Find("ParkingLotSafeArea");
                Assert.That(safeArea, Is.Not.Null);
#if NEKO_TEST_VIDEO
                yield return new WaitForSeconds(0.3f);
                VideoCapture.MarkPreview();
#endif
                yield return FridgeSoundAnomalyTests.WalkTo(cat, safeArea.transform.position);
                yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, phase);
            }
            Assert.That(clock.IsAnomalyResolved(phase), Is.True);
            Assert.That(clock.TryResolveAnomaly(), Is.False);
#if NEKO_TEST_VIDEO
            yield return new WaitForSeconds(0.35f);
#endif
        }

        Assert.That(clock.IsDawn, Is.False);
        int minuteAfterFinalResolution = clock.MinuteOfShift;
        var firstPoint = clock.transform.Find("PatrolPoint1");
        ParkingLotLightAnomalyTests.MoveCat(cat, firstPoint.position);
        anomalyTime.Advance(60);
        yield return new WaitForSeconds(1f);
        Assert.That(clock.MinuteOfShift, Is.GreaterThan(minuteAfterFinalResolution));
        Assert.That(clock.IsDawn, Is.False);
        Assert.That(clock.IsAnomalyActive, Is.False);
        var finishedDoor = Object.FindFirstObjectByType<AutoDoorAnomaly>();
        Assert.That(finishedDoor.CanResolve(cat.transform.position), Is.False);
        Assert.That(clock.transform.Find("PatrolPoint2").gameObject.activeSelf, Is.True);
        cat.enabled = true;
    }
}
