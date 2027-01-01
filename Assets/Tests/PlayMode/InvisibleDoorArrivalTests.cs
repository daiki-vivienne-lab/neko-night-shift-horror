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
        yield return ReportRecordingFailure(PlayArrival(alreadyFacingDoor: false));
#else
        yield return PlayArrival(alreadyFacingDoor: false);
#endif
    }

    [UnityTest]
    public IEnumerator DoorKeepsExistingGazeAndToyDoesNotRequireFollowingFootprints()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(DoorKeepsExistingGazeAndToyDoesNotRequireFollowingFootprints));
        yield return ReportRecordingFailure(PlayArrival(alreadyFacingDoor: true));
#else
        yield return PlayArrival(alreadyFacingDoor: true);
#endif
    }

#if NEKO_TEST_VIDEO
    private static IEnumerator ReportRecordingFailure(IEnumerator run)
    {
        while (true)
        {
            object step;
            try
            {
                if (!run.MoveNext())
                    break;
                step = run.Current;
            }
            catch (Exception failure)
            {
                Debug.Log($"T22 recorded test failed: {failure}");
                throw;
            }

            if (step is IEnumerator nested && !(step is CustomYieldInstruction))
                yield return ReportRecordingFailure(nested);
            else
                yield return step;
        }
    }
#endif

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
        var realClerk = FindRoot("Clerk at Register");
        var clerkArm = realClerk.transform.Find("Left arm");
        var caseAudio = FindRoot("Prototype refrigerated case").GetComponentInChildren<AudioSource>();
        Assert.That(caseAudio.minDistance, Is.EqualTo(2f));
        Assert.That(caseAudio.maxDistance, Is.EqualTo(16f));
        float registerDistance = Vector3.Distance(caseAudio.transform.position, realClerk.transform.position);
        float newGain = 1f - Mathf.InverseLerp(caseAudio.minDistance, caseAudio.maxDistance, registerDistance);
        float previousGain = 1f - Mathf.InverseLerp(6f, 23f, registerDistance);
        Assert.That(newGain, Is.GreaterThan(0f).And.LessThan(previousGain));
        Assert.That(Vector3.Dot(glimpse.transform.forward, (camera.transform.position - glimpse.transform.position).normalized),
            Is.GreaterThan(0.8f), "The first glimpse should show the clerk from behind.");

        Vector3 firstClerkPosition = glimpse.transform.position;
        Vector3 head = firstClerkPosition + Vector3.up * 1.45f;
        Assert.That(ClerkPointVisible(camera, glimpse.transform, head), Is.False, "A shelf blocks the view from the register.");
        Quaternion workPose = clerkArm.localRotation;
        yield return WaitUntil(() => Quaternion.Angle(workPose, clerkArm.localRotation) > 1f, "the manager to keep working");
        yield return new WaitForSeconds(0.30f);
        Assert.That(glimpse.transform.position, Is.EqualTo(firstClerkPosition), "Occluded sight must not trigger the walk.");

        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, 0.5f));
        camera.transform.LookAt(glimpse.transform.position + Vector3.up);
        Assert.That(Vector3.Distance(cat.transform.position, glimpse.transform.position), Is.GreaterThan(3f));
        yield return WaitUntil(() => (glimpse.transform.position - firstClerkPosition).sqrMagnitude > 0.05f,
            "the visible clerk to walk away without being approached");
        float withdrawalDeadline = Time.time + 6f;
        while (!sequence.WaitingForBehindInspection && Time.time < withdrawalDeadline)
        {
            Assert.That(glimpse.activeSelf, Is.True);
            yield return null;
        }
        Assert.That(sequence.WaitingForBehindInspection, Is.True);
        Assert.That(sequence.ReturnObjectiveVisible, Is.False, "Check behind the case before giving the return objective.");
        Assert.That(glimpse.transform.position.z, Is.GreaterThan(9.2f), "The clerk exits through the service doorway.");
        Assert.That(ClerkPointVisible(camera, glimpse.transform, glimpse.transform.position + Vector3.up), Is.False);

        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.20f, 0f, 4.65f));
        Assert.That(glimpse.activeSelf, Is.False);
        Assert.That(toy.Active, Is.False, "The task should wait for inspection and a return to the checkout.");

        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.9f, 0f, 5.55f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(3.95f, 0f, 6.35f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(3.95f, 0f, 8.25f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.35f, 0f, 8.32f));
        Assert.That(cat.transform.position.z, Is.GreaterThan(7.8f));
        Assert.That(glimpse.activeSelf, Is.False);
        Assert.That(toy.Active, Is.False);
        Assert.That(sequence.ReturnObjectiveVisible, Is.True, "The return objective appears after the empty rear is inspected.");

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

        Assert.That(toy.Active, Is.True, "Returning to the checkout should show the shelf assignment.");
        Assert.That(sequence.ReturnObjectiveVisible, Is.False, "The shelf assignment replaces the return objective.");
        Assert.That(toy.ToyPosition.x, Is.GreaterThan(3f));
        Assert.That(toy.PickupHintVisible, Is.False);
        toy.TryComplete(cat.transform.position);
        Assert.That(toy.IsComplete, Is.False);
        Assert.That(sequence.ArrivalStarted, Is.False);
        float objectiveObservedAt = Time.time;
        yield return new WaitForSeconds(0.40f);
        Assert.That(sequence.ArrivalStarted, Is.False, "Reading the assignment at the checkout should not open the door.");

        Vector3 aim = alreadyFacingDoor ? new Vector3(-0.35f, 0.17f, -4.1f) : toy.ToyPosition;
        cat.PointView(aim - camera.transform.position);
        Quaternion initialGaze = camera.transform.rotation;
        float initialDistance = toy.DistanceToToy(cat.transform.position);
        float departureDeadline = Time.time + 4f;
        while (!sequence.ArrivalStarted && Time.time < departureDeadline)
        {
            Vector3 directionToToy = Vector3.ProjectOnPlane(toy.ToyPosition - cat.transform.position, Vector3.up).normalized;
            var input = new Vector2(Vector3.Dot(cat.transform.right, directionToToy),
                Vector3.Dot(cat.transform.forward, directionToToy));
            cat.Step(input, Vector2.zero, Time.deltaTime);
            yield return null;
        }

        Assert.That(sequence.ArrivalStarted, Is.True);
        Assert.That(Time.time - objectiveObservedAt, Is.GreaterThan(0.85f));
        Assert.That(initialDistance - toy.DistanceToToy(cat.transform.position), Is.GreaterThan(0.48f));
        Assert.That(sequence.FootprintCount, Is.Zero);
        float observedArrivalAt = Time.time;
        Assert.That(cat.InputSuppressed, Is.EqualTo(!alreadyFacingDoor));
        Assert.That(sequence.GuideCount, Is.EqualTo(alreadyFacingDoor ? 0 : 1));
#if NEKO_TEST_VIDEO
        VideoCapture.BeginFootprintExcerpt(camera, overhead: alreadyFacingDoor);
#endif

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
                Assert.That((camera.transform.forward - initialGaze * Vector3.forward).sqrMagnitude,
                    Is.LessThan(0.000001f), "The already-facing camera keeps the same look direction.");
            yield return null;
        }

        Assert.That(sequence.FootprintCount, Is.EqualTo(1));
        Assert.That(sequence.FootstepPlayCount, Is.EqualTo(1));
        Assert.That(cat.InputSuppressed, Is.False, "The same frame as the first footprint must return input.");
        Assert.That(Time.time - observedArrivalAt, Is.LessThan(0.65f));
        Assert.That(leftDoor.position.x, Is.LessThan(closedLeft - 0.70f));
        Assert.That(rightDoor.position.x, Is.GreaterThan(closedRight + 0.70f));
        if (alreadyFacingDoor)
            Assert.That((camera.transform.forward - initialGaze * Vector3.forward).sqrMagnitude,
                Is.LessThan(0.000001f), "The already-facing camera keeps the same look direction.");
        else
            Assert.That(Quaternion.Angle(camera.transform.rotation, initialGaze), Is.GreaterThan(60f));

        var first = GameObject.Find("Wet footprint 1");
        Assert.That(first, Is.Not.Null);
        var firstRenderer = first.GetComponent<Renderer>();
        Assert.That(firstRenderer.sharedMaterial.mainTexture, Is.Not.Null);
        Vector3 firstPosition = first.transform.position;
        var footstepEmitter = sequence.transform.Find("Wet steps").GetComponent<AudioSource>();
        Assert.That(footstepEmitter.spatialBlend, Is.EqualTo(1f));
        Assert.That(footstepEmitter.transform.position, Is.EqualTo(firstPosition));
        Vector3 viewport = camera.WorldToViewportPoint(firstPosition);
        Assert.That(viewport.z, Is.GreaterThan(0f));
        Assert.That(viewport.x, Is.InRange(0.05f, 0.95f));
        Assert.That(viewport.y, Is.InRange(0.05f, 0.95f));
#if NEKO_TEST_VIDEO
        if (!alreadyFacingDoor)
        {
            // Look down and move toward the open side of the checkout after input returns.
            cat.Step(Vector2.zero, new Vector2(0f, -9f), Time.deltaTime);
            var aisleDirection = new Vector2(cat.transform.right.x, cat.transform.forward.x);
            float peekUntil = Time.time + 0.36f;
            while (Time.time < peekUntil)
            {
                cat.Step(aisleDirection, Vector2.zero, Time.deltaTime);
                yield return null;
            }
            yield return WaitUntil(() => sequence.FootprintCount >= 5, "the first-person trail excerpt");
            yield return new WaitForSeconds(0.30f);
            VideoCapture.EndFootprintExcerpt();
        }
        else
        {
            yield return new WaitForSeconds(0.45f);
        }
        VideoCapture.MarkPreview();
#endif

        Vector3 returnedControl = cat.transform.position;
        cat.Step(Vector2.right, Vector2.zero, 0.055f);
        Assert.That(Vector3.Distance(returnedControl, cat.transform.position), Is.GreaterThan(0.05f));
        // WalkTo stops within 0.2 m. Aim far enough in that even its first stopped frame can reach the toy.
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.88f, 0f, 2.65f));
        Assert.That(toy.PickupHintVisible, Is.True, "The pickup hint belongs at the shelf.");
        Assert.That(toy.IsComplete, Is.False, "Approaching the shelf alone must not pick up the toy.");
#if NEKO_TEST_VIDEO
        camera.transform.LookAt(toy.ToyPosition);
        yield return new WaitForSeconds(0.65f);
#endif
        toy.TryComplete(cat.transform.position);
        Assert.That(toy.IsComplete, Is.True, "The toy can be picked up without following any prints.");
        Assert.That(toy.PickupHintVisible, Is.False);
        Assert.That(cat.transform.position.z, Is.GreaterThan(2f));
        yield return WaitUntil(() => sequence.FootprintCount == 6, "the rest of the footprint trail");
        Assert.That(sequence.FootstepPlayCount, Is.EqualTo(6));
        Assert.That(sequence.GuideCount, Is.EqualTo(alreadyFacingDoor ? 0 : 1));
        Assert.That(cat.InputSuppressed, Is.False);
        Vector3 previousPosition = firstPosition;
        for (int index = 2; index <= 6; index++)
        {
            var mark = GameObject.Find($"Wet footprint {index}");
            Assert.That(mark, Is.Not.Null);
            Assert.That(mark.transform.position.z, Is.GreaterThan(previousPosition.z));
            Assert.That(mark.transform.position.x, Is.GreaterThan(previousPosition.x));
            previousPosition = mark.transform.position;
        }

        Assert.That(footstepEmitter.transform.position, Is.EqualTo(previousPosition));
        Assert.That(Vector3.Distance(previousPosition, realClerk.transform.position),
            Is.GreaterThan(Vector3.Distance(firstPosition, realClerk.transform.position)));
        Vector3 aisleEye = new Vector3(previousPosition.x, 0.30f, 0.80f);
        Assert.That(Physics.Linecast(aisleEye, previousPosition, out RaycastHit endCover), Is.True);
        Assert.That(endCover.collider.name, Does.StartWith("Entrance shelf"),
            "The end of the trail is hidden by the shelf from the aisle.");

#if NEKO_TEST_VIDEO
        if (alreadyFacingDoor)
            VideoCapture.CheckOverheadFootprints(sequence.transform);
        camera.transform.LookAt(firstPosition);
#endif
        var fadeProperties = new MaterialPropertyBlock();
        int tint = Shader.PropertyToID("_Color");
        float originalAlpha = firstRenderer.sharedMaterial.GetColor(tint).a;
        yield return WaitUntil(() =>
        {
            if (firstRenderer == null)
                return false;

            firstRenderer.GetPropertyBlock(fadeProperties);
            float alpha = fadeProperties.GetColor(tint).a;
            return !fadeProperties.isEmpty && alpha > 0f && alpha < originalAlpha;
        }, "the first footprint to fade before it vanishes");
        yield return WaitUntil(() => sequence.transform.Find("Wet footprint 6") == null, "the last footprint to disappear");
#if NEKO_TEST_VIDEO
        if (alreadyFacingDoor)
        {
            yield return new WaitForSeconds(0.25f);
            VideoCapture.EndFootprintExcerpt();
        }
#endif
        Assert.That(sequence.transform.Find("Wet footprint 1"), Is.Null);
        Assert.That(sequence.FootprintCount, Is.EqualTo(6));
        Assert.That(toy.IsComplete, Is.True);

        yield return WaitUntil(() => Mathf.Abs(leftDoor.position.x - closedLeft) < 0.02f, "the automatic door to close again");
        Assert.That(Object.FindFirstObjectByType<PatrolClock>(), Is.Null);
    }


    private static bool ClerkPointVisible(Camera camera, Transform actor, Vector3 target)
    {
        Vector3 viewport = camera.WorldToViewportPoint(target);
        if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
            return false;

        Vector3 eye = camera.transform.position;
        Vector3 origin = eye + (target - eye).normalized * 0.18f;
        return !Physics.Linecast(origin, target, out RaycastHit hit,
                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
               hit.transform == actor;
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
