using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MonsterApproachTests
{
    [UnityTest]
    public IEnumerator MonsterApproachesEmployeeAndSpawnsSoonerDuringNeglect()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(MonsterApproachesEmployeeAndSpawnsSoonerDuringNeglect));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var spawner = Object.FindFirstObjectByType<MonsterSpawner>();
        var employee = Object.FindFirstObjectByType<StoreEmployee>();
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        Assert.That(clock.IsAnomalyActive, Is.False);
        spawner.UseSeed(ControlledAnomalyTime.InOrderSeed);
        spawner.SetTiming(3.5f, 1.2f, 0.55f);
        float baselineStarted = Time.time;
#if NEKO_TEST_VIDEO
        FrameCheckout();
#endif
        yield return WaitForSpawn(spawner);
        float baselineWait = Time.time - baselineStarted;
        Assert.That(baselineWait, Is.GreaterThanOrEqualTo(3.3f));
        Assert.That(spawner.CurrentInterval, Is.EqualTo(3.5d));
        var monster = spawner.GetComponentInChildren<MonsterApproach>();
        Assert.That(monster.Target, Is.SameAs(employee));
        Assert.That(monster.HasReachedEmployee, Is.False);
        float originalDistance = Vector3.Distance(monster.transform.position, employee.transform.position);

        yield return new WaitForSeconds(0.5f);
        Assert.That(Vector3.Distance(monster.transform.position, employee.transform.position),
            Is.LessThan(originalDistance));
        float deadline = Time.time + 5f;
        while (!monster.HasReachedEmployee && Time.time < deadline)
            yield return null;
        Assert.That(monster.HasReachedEmployee, Is.True);
        Assert.That(Vector3.Distance(monster.transform.position, employee.transform.position),
            Is.EqualTo(0.75f).Within(0.02f));
        Assert.That(employee.CurrentHp, Is.EqualTo(employee.MaxHp));
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif

        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        spawner = Object.FindFirstObjectByType<MonsterSpawner>();
        employee = Object.FindFirstObjectByType<StoreEmployee>();
        clock = Object.FindFirstObjectByType<PatrolClock>();
        var anomalyTime = new ControlledAnomalyTime(clock);
        var cat = Object.FindFirstObjectByType<CatController>();
        clock.ShiftDurationSeconds = 5f;
        spawner.UseSeed(ControlledAnomalyTime.InOrderSeed);
        spawner.SetTiming(3.5f, 1.2f, 0.55f);
        float neglectStarted = Time.time;

        yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
        yield return anomalyTime.BeginNext();
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(clock.IsAnomalyResolved(0), Is.False);
#if NEKO_TEST_VIDEO
        FrameCheckout();
#endif
        yield return WaitForSpawn(spawner);
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(clock.IsAnomalyResolved(0), Is.False);
        Assert.That(spawner.CurrentInterval, Is.EqualTo(1.2d).Within(0.001d));
        Assert.That(Time.time - neglectStarted, Is.LessThan(baselineWait - 1f));

        yield return AutonomousClockTests.WaitForDawn(clock);
        yield return null;
        yield return null;
        Assert.That(spawner.GetComponentsInChildren<MonsterApproach>(), Is.Empty);
        Assert.That(employee.CurrentHp, Is.EqualTo(employee.MaxHp));
    }

    private static IEnumerator WaitForSpawn(MonsterSpawner spawner)
    {
        float deadline = Time.time + 5f;
        while (spawner.GetComponentInChildren<MonsterApproach>() == null && Time.time < deadline)
            yield return null;
        Assert.That(spawner.GetComponentInChildren<MonsterApproach>(), Is.Not.Null);
    }

#if NEKO_TEST_VIDEO
    private static void FrameCheckout()
    {
        var camera = Camera.main;
        camera.fieldOfView = 72f;
        Vector3 position = new Vector3(3.75f, 2.3f, -6.1f);
        var rotation = Quaternion.LookRotation(new Vector3(3.75f, 0.85f, -3.6f) - position);
        var pose = Matrix4x4.TRS(position, rotation, Vector3.one);
        camera.worldToCameraMatrix = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * pose.inverse;
    }
#endif
}
