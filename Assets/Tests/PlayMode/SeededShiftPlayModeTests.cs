using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SeededShiftPlayModeTests
{
    [UnityTest]
    public IEnumerator SeededShiftReplaysAnomalyAndSpawnSequenceWithoutPatrolling()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(SeededShiftReplaysAnomalyAndSpawnSequenceWithoutPatrolling));
#endif
        var first = new Observation();
        var replay = new Observation();
        var different = new Observation();
        yield return ObserveShift(71, first);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return ObserveShift(71, replay);
        yield return ObserveShift(113, different);

        Assert.That(first.Anomaly, Is.EqualTo(0));
        Assert.That(different.Anomaly, Is.EqualTo(1));
        Assert.That(replay.Anomaly, Is.EqualTo(first.Anomaly));
        Assert.That(replay.AnomalyTime, Is.EqualTo(first.AnomalyTime));
        Assert.That(different.AnomalyTime, Is.Not.EqualTo(first.AnomalyTime));
        Assert.That(replay.Positions, Is.EqualTo(first.Positions));
        Assert.That(first.Positions, Is.EqualTo(new[] { 0, 2, 0 }));
        Assert.That(different.Positions, Is.EqualTo(new[] { 2, 2, 1 }));
        Assert.That(replay.Intervals, Is.EqualTo(first.Intervals));
        Assert.That(first.Intervals[0], Is.Not.EqualTo(first.Intervals[1]));
        Assert.That(different.Intervals[0], Is.Not.EqualTo(first.Intervals[0]));
    }

    private static IEnumerator ObserveShift(int seed, Observation result)
    {
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.4f);
#endif
        menu.StartGame();
        yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));

        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var spawner = Object.FindFirstObjectByType<MonsterSpawner>();
        var employee = Object.FindFirstObjectByType<StoreEmployee>();
        var cat = Object.FindFirstObjectByType<CatController>();
        var initialPoint = clock.transform.Find("PatrolPoint1").gameObject;
        // Accelerate fixture timing while keeping the actual scheduler and seeded draw paths.
        clock.ConfigureAnomalies(new AnomalySchedule(seed, 3, 0.6d, 1.2d));
        spawner.UseSeed(seed);
        spawner.SetTiming(1.8f, 0.72f, 8f, varyInterval: true);
        Vector3 spawn = cat.transform.position;
        result.AnomalyTime = clock.NextAnomalyTime;
        Assert.That(clock.IsAnomalyActive, Is.False);
        result.Intervals[0] = spawner.CurrentInterval;
#if NEKO_TEST_VIDEO
        FrameCheckout();
#endif

        float from = Time.time;
        yield return Until(() => clock.IsAnomalyActive, 2f, "No timed anomaly started.");
        result.Anomaly = clock.ActiveAnomalyIndex;
        Assert.That(Time.time - from, Is.EqualTo(result.AnomalyTime).Within(0.5d));
        Assert.That(initialPoint.activeSelf, Is.True);
        Assert.That(cat.transform.position.x, Is.EqualTo(spawn.x).Within(0.01f));
        Assert.That(cat.transform.position.z, Is.EqualTo(spawn.z).Within(0.01f));

        var monsters = new MonsterApproach[3];
        for (int i = 0; i < monsters.Length; i++)
        {
            int count = i + 1;
            yield return Until(() => spawner.transform.childCount >= count, 3f, "A timed spawn did not occur.");
            Assert.That(Time.time - from, Is.EqualTo(result.Intervals[i]).Within(0.5d));
            from = Time.time;

            var monster = spawner.transform.GetChild(i).GetComponent<MonsterApproach>();
            monsters[i] = monster;
            Assert.That(monster, Is.Not.Null);
            Assert.That(monster.Target, Is.SameAs(employee));
            Assert.That(monster.HasReachedEmployee, Is.False);
            Vector3 position = monster.transform.position;
            int location = Mathf.RoundToInt((position.x - 0.1f) / 1.4f);
            Assert.That(location, Is.InRange(0, 2));
            Assert.That(position.x, Is.EqualTo(0.1f + 1.4f * location).Within(0.48f));
            Assert.That(position.z, Is.InRange(-3.7f, -3.5f));
            result.Positions[i] = location;
            if (count < monsters.Length)
                result.Intervals[count] = spawner.CurrentInterval;
        }

        foreach (MonsterApproach monster in monsters)
            yield return Until(() => monster != null && monster.HasReachedEmployee, 6f,
                "A spawn location did not have a working approach to the employee.");
    }

    private static IEnumerator Until(System.Func<bool> predicate, float seconds, string error)
    {
        float deadline = Time.time + seconds;
        while (!predicate() && Time.time < deadline)
            yield return null;
        Assert.That(predicate(), Is.True, error);
    }

#if NEKO_TEST_VIDEO
    private static void FrameCheckout()
    {
        var camera = Camera.main;
        camera.fieldOfView = 75f;
        Vector3 position = new Vector3(3f, 2.4f, -6.2f);
        var rotation = Quaternion.LookRotation(new Vector3(3f, 0.7f, -3.6f) - position);
        var pose = Matrix4x4.TRS(position, rotation, Vector3.one);
        camera.worldToCameraMatrix = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * pose.inverse;
    }
#endif

    private sealed class Observation
    {
        internal int Anomaly;
        internal double AnomalyTime;
        internal readonly int[] Positions = new int[3];
        internal readonly double[] Intervals = new double[3];
    }
}
