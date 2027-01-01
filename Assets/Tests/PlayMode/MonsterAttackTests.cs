using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

public class MonsterAttackTests
{
    [UnityTest]
    public IEnumerator PunchRepelsAnAttackingMonsterAndStopsDamage()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(PunchRepelsAnAttackingMonsterAndStopsDamage));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var employee = Object.FindFirstObjectByType<StoreEmployee>();
        var spawner = Object.FindFirstObjectByType<MonsterSpawner>();
        var cat = Object.FindFirstObjectByType<CatController>();
        var feedback = cat.GetComponent<CatPunchFeedback>();
        spawner.UseSeed(ControlledAnomalyTime.InOrderSeed);
        spawner.SetTiming(0.8f, 0.4f, 0.4f);
#if NEKO_TEST_VIDEO
        // Keep the real cat camera throughout the clip, looking down the approach route.
        ParkingLotLightAnomalyTests.MoveCat(cat, new Vector3(4.3f, 0f, -3.6f));
        cat.transform.rotation = Quaternion.LookRotation(Vector3.left);
#endif
        yield return WaitForSpawn(spawner);
        var monster = spawner.GetComponentInChildren<MonsterApproach>();
        spawner.SetTiming(30f, 12f, 8f); // Keep a single attacker during this case.
        Assert.That(monster.Target, Is.SameAs(employee));
        Assert.That(monster.HasReachedEmployee, Is.False);
        Assert.That(employee.CurrentHp, Is.EqualTo(employee.MaxHp));
        Assert.That(cat.HandlePunchInput(false), Is.False);
        Assert.That(feedback.SwingVisible, Is.False);
        Assert.That(feedback.HitSoundPlayCount, Is.Zero);

        float deadline = Time.time + 7f;
        while (employee.CurrentHp == employee.MaxHp && Time.time < deadline)
            yield return null;
        Assert.That(monster.HasReachedEmployee, Is.True);
        Assert.That(monster.IsAttacking, Is.True);
        Assert.That(employee.CurrentHp, Is.EqualTo(employee.MaxHp - 5));

        Vector3 center = monster.transform.position;
        ParkingLotLightAnomalyTests.MoveCat(cat, center - Vector3.right * 1.6f);
        cat.transform.rotation = Quaternion.LookRotation(Vector3.right);
        Assert.That(cat.HandlePunchInput(true), Is.False, "Punch should miss outside its reach.");
        yield return ObserveSwing(feedback, false);
        Assert.That(feedback.HitSoundPlayCount, Is.Zero);
        yield return new WaitForSeconds(0.52f);
        Assert.That(feedback.SwingVisible, Is.False);
        Assert.That(monster.IsAttacking, Is.True);

        ParkingLotLightAnomalyTests.MoveCat(cat, center - Vector3.right * 0.7f);
        cat.transform.rotation = Quaternion.LookRotation(Vector3.left);
        Assert.That(cat.HandlePunchInput(true), Is.False, "Punch should miss when facing away.");
        yield return ObserveSwing(feedback, false);
        Assert.That(feedback.HitSoundPlayCount, Is.Zero);
        yield return new WaitForSeconds(0.52f);

        cat.transform.rotation = Quaternion.LookRotation(Vector3.right);
        int hpBeforeHit = employee.CurrentHp;
        // Feed the action consumed by Fire1. The aim, raycast and feedback are the production path.
        Assert.That(cat.HandleRepairInput(true), Is.False, "The repair action cannot repel the monster.");
        Assert.That(monster.IsAttacking, Is.True);
        Assert.That(cat.HandlePunchInput(true), Is.True);
        Assert.That(feedback.UsesLeftPaw, Is.False);
        Assert.That(feedback.HitSoundPlayCount, Is.EqualTo(1));
        Assert.That(monster.IsAttacking, Is.False);
        yield return ObserveSwing(feedback, true);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return new WaitForSeconds(1.5f);
        Assert.That(feedback.SwingVisible, Is.False);
        Assert.That(feedback.HitVisible, Is.False);
        Assert.That(spawner.GetComponentsInChildren<MonsterApproach>(), Is.Empty);
        Assert.That(employee.CurrentHp, Is.EqualTo(hpBeforeHit));
        Assert.That(feedback.HitSoundPlayCount, Is.EqualTo(1));
    }

    private static IEnumerator ObserveSwing(CatPunchFeedback feedback, bool hit)
    {
        Assert.That(feedback.SwingVisible, Is.True);
        Assert.That(feedback.HitVisible, Is.EqualTo(hit));
        Rect start = feedback.PawBounds;
        yield return new WaitForSeconds(0.14f);
        Assert.That(feedback.SwingVisible, Is.True);
        Assert.That(feedback.HitVisible, Is.EqualTo(hit));
        Rect swing = feedback.PawBounds;
        Assert.That(swing.center.x, Is.LessThan(start.center.x));
        Assert.That(swing.center.y, Is.LessThan(Screen.height));
#if NEKO_TEST_VIDEO
        yield return new WaitForEndOfFrame();
        Color32 paw = ReadScreenPixel(swing.center);
        Assert.That(paw.r - paw.b, Is.GreaterThan(25), "Rendered frame should contain the warm paw.");
        Color32 center = ReadScreenPixel(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
        bool amber = center.r > 180 && center.g > 120 && center.g - center.b > 45;
        Assert.That(amber, Is.EqualTo(hit), "The amber hit mark must appear only on a hit.");
#endif
    }

#if NEKO_TEST_VIDEO
    private static Color32 ReadScreenPixel(Vector2 guiPosition)
    {
        var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
        pixel.ReadPixels(new Rect((int)guiPosition.x, Screen.height - 1 - (int)guiPosition.y, 1, 1), 0, 0);
        pixel.Apply();
        Color32 color = pixel.GetPixels32()[0];
        Object.Destroy(pixel);
        return color;
    }
#endif

    [UnityTest]
    public IEnumerator LethalAttackShowsGameOverInsteadOfDawn()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(LethalAttackShowsGameOverInsteadOfDawn));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var employee = Object.FindFirstObjectByType<StoreEmployee>();
        var spawner = Object.FindFirstObjectByType<MonsterSpawner>();
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var ending = Object.FindFirstObjectByType<DawnEnding>();
        var cat = Object.FindFirstObjectByType<CatController>();
        var camera = Camera.main;
        Color nightSky = camera.backgroundColor;
        clock.ShiftDurationSeconds = 10f;
        float nominalDawn = Time.time + clock.ShiftDurationSeconds;
        employee.TakeDamage(employee.MaxHp - 10);
        spawner.UseSeed(ControlledAnomalyTime.InOrderSeed);
        spawner.SetTiming(0.8f, 0.4f, 0.4f);
#if NEKO_TEST_VIDEO
        FrameCheckout();
#endif
        yield return WaitForSpawn(spawner);
        spawner.SetTiming(30f, 12f, 8f);
        Assert.That(ending.GetComponent<UIDocument>(), Is.Null);

        float deadline = Time.time + 8f;
        while (ending.GetComponent<UIDocument>() == null && Time.time < deadline)
            yield return null;
        var panel = ending.GetComponent<UIDocument>();
        Assert.That(panel, Is.Not.Null);
        Assert.That(employee.CurrentHp, Is.Zero);
        Assert.That(employee.IsDead, Is.True);
        Assert.That(clock.IsGameOver, Is.True);
        Assert.That(cat.enabled, Is.False);
        Assert.That(panel.rootVisualElement.Q<Label>("game-over-message")?.text, Is.EqualTo("Game over"));
        Assert.That(panel.rootVisualElement.Q<Button>("return-to-title"), Is.Not.Null);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        while (Time.time < nominalDawn + 0.5f)
            yield return null;
        Assert.That(clock.IsDawn, Is.False);
        Assert.That(camera.backgroundColor, Is.EqualTo(nightSky));
        Assert.That(ending.GetComponents<UIDocument>(), Has.Length.EqualTo(1));
        Assert.That(panel.rootVisualElement.Q<Label>("ending-message"), Is.Null);
        Assert.That(spawner.GetComponentsInChildren<MonsterApproach>(), Is.Empty);
    }

    private static IEnumerator WaitForSpawn(MonsterSpawner spawner)
    {
        float deadline = Time.time + 3f;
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
