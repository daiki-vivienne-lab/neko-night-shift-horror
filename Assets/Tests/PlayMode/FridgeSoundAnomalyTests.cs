using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FridgeSoundAnomalyTests
{
    private static readonly Vector3 FridgeApproach = new Vector3(-5f, 0f, 4.7f);

    [UnityTest]
    public IEnumerator FridgeCueAndFirstHintLeadToLeftPawRepair()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(FridgeCueAndFirstHintLeadToLeftPawRepair));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var anomalyTime = new ControlledAnomalyTime(clock);
        var cat = Object.FindFirstObjectByType<CatController>();
        var feedback = cat.GetComponent<CatPunchFeedback>();
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        var audio = fridge.GetComponent<AudioSource>();
        var cue = fridge.transform.Find("Fridge start cue").GetComponent<AudioSource>();
        var normal = audio.clip;
        Assert.That(normal.name, Is.EqualTo("FridgeHumNormal"));
        Assert.That(audio.loop, Is.True);
        Assert.That(audio.spatialBlend, Is.EqualTo(1f));
        Assert.That(cue.transform.position, Is.EqualTo(fridge.transform.position));
        Assert.That(cue.spatialBlend, Is.EqualTo(1f));
        Assert.That(cue.playOnAwake || cue.loop, Is.False);
        Assert.That(cue.maxDistance, Is.GreaterThan(audio.maxDistance));
        Assert.That(fridge.StartCuePlayCount, Is.Zero);
        var alert = fridge.transform.Find("Fridge directional alert").GetComponent<AudioSource>();
        Assert.That(alert.transform.position, Is.EqualTo(cue.transform.position));
        Assert.That(alert.spatialBlend, Is.EqualTo(1f));
        Assert.That(alert.rolloffMode, Is.EqualTo(AudioRolloffMode.Linear));
        Assert.That(alert.maxDistance, Is.EqualTo(cue.maxDistance));
        Assert.That(alert.loop || alert.playOnAwake, Is.False);
        Assert.That(fridge.AlertPlayCount, Is.Zero);
        cat.enabled = false;

        Vector3 spawn = cat.transform.position;
        ParkingLotLightAnomalyTests.MoveCat(cat, FridgeApproach);
        yield return null;
        Assert.That(cat.HandleRepairInput(true), Is.False, "A normal fridge is not a repair target.");
        Assert.That(fridge.HintVisible, Is.False);
        Assert.That(fridge.StartCuePlayCount, Is.Zero);
        ParkingLotLightAnomalyTests.MoveCat(cat, spawn);

        for (int point = 1; point <= PatrolProgress.PointCount; point++)
        {
            var marker = clock.transform.Find($"PatrolPoint{point}").gameObject;
            yield return PatrolClockTests.WalkToPoint(cat, marker, 0.1f);
        }
        Assert.That(clock.IsAnomalyActive, Is.False, "Patrol alone does not start the anomaly.");
        yield return anomalyTime.BeginNext();
        var altered = audio.clip;
        Assert.That(altered.name, Is.EqualTo("FridgeHumAltered"));
        Assert.That(altered, Is.Not.SameAs(normal));
        Assert.That(fridge.StartCuePlayCount, Is.EqualTo(1));
        var lastPoint = clock.transform.Find($"PatrolPoint{PatrolProgress.PointCount}");
        Assert.That(Vector3.Distance(lastPoint.position, cue.transform.position), Is.GreaterThan(7f));
        var listener = Object.FindFirstObjectByType<AudioListener>().transform;
        Vector3 towardCase = cue.transform.position - listener.position;
        Assert.That(Vector3.Distance(cat.transform.position, fridge.transform.position),
            Is.GreaterThan(FridgeRepairState.RepairRadius));
        Assert.That(towardCase.magnitude, Is.GreaterThan(audio.maxDistance));
        Assert.That(towardCase.magnitude, Is.LessThan(cue.maxDistance));
        Assert.That(cue.rolloffMode, Is.EqualTo(AudioRolloffMode.Linear));
        Assert.That(audio.rolloffMode, Is.EqualTo(AudioRolloffMode.Linear));
        Assert.That(Vector3.Dot(listener.right, towardCase.normalized), Is.LessThan(-0.5f),
            "The source should lie to the left when arriving from the second patrol point.");
        Assert.That(fridge.HintVisible, Is.False);
        Assert.That(cat.HandleRepairInput(true), Is.False, "Right click cannot repair at a distance.");
        Assert.That(feedback.SwingVisible, Is.False);

        Assert.That(fridge.AlertPlayCount, Is.Zero, "The initial knock comes first.");
        yield return WaitForAlerts(fridge, 2);
        Assert.That(fridge.StartCuePlayCount, Is.EqualTo(1));

        yield return WalkToFridge(cat);
        Assert.That(fridge.AlertEnabled, Is.False);
        Assert.That(alert.isPlaying, Is.False);
        Assert.That(Vector3.Distance(listener.position, audio.transform.position), Is.LessThan(audio.maxDistance));
        Assert.That(fridge.HintVisible, Is.True);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.7f);
        VideoCapture.MarkPreview();
#endif
        int nearAlertCount = fridge.AlertPlayCount;
        yield return new WaitForSeconds(1.7f);
        Assert.That(fridge.AlertPlayCount, Is.EqualTo(nearAlertCount));
        yield return WalkTo(cat, new Vector3(-0.3f, 0f, 4.7f));
        Assert.That(fridge.HintVisible, Is.False);
        yield return WaitForAlerts(fridge, nearAlertCount + 1);
        Assert.That(fridge.AlertEnabled, Is.True);

        yield return WalkToFridge(cat);
        Assert.That(fridge.AlertEnabled, Is.False);
        Assert.That(fridge.HintVisible, Is.False, "The hint only appears on the first approach.");
        yield return new WaitForSeconds(3.25f);
        Assert.That(audio.clip, Is.SameAs(altered));
        Assert.That(clock.IsAnomalyResolved(0), Is.False);
        Assert.That(fridge.StartCuePlayCount, Is.EqualTo(1));

        Assert.That(clock.TryResolveAnomaly(), Is.False, "The generic interaction is not a repair.");
        Assert.That(cat.HandleRepairInput(false), Is.False);
        Assert.That(cat.HandlePunchInput(true), Is.False);
        Assert.That(feedback.SwingVisible, Is.True);
        Assert.That(feedback.UsesLeftPaw, Is.False);
        Assert.That(feedback.PawBounds.center.x, Is.GreaterThan(Screen.width * 0.5f));
        Assert.That(clock.IsAnomalyResolved(0), Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.65f);
#endif

        Assert.That(cat.HandleRepairInput(true), Is.True);
        Assert.That(feedback.SwingVisible, Is.True);
        Assert.That(feedback.UsesLeftPaw, Is.True);
        Assert.That(feedback.PawBounds.center.x, Is.LessThan(Screen.width * 0.5f));
        Assert.That(feedback.HitVisible, Is.False);
        Assert.That(feedback.HitSoundPlayCount, Is.Zero);
        Assert.That(audio.clip, Is.SameAs(normal));
        Assert.That(clock.IsAnomalyResolved(0), Is.True);
        Assert.That(fridge.HintVisible, Is.False);
        Assert.That(fridge.StartCuePlayCount, Is.EqualTo(1));
        Assert.That(cat.HandleRepairInput(true), Is.False, "The repaired case is no longer a target.");
        float leftStart = feedback.PawBounds.center.x;
        yield return new WaitForSeconds(0.14f);
        Assert.That(feedback.UsesLeftPaw, Is.True);
        Assert.That(feedback.SwingVisible, Is.True);
        Assert.That(feedback.PawBounds.center.x, Is.GreaterThan(leftStart));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.65f);
#endif

        int repairedAlertCount = fridge.AlertPlayCount;
        yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
        yield return anomalyTime.BeginNext();
        yield return new WaitForSeconds(1.7f);
        Assert.That(fridge.AlertEnabled, Is.False);
        Assert.That(fridge.AlertPlayCount, Is.EqualTo(repairedAlertCount));
        Assert.That(alert.isPlaying, Is.False);
        ParkingLotLightAnomalyTests.MoveCat(cat, FridgeApproach);
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(cat.HandleRepairInput(true), Is.False, "Right click cannot resolve the door anomaly.");
        Assert.That(clock.IsAnomalyResolved(1), Is.False);
        Assert.That(fridge.StartCuePlayCount, Is.EqualTo(1));
        cat.enabled = true;
    }

    private static IEnumerator WaitForAlerts(FridgeSoundAnomaly fridge, int minimum)
    {
        float deadline = Time.time + 3.5f;
        while (fridge.AlertPlayCount < minimum && Time.time < deadline)
            yield return null;
        Assert.That(fridge.AlertPlayCount, Is.GreaterThanOrEqualTo(minimum));
    }

    internal static IEnumerator WalkToFridge(CatController cat)
    {
        yield return WalkTo(cat, FridgeApproach);
        cat.transform.rotation = Quaternion.identity;
        yield return null;
    }

    internal static IEnumerator WalkTo(CatController cat, Vector3 target)
    {
        for (int step = 0; step < 80; step++)
        {
            Vector3 direction = target - cat.transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.04f)
                yield break;

            cat.transform.rotation = Quaternion.LookRotation(direction);
            cat.Step(Vector2.up, Vector2.zero, 0.08f);
            yield return null;
        }
        Assert.Fail($"Cat could not reach {target}.");
    }
}
