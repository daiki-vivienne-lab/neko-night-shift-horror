using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PatrolClockTests
{
    [UnityTest]
    public IEnumerator PatrolHighlightsNextPointAndAdvancesClockAfterLap()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(PatrolHighlightsNextPointAndAdvancesClockAfterLap));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        Assert.That(clock, Is.Not.Null);
        var cat = Object.FindFirstObjectByType<CatController>();
        cat.enabled = false;

        var markers = new GameObject[PatrolProgress.PointCount];
        for (int i = 0; i < markers.Length; i++)
            markers[i] = clock.transform.Find($"PatrolPoint{i + 1}").gameObject;

        AssertHighlights(markers, 0);
        Assert.That(clock.ClockText, Is.EqualTo("00:00"));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
        VideoCapture.MarkPreview();
#endif

        for (int point = 0; point < markers.Length; point++)
        {
            yield return WalkToPoint(cat, markers[point], 0.04f);
            if (point < markers.Length - 1)
                AssertHighlights(markers, point + 1);
            Assert.That(clock.ClockText, Is.EqualTo("00:00"));
        }
        AssertHighlights(markers, -1);
        Assert.That(clock.IsAnomalyActive, Is.True);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.3f);
#endif
        yield return FridgeSoundAnomalyTests.WalkToFridge(cat);
        yield return new WaitForSeconds(FridgeSoundAnomaly.DwellSeconds + 0.2f);
        AssertHighlights(markers, 0);
        Assert.That(clock.ClockText, Is.EqualTo("02:00"));
        Assert.That(clock.IsDawn, Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        cat.enabled = true;
    }

    internal static IEnumerator WalkToPoint(CatController cat, GameObject marker, float deltaTime)
    {
        Vector3 direction = marker.transform.position - cat.transform.position;
        direction.y = 0f;
        cat.transform.rotation = Quaternion.LookRotation(direction);
        for (int step = 0; step < 80 && marker.activeSelf; step++)
        {
            cat.Step(Vector2.up, Vector2.zero, deltaTime);
            yield return null;
        }
        Assert.That(marker.activeSelf, Is.False, marker.name);
    }

    private static void AssertHighlights(GameObject[] markers, int active)
    {
        for (int i = 0; i < markers.Length; i++)
            Assert.That(markers[i].activeInHierarchy, Is.EqualTo(i == active), markers[i].name);
    }
}
