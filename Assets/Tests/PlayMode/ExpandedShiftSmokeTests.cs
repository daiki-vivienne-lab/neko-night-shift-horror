using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public class ExpandedShiftSmokeTests
{
    [UnityTest]
    public IEnumerator ExpandedShiftSurvivesAttackAndReachesDawn()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(ExpandedShiftSurvivesAttackAndReachesDawn));
#endif
        yield return StartShift();
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var anomalyTime = new ControlledAnomalyTime(clock);
        var cat = Object.FindFirstObjectByType<CatController>();
        var employee = Object.FindFirstObjectByType<StoreEmployee>();
        var spawner = Object.FindFirstObjectByType<MonsterSpawner>();
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        var audio = fridge.GetComponent<AudioSource>();
        var ending = Object.FindFirstObjectByType<DawnEnding>();
        var feedback = cat.GetComponent<CatPunchFeedback>();
        clock.ShiftDurationSeconds = 30f; // Keep this review clip below the 60-second limit.
        spawner.UseSeed(ControlledAnomalyTime.InOrderSeed);
        int initialMinute = clock.MinuteOfShift;
        Assert.That(spawner.CurrentInterval, Is.InRange(27d, 33d));
        Assert.That(clock.IsAnomalyActive, Is.False);
        var normalHum = audio.clip;

        for (int point = 1; point <= PatrolProgress.PointCount; point++)
        {
            var marker = clock.transform.Find($"PatrolPoint{point}").gameObject;
            Assert.That(marker.activeInHierarchy, Is.True, marker.name);
            yield return PatrolClockTests.WalkToPoint(cat, marker, 0.08f);
        }
        yield return anomalyTime.BeginNext();
        Assert.That(audio.clip.name, Is.EqualTo("FridgeHumAltered"));
        Assert.That(spawner.CurrentInterval, Is.InRange(27d, 33d));
        float anomalyStarted = Time.time;

        // Observe the approach from the cat's camera. The test positions the cat without input.
        ParkingLotLightAnomalyTests.MoveCat(cat, new Vector3(4.5f, 0f, -3.6f));
        cat.transform.rotation = Quaternion.LookRotation(Vector3.left);
        yield return new WaitForSeconds(6f);
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(clock.IsAnomalyResolved(0), Is.False);
        Assert.That(spawner.CurrentInterval, Is.InRange(27d, 33d));
        Assert.That(spawner.GetComponentInChildren<MonsterApproach>(), Is.Null);
        Assert.That(clock.MinuteOfShift, Is.GreaterThan(initialMinute));

        yield return WaitUntil(() => spawner.IsAccelerated, 3f, "Neglect did not shorten spawning.");
        Assert.That(Time.time - anomalyStarted, Is.EqualTo(8f).Within(0.7f));
        Assert.That(spawner.CurrentInterval, Is.InRange(10.8d, 13.2d));
        yield return WaitUntil(() => spawner.GetComponentInChildren<MonsterApproach>() != null, 6f,
            "No monster spawned after neglect.");
        var monster = spawner.GetComponentInChildren<MonsterApproach>();
        Assert.That(monster.Target, Is.SameAs(employee));
        Assert.That(monster.HasReachedEmployee, Is.False);
        Assert.That(employee.CurrentHp, Is.EqualTo(employee.MaxHp));
        yield return WaitUntil(() => employee.CurrentHp < employee.MaxHp, 7f, "The monster did not damage the employee.");
        Assert.That(monster.HasReachedEmployee, Is.True);
        Assert.That(monster.IsAttacking, Is.True);

        int hpAtRepel = employee.CurrentHp;
        cat.transform.rotation = Quaternion.LookRotation(Vector3.right);
        Assert.That(cat.HandlePunchInput(true), Is.True);
        Assert.That(feedback.HitVisible, Is.True);
        Assert.That(feedback.HitSoundPlayCount, Is.EqualTo(1));
#if NEKO_TEST_VIDEO
        yield return null;
        yield return null;
        VideoCapture.MarkPreview();
        yield return new WaitForSeconds(0.55f);
#endif
        ParkingLotLightAnomalyTests.MoveCat(cat, fridge.transform.position + Vector3.back * 0.5f);
        cat.transform.rotation = Quaternion.identity;
        Assert.That(cat.HandleRepairInput(true), Is.True);
        yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, 0);
        yield return null; // Give the spawner its LateUpdate after resolution.
        Assert.That(clock.IsDawn, Is.False);
        Assert.That(audio.clip, Is.SameAs(normalHum));
        Assert.That(spawner.CurrentInterval, Is.InRange(27d, 33d));
        Assert.That(spawner.GetComponentsInChildren<MonsterApproach>(), Is.Empty);
        Assert.That(employee.CurrentHp, Is.EqualTo(hpAtRepel));

#if NEKO_TEST_VIDEO
        ParkingLotLightAnomalyTests.MoveCat(cat, new Vector3(0f, 0f, -2.2f));
        cat.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
#endif
        yield return AutonomousClockTests.WaitForDawn(clock);
        yield return WaitUntil(() => ending.GetComponent<UIDocument>() != null, 5f, "The dawn ending did not open.");
        var panel = ending.GetComponent<UIDocument>();
        Assert.That(panel.rootVisualElement.Q<Label>("ending-message")?.text, Is.EqualTo("Dawn has come"));
        Assert.That(panel.rootVisualElement.Q<Label>("game-over-message"), Is.Null);
        Assert.That(panel.rootVisualElement.Q<Button>("return-to-title"), Is.Not.Null);
        Assert.That(clock.IsGameOver, Is.False);
        Assert.That(employee.IsDead, Is.False);
        Assert.That(employee.CurrentHp, Is.EqualTo(hpAtRepel));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(2f);
#endif
    }

    [UnityTest]
    public IEnumerator ExpandedShiftUnopposedAttackEndsInGameOver()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(ExpandedShiftUnopposedAttackEndsInGameOver));
#endif
        yield return StartShift();
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        new ControlledAnomalyTime(clock);
        var cat = Object.FindFirstObjectByType<CatController>();
        var employee = Object.FindFirstObjectByType<StoreEmployee>();
        var spawner = Object.FindFirstObjectByType<MonsterSpawner>();
        var ending = Object.FindFirstObjectByType<DawnEnding>();
        clock.ShiftDurationSeconds = 29f;
        float nominalDawn = Time.time + clock.ShiftDurationSeconds;
        spawner.UseSeed(ControlledAnomalyTime.InOrderSeed);
        spawner.SetTiming(1f, 0.5f, 8f);
        Assert.That(employee.CurrentHp, Is.EqualTo(100));
        Color nightSky = Camera.main.backgroundColor;
#if NEKO_TEST_VIDEO
        ParkingLotLightAnomalyTests.MoveCat(cat, new Vector3(4.05f, 0f, -3.85f));
        cat.transform.rotation = Quaternion.LookRotation(new Vector3(1f, 0f, 0.2f));
#endif
        yield return WaitUntil(() => spawner.GetComponentInChildren<MonsterApproach>() != null, 4f,
            "No attacker spawned.");
        var monster = spawner.GetComponentInChildren<MonsterApproach>();
        spawner.SetTiming(30f, 12f, 8f); // Keep one attacker and let the full 100 HP drain naturally.
        Assert.That(monster.Target, Is.SameAs(employee));
        Assert.That(employee.CurrentHp, Is.EqualTo(100));
        yield return WaitUntil(() => employee.CurrentHp < 100, 7f, "The attacker did not deal damage.");
        Assert.That(monster.HasReachedEmployee, Is.True);
        Assert.That(monster.IsAttacking, Is.True);
        int firstDamageHp = employee.CurrentHp;
        Assert.That(firstDamageHp, Is.GreaterThan(0));
        yield return WaitUntil(() => employee.CurrentHp < firstDamageHp, 3f, "HP loss did not continue.");
        yield return WaitUntil(() => ending.GetComponent<UIDocument>() != null, 24f, "Game over did not open.");

        var panel = ending.GetComponent<UIDocument>();
        Assert.That(employee.CurrentHp, Is.Zero);
        Assert.That(employee.IsDead, Is.True);
        Assert.That(clock.IsGameOver, Is.True);
        Assert.That(clock.IsDawn, Is.False);
        Assert.That(cat.enabled, Is.False);
        Assert.That(panel.rootVisualElement.Q<Label>("game-over-message")?.text, Is.EqualTo("Game over"));
#if NEKO_TEST_VIDEO
        yield return null;
        VideoCapture.MarkPreview();
#endif
        while (Time.time < nominalDawn + 0.5f)
            yield return null;
        Assert.That(clock.IsDawn, Is.False);
        Assert.That(Camera.main.backgroundColor, Is.EqualTo(nightSky));
        Assert.That(ending.GetComponents<UIDocument>(), Has.Length.EqualTo(1));
        Assert.That(panel.rootVisualElement.Q<Label>("ending-message"), Is.Null);
        Assert.That(panel.rootVisualElement.Q<Button>("return-to-title"), Is.Not.Null);
        Assert.That(spawner.GetComponentsInChildren<MonsterApproach>(), Is.Empty);
    }

    private static IEnumerator StartShift()
    {
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Title"));
        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
        Assert.That(menu.isActiveAndEnabled, Is.True);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
        // Shares the title button's handler without manufacturing a mouse click.
        menu.StartGame();
        yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
    }

    private static IEnumerator WaitUntil(System.Func<bool> condition, float seconds, string failure)
    {
        float deadline = Time.time + seconds;
        while (!condition() && Time.time < deadline)
            yield return null;
        Assert.That(condition(), Is.True, failure);
    }
}
