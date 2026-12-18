using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class InvisibleDoorArrivalTests
{
    [UnityTest]
    public IEnumerator DoorGuidesOnceAndFirstFootprintRestoresControl()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(DoorGuidesOnceAndFirstFootprintRestoresControl));
#endif
        yield return PlayArrival(alreadyFacingDoor: false);
    }

    [UnityTest]
    public IEnumerator DoorKeepsExistingGazeAndToyDoesNotRequireFollowingFootprints()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(DoorKeepsExistingGazeAndToyDoesNotRequireFollowingFootprints));
#endif
        yield return PlayArrival(alreadyFacingDoor: true);
    }

    private static IEnumerator PlayArrival(bool alreadyFacingDoor)
    {
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        menu.StartDoorPrototype();
        yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("InvisibleDoorPrototype"));

        var sequence = Object.FindFirstObjectByType<InvisibleDoorArrival>();
        var caseFault = Object.FindFirstObjectByType<PrototypeCaseFault>();
        var toy = Object.FindFirstObjectByType<PrototypeToyTask>();
        var cat = Object.FindFirstObjectByType<CatController>();
        var camera = Camera.main;
        var glimpse = FindRoot("Clerk at Back of Aisle");
        var leftDoor = FindRoot("Door left glass panel").transform;
        var rightDoor = FindRoot("Door right glass panel").transform;
        float closedLeft = leftDoor.position.x;
        float closedRight = rightDoor.position.x;
        Assert.That(sequence, Is.Not.Null);
        Assert.That(caseFault, Is.Not.Null);
        Assert.That(toy.Active, Is.False);
        Assert.That(glimpse.activeSelf, Is.False);
        Assert.That(glimpse.transform.Find("Revealed Face"), Is.Null);
        Assert.That(Object.FindFirstObjectByType<PatrolClock>(), Is.Null);
        cat.enabled = false;

        yield return WaitUntil(() => caseFault.PlayCount == 1 && glimpse.activeSelf, "the case cue and the back of the clerk");
        Assert.That(Vector3.Dot(glimpse.transform.forward, (camera.transform.position - glimpse.transform.position).normalized),
            Is.GreaterThan(0.8f), "The first glimpse should show the clerk from behind.");
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, 0.5f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.20f, 0f, 4.65f));
        camera.transform.LookAt(glimpse.transform.position + Vector3.up);
        yield return WaitUntil(() => sequence.WaitingForBehindInspection, "the clerk to withdraw behind the case");
        Assert.That(glimpse.activeSelf, Is.False);
        Assert.That(toy.Active, Is.False, "The task should wait for inspection and a return to the checkout.");

        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.9f, 0f, 5.55f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(3.95f, 0f, 6.35f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(3.95f, 0f, 8.25f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.35f, 0f, 8.32f));
        Assert.That(cat.transform.position.z, Is.GreaterThan(7.8f));
        Assert.That(glimpse.activeSelf, Is.False);
        Assert.That(toy.Active, Is.False);

        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(3.95f, 0f, 8.30f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(3.95f, 0f, 6.35f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.9f, 0f, 5.55f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, 1.0f));
        cat.PointView(Vector3.back);
        float checkoutDeadline = Time.time + 3f;
        while (!toy.Active && Time.time < checkoutDeadline)
        {
            cat.Step(Vector2.up, Vector2.zero, 0.055f);
            yield return null;
        }

        Assert.That(toy.Active, Is.True, "Returning to the checkout should start the toy task.");
        Assert.That(sequence.ArrivalStarted, Is.False);
        Vector3 aim = alreadyFacingDoor ? new Vector3(0.10f, 0.17f, -4.1f) : new Vector3(0f, 0.30f, 1.55f);
        cat.PointView(aim - camera.transform.position);
        Quaternion initialGaze = camera.transform.rotation;
        float departureDeadline = Time.time + 3f;
        while (!sequence.ArrivalStarted && Time.time < departureDeadline)
        {
            cat.Step(alreadyFacingDoor ? Vector2.down : Vector2.up, Vector2.zero, 0.055f);
            yield return null;
        }

        Assert.That(sequence.ArrivalStarted, Is.True);
        Assert.That(sequence.FootprintCount, Is.Zero);
        float observedArrivalAt = Time.time;
        Assert.That(cat.InputSuppressed, Is.EqualTo(!alreadyFacingDoor));
        Assert.That(sequence.GuideCount, Is.EqualTo(alreadyFacingDoor ? 0 : 1));

        if (!alreadyFacingDoor)
        {
            Vector3 still = cat.transform.position;
            cat.Step(Vector2.up, Vector2.one, 0.08f);
            Assert.That(cat.transform.position, Is.EqualTo(still));
        }

        while (sequence.FootprintCount == 0 && Time.time - observedArrivalAt < 1f)
        {
            Assert.That(cat.InputSuppressed, Is.EqualTo(!alreadyFacingDoor));
            if (alreadyFacingDoor)
                Assert.That(Quaternion.Angle(camera.transform.rotation, initialGaze), Is.LessThan(0.05f));
            yield return null;
        }

        Assert.That(sequence.FootprintCount, Is.EqualTo(1));
        Assert.That(sequence.FootstepPlayCount, Is.EqualTo(1));
        Assert.That(cat.InputSuppressed, Is.False, "The same frame as the first footprint must return input.");
        Assert.That(Time.time - observedArrivalAt, Is.LessThan(0.65f));
        Assert.That(leftDoor.position.x, Is.LessThan(closedLeft - 0.70f));
        Assert.That(rightDoor.position.x, Is.GreaterThan(closedRight + 0.70f));
        if (alreadyFacingDoor)
            Assert.That(Quaternion.Angle(camera.transform.rotation, initialGaze), Is.LessThan(0.05f));
        else
            Assert.That(Quaternion.Angle(camera.transform.rotation, initialGaze), Is.GreaterThan(60f));

        var first = GameObject.Find("Wet footprint 1");
        Assert.That(first, Is.Not.Null);
        Assert.That(first.GetComponent<Renderer>().sharedMaterial.mainTexture, Is.Not.Null);
        Vector3 viewport = camera.WorldToViewportPoint(first.transform.position);
        Assert.That(viewport.z, Is.GreaterThan(0f));
        Assert.That(viewport.x, Is.InRange(0.05f, 0.95f));
        Assert.That(viewport.y, Is.InRange(0.05f, 0.95f));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.45f);
        VideoCapture.MarkPreview();
#endif

        Vector3 returnedControl = cat.transform.position;
        cat.Step(Vector2.right, Vector2.zero, 0.055f);
        Assert.That(Vector3.Distance(returnedControl, cat.transform.position), Is.GreaterThan(0.05f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, 1.55f));
        Assert.That(toy.IsComplete, Is.True, "The toy is away from the door and does not require following any prints.");
        Assert.That(cat.transform.position.z, Is.GreaterThan(1f));
        yield return WaitUntil(() => sequence.FootprintCount == 6, "the rest of the footprint trail");
        Assert.That(sequence.FootstepPlayCount, Is.EqualTo(6));
        Assert.That(sequence.GuideCount, Is.EqualTo(alreadyFacingDoor ? 0 : 1));
        Assert.That(cat.InputSuppressed, Is.False);
        for (int index = 2; index <= 6; index++)
        {
            var mark = GameObject.Find($"Wet footprint {index}");
            Assert.That(mark, Is.Not.Null);
            Assert.That(mark.transform.position.z, Is.GreaterThan(first.transform.position.z));
            first = mark;
        }

        yield return WaitUntil(() => Mathf.Abs(leftDoor.position.x - closedLeft) < 0.02f, "the automatic door to close again");
        Assert.That(Object.FindFirstObjectByType<PatrolClock>(), Is.Null);
    }


    private static GameObject FindRoot(string name)
    {
        var result = Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(), obj => obj.name == name);
        Assert.That(result, Is.Not.Null, name);
        return result;
    }

    private static IEnumerator WaitUntil(Func<bool> done, string stage)
    {
        float deadline = Time.time + 10f;
        while (!done() && Time.time < deadline)
            yield return null;
        Assert.That(done(), Is.True, $"Timed out waiting for {stage}.");
    }
}
