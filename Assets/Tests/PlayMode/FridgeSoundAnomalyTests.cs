using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FridgeSoundAnomalyTests
{
    private static readonly Vector3 FridgeApproach = new Vector3(-5f, 0f, 4.7f);

    [UnityTest]
    public IEnumerator FridgeHumReturnsOnlyAfterContinuousDwell()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(FridgeHumReturnsOnlyAfterContinuousDwell));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var cat = Object.FindFirstObjectByType<CatController>();
        cat.enabled = false;
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        var audio = fridge.GetComponent<AudioSource>();
        var normal = audio.clip;
        Assert.That(normal.name, Is.EqualTo("FridgeHumNormal"));
        Assert.That(audio.loop, Is.True);
        Assert.That(audio.spatialBlend, Is.EqualTo(1f));

        for (int point = 1; point <= PatrolProgress.PointCount; point++)
        {
            var marker = clock.transform.Find($"PatrolPoint{point}").gameObject;
            yield return PatrolClockTests.WalkToPoint(cat, marker, 0.1f);
        }
        Assert.That(clock.IsAnomalyActive, Is.True);
        var altered = audio.clip;
        Assert.That(altered.name, Is.EqualTo("FridgeHumAltered"));
        Assert.That(altered, Is.Not.SameAs(normal));
        Assert.That(clock.TryResolveAnomaly(), Is.False);

        yield return WalkToFridge(cat);
        yield return new WaitForSeconds(1.65f);
        AssertPending(clock, audio, altered);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return WalkTo(cat, new Vector3(-2.8f, 0f, 4.7f));
        AssertPending(clock, audio, altered);

        yield return WalkToFridge(cat);
        yield return new WaitForSeconds(1.65f);
        AssertPending(clock, audio, altered);
        yield return new WaitForSeconds(FridgeSoundAnomaly.DwellSeconds);
        Assert.That(audio.clip, Is.SameAs(normal));
        Assert.That(clock.IsAnomalyResolved(0), Is.True);
        Assert.That(clock.IsAnomalyActive, Is.False);
        Assert.That(clock.ClockText, Is.EqualTo("02:00"));
        Assert.That(clock.TryResolveAnomaly(), Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        cat.enabled = true;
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

    private static void AssertPending(PatrolClock clock, AudioSource audio, AudioClip altered)
    {
        Assert.That(audio.clip, Is.SameAs(altered));
        Assert.That(clock.IsAnomalyResolved(0), Is.False);
        Assert.That(clock.ClockText, Is.EqualTo("00:00"));
    }
}
