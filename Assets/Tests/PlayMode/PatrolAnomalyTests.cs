using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PatrolAnomalyTests
{
    [UnityTest]
    public IEnumerator LampAnomalyBlocksClockUntilResolvedAndStopsAtDawn()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(LampAnomalyBlocksClockUntilResolvedAndStopsAtDawn));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var cat = Object.FindFirstObjectByType<CatController>();
        var lamp = Object.FindFirstObjectByType<LampAnomaly>();
        var renderer = lamp.GetComponent<MeshRenderer>();
        var properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        Color idleColor = properties.GetColor("_Color");
        cat.enabled = false;

        for (int phase = 0; phase < PatrolProgress.FinalPhase; phase++)
        {
            Assert.That(clock.IsAnomalyActive, Is.False);
            Assert.That(clock.TryResolveAnomaly(), Is.False);
            string timeBeforeLap = clock.ClockText;
            for (int point = 1; point <= PatrolProgress.PointCount; point++)
            {
                var marker = clock.transform.Find($"PatrolPoint{point}").gameObject;
                Assert.That(marker.activeSelf, Is.True);
                yield return PatrolClockTests.WalkToPoint(cat, marker, 0.1f);
                Assert.That(clock.ClockText, Is.EqualTo(timeBeforeLap));
            }

            Assert.That(clock.IsAnomalyActive, Is.True);
            Assert.That(clock.IsAnomalyResolved(phase), Is.False);
            if (phase == 0)
            {
                yield return FridgeSoundAnomalyTests.WalkToFridge(cat);
                yield return new WaitForSeconds(FridgeSoundAnomaly.DwellSeconds + 0.2f);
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
                renderer.GetPropertyBlock(properties);
                Assert.That(properties.GetColor("_Color").g, Is.LessThan(idleColor.g));
#if NEKO_TEST_VIDEO
                Vector3 direction = lamp.transform.position - cat.transform.position;
                direction.y = 0f;
                cat.transform.rotation = Quaternion.LookRotation(direction);
                yield return new WaitForSeconds(0.35f);
                VideoCapture.MarkPreview();
#else
                yield return null;
#endif
                Assert.That(clock.ClockText, Is.EqualTo(timeBeforeLap));
                Assert.That(clock.TryResolveAnomaly(), Is.True);
            }
            Assert.That(clock.IsAnomalyResolved(phase), Is.True);
            Assert.That(clock.TryResolveAnomaly(), Is.False);
            Assert.That(clock.ClockText, Is.EqualTo($"{(phase + 1) * 2:00}:00"));
            renderer.GetPropertyBlock(properties);
            Assert.That(properties.GetColor("_Color"), Is.EqualTo(idleColor));
#if NEKO_TEST_VIDEO
            yield return new WaitForSeconds(0.35f);
#endif
        }

        Assert.That(clock.IsDawn, Is.True);
        Assert.That(clock.ClockText, Is.EqualTo("06:00"));
        yield return null;
        Assert.That(clock.IsAnomalyActive, Is.False);
        var finishedDoor = Object.FindFirstObjectByType<AutoDoorAnomaly>();
        Assert.That(finishedDoor.CanResolve(cat.transform.position), Is.False);
        for (int point = 1; point <= PatrolProgress.PointCount; point++)
            Assert.That(clock.transform.Find($"PatrolPoint{point}").gameObject.activeSelf, Is.False);
        cat.enabled = true;
    }
}
