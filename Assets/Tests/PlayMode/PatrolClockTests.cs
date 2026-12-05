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
            Vector3 direction = markers[point].transform.position - cat.transform.position;
            direction.y = 0f;
            cat.transform.rotation = Quaternion.LookRotation(direction);
            for (int step = 0; step < 80 && markers[point].activeSelf; step++)
            {
                cat.Step(Vector2.up, Vector2.zero, 0.04f);
                yield return null;
            }

            AssertHighlights(markers, (point + 1) % markers.Length);
            Assert.That(clock.ClockText, Is.EqualTo(point == markers.Length - 1 ? "02:00" : "00:00"));
        }
        Assert.That(clock.IsDawn, Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        cat.enabled = true;
    }

    private static void AssertHighlights(GameObject[] markers, int active)
    {
        for (int i = 0; i < markers.Length; i++)
            Assert.That(markers[i].activeInHierarchy, Is.EqualTo(i == active), markers[i].name);
    }
}
