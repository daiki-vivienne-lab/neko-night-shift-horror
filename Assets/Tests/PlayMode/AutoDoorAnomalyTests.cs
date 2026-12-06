using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class AutoDoorAnomalyTests
{
    internal const float ClosedX = 0f;
    internal const float OpenX = 2.9f;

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
        Assert.That(door.transform.localPosition.x, Is.EqualTo(ClosedX));
        var near = new Vector3(0f, 0.02f, -5.1f);
        var far = new Vector3(0f, 0.02f, -3.2f);
        cat.transform.rotation = Quaternion.Euler(0f, 165f, 0f);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.4f);
#endif
        yield return WalkFacingDoor(cat, near);
        yield return WaitForDoor(door, OpenX);
        yield return WalkFacingDoor(cat, far);
        yield return WaitForDoor(door, ClosedX);

        yield return ReachPatrolPoints(clock, cat);
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(door.transform.localPosition.x, Is.EqualTo(ClosedX));
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        MoveCat(cat, fridge.transform.position + Vector3.back * 0.5f);
        yield return WaitForClock(clock, "02:00");
        Assert.That(clock.IsAnomalyResolved(0), Is.True);
        yield return ReachPatrolPoints(clock, cat);
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(door.transform.localPosition.x, Is.EqualTo(ClosedX).Within(0.01f));

        MoveCat(cat, near);
        yield return new WaitForSeconds(0.95f);
        Assert.That(door.transform.localPosition.x, Is.EqualTo(ClosedX).Within(0.01f));
        Assert.That(clock.ClockText, Is.EqualTo("02:00"));

        yield return WalkFacingDoor(cat, far);
        yield return WaitForDoor(door, OpenX);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        Assert.That(clock.ClockText, Is.EqualTo("02:00"));
        yield return WalkFacingDoor(cat, near);
        yield return WaitForDoor(door, ClosedX);
        Assert.That(clock.IsAnomalyResolved(1), Is.False);
        Assert.That(clock.ClockText, Is.EqualTo("02:00"));

        yield return WalkFacingDoor(cat, far);
        yield return new WaitForSeconds(3.05f);
        Assert.That(clock.ClockText, Is.EqualTo("02:00"), "Returning to the door must reset the absence timer.");
        yield return WaitForClock(clock, "04:00");
        Assert.That(clock.IsAnomalyResolved(1), Is.True);
        Assert.That(clock.IsAnomalyActive, Is.False);
        yield return null;
        Assert.That(clock.ClockText, Is.EqualTo("04:00"));
        Assert.That(door.transform.localPosition.x, Is.EqualTo(ClosedX).Within(0.01f));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        yield return WalkFacingDoor(cat, near);
        yield return WaitForDoor(door, OpenX);
        Assert.That(clock.ClockText, Is.EqualTo("04:00"));
        cat.enabled = true;
    }

    private static IEnumerator WalkFacingDoor(CatController cat, Vector3 target)
    {
        for (int i = 0; i < 80; i++)
        {
            Vector3 offset = target - cat.transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= 0.025f)
                yield break;
            Vector3 direction = cat.transform.InverseTransformDirection(offset.normalized);
            cat.Step(new Vector2(direction.x, direction.z), Vector2.zero, 0.05f);
            yield return null;
        }
        Assert.Fail($"Cat could not reach {target}.");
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

    internal static IEnumerator WaitForDoor(AutoDoorAnomaly door, float x)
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
