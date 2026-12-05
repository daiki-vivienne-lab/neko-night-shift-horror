using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class AutoDoorAnomalyTests
{
    [UnityTest]
    public IEnumerator DoorOpensAndClosesBeforeContinuousAbsenceAdvancesClock()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(DoorOpensAndClosesBeforeContinuousAbsenceAdvancesClock));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var cat = Object.FindFirstObjectByType<CatController>();
        var door = Object.FindFirstObjectByType<AutoDoorAnomaly>();
        cat.enabled = false;
        float parkedX = door.transform.localPosition.x;

        yield return ReachPatrolPoints(clock, cat);
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(door.transform.localPosition.x, Is.EqualTo(parkedX));
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        MoveCat(cat, fridge.transform.position + Vector3.back * 0.5f);
        yield return WaitForClock(clock, "02:00");
        Assert.That(clock.IsAnomalyResolved(0), Is.True);
        yield return ReachPatrolPoints(clock, cat);
        Assert.That(clock.IsAnomalyActive, Is.True);
        float closedX = door.transform.localPosition.x;
        Assert.That(closedX, Is.LessThan(parkedX));

        var near = new Vector3(0f, 0.02f, -5.1f);
        var far = new Vector3(0f, 0.02f, -3.2f);
        MoveCat(cat, near);
        yield return new WaitForSeconds(0.95f);
        Assert.That(door.transform.localPosition.x, Is.EqualTo(closedX).Within(0.01f));
        Assert.That(clock.ClockText, Is.EqualTo("02:00"));

        MoveCat(cat, far);
        yield return WaitForDoor(door, parkedX);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        Assert.That(clock.ClockText, Is.EqualTo("02:00"));
        MoveCat(cat, near);
        yield return WaitForDoor(door, closedX);
        Assert.That(clock.IsAnomalyResolved(1), Is.False);
        Assert.That(clock.ClockText, Is.EqualTo("02:00"));

        MoveCat(cat, far);
        yield return new WaitForSeconds(3.9f);
        Assert.That(clock.ClockText, Is.EqualTo("02:00"), "Returning to the door must reset the absence timer.");
        yield return WaitForClock(clock, "04:00");
        Assert.That(clock.IsAnomalyResolved(1), Is.True);
        Assert.That(clock.IsAnomalyActive, Is.False);
        yield return null;
        Assert.That(clock.ClockText, Is.EqualTo("04:00"));
        Assert.That(door.transform.localPosition.x, Is.EqualTo(parkedX).Within(0.01f));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        cat.enabled = true;
    }

    private static IEnumerator ReachPatrolPoints(PatrolClock clock, CatController cat)
    {
        for (int point = 1; point <= PatrolProgress.PointCount; point++)
        {
            var marker = clock.transform.Find($"PatrolPoint{point}").gameObject;
            Assert.That(marker.activeInHierarchy, Is.True);
            MoveCat(cat, marker.transform.position);
            yield return null;
            Assert.That(marker.activeInHierarchy, Is.False);
        }
    }

    private static void MoveCat(CatController cat, Vector3 position)
    {
        var body = cat.GetComponent<CharacterController>();
        body.enabled = false;
        position.y = 0.02f;
        cat.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 165f, 0f));
        body.enabled = true;
    }

    private static IEnumerator WaitForDoor(AutoDoorAnomaly door, float x)
    {
        float deadline = Time.time + 6f;
        while (Mathf.Abs(door.transform.localPosition.x - x) > 0.01f && Time.time < deadline)
            yield return null;
        Assert.That(door.transform.localPosition.x, Is.EqualTo(x).Within(0.01f));
    }

    private static IEnumerator WaitForClock(PatrolClock clock, string time)
    {
        float deadline = Time.time + 6f;
        while (clock.ClockText != time && Time.time < deadline)
            yield return null;
        Assert.That(clock.ClockText, Is.EqualTo(time));
    }
}
