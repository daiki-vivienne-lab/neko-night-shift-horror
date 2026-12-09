using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PatrolClockTests
{
    [UnityTest]
    public IEnumerator PatrolKeepsCyclingIndependentlyOfAnomaly()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(PatrolKeepsCyclingIndependentlyOfAnomaly));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        Assert.That(clock, Is.Not.Null);
        var anomalyTime = new ControlledAnomalyTime(clock);
        var cat = Object.FindFirstObjectByType<CatController>();
        cat.enabled = false;

        var markers = new GameObject[PatrolProgress.PointCount];
        for (int i = 0; i < markers.Length; i++)
            markers[i] = clock.transform.Find($"PatrolPoint{i + 1}").gameObject;

        AssertHighlights(markers, 0);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
        VideoCapture.MarkPreview();
#endif

        for (int point = 0; point < markers.Length; point++)
        {
            yield return WalkToPoint(cat, markers[point], 0.04f);
            if (point < markers.Length - 1)
                AssertHighlights(markers, point + 1);
        }
        AssertHighlights(markers, 0);
        Assert.That(clock.IsAnomalyActive, Is.False);
        yield return anomalyTime.BeginNext();
        yield return WalkToPoint(cat, markers[0], 0.08f);
        AssertHighlights(markers, 1);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.3f);
#endif
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, 4.7f));
        yield return FridgeSoundAnomalyTests.WalkToFridge(cat);
        Assert.That(cat.HandleRepairInput(true), Is.True);
        AssertHighlights(markers, 1);
        Assert.That(clock.IsAnomalyResolved(0), Is.True);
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
