using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ParkingLotLightAnomalyTests
{
    [UnityTest]
    public IEnumerator ParkingLightFlickersAndSafeDwellRestoresAmbience()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(ParkingLightFlickersAndSafeDwellRestoresAmbience));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var anomalyTime = new ControlledAnomalyTime(clock);
        var cat = Object.FindFirstObjectByType<CatController>();
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        var streetlight = Object.FindFirstObjectByType<ParkingLotLightAnomaly>();
        Assert.That(GameObject.Find("ParkingLotSafeArea"), Is.Null);
        cat.enabled = false;
        var bulb = streetlight.GetComponentInChildren<Light>();
        var lamp = bulb.GetComponent<MeshRenderer>();
        var outside = streetlight.GetComponent<AudioSource>();
        var fridgeAudio = fridge.GetComponent<AudioSource>();
        Assert.That(outside.clip.name, Is.EqualTo("ParkingLotWind"));

        for (int phase = 0; phase < 2; phase++)
        {
            yield return ReachPatrolPoints(clock, cat);
            yield return anomalyTime.BeginNext();
            Assert.That(bulb.enabled, Is.True);
            Assert.That(outside.mute, Is.False);
            if (phase == 0)
            {
                MoveCat(cat, fridge.transform.position + Vector3.back * 0.5f);
                Assert.That(cat.HandleRepairInput(true), Is.True);
            }
            yield return WaitForResolution(clock, phase);
        }

        var fridgeClip = fridgeAudio.clip;
        bool fridgeMuted = fridgeAudio.mute;
        yield return ReachPatrolPoints(clock, cat);
        yield return anomalyTime.BeginNext();
        var safeArea = GameObject.Find("ParkingLotSafeArea");
        Assert.That(safeArea, Is.Not.Null);
        Assert.That(clock.IsAnomalyActive, Is.True);
        Assert.That(outside.mute, Is.True);
        MoveCat(cat, new Vector3(2.5f, 0f, -10f));
#if NEKO_TEST_VIDEO
        var view = Camera.main.transform;
        Quaternion viewRotation = view.localRotation;
        view.rotation = Quaternion.LookRotation(bulb.transform.position - view.position);
#endif
        yield return WaitForLight(bulb, false);
        Assert.That(lamp.material.GetColor("_EmissionColor"), Is.EqualTo(Color.black));
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return WaitForLight(bulb, true);
        Assert.That(lamp.material.GetColor("_EmissionColor").r, Is.GreaterThan(0f));
        yield return WaitForLight(bulb, false);
        AssertPending(clock, outside);
        Assert.That(fridgeAudio.clip, Is.SameAs(fridgeClip));
        Assert.That(fridgeAudio.mute, Is.EqualTo(fridgeMuted));
#if NEKO_TEST_VIDEO
        view.localRotation = viewRotation;
#endif

        MoveCat(cat, safeArea.transform.position);
        yield return new WaitForSeconds(1.65f);
        AssertPending(clock, outside);
        MoveCat(cat, new Vector3(0f, 0f, 3.8f));
        yield return new WaitForSeconds(0.2f);
        MoveCat(cat, safeArea.transform.position);
        yield return new WaitForSeconds(1.65f);
        AssertPending(clock, outside);
        yield return WaitForResolution(clock, 2);

        Assert.That(clock.IsAnomalyResolved(2), Is.True);
        Assert.That(bulb.enabled, Is.True);
        Assert.That(outside.mute, Is.False);
        Assert.That(safeArea.activeSelf, Is.False);
        yield return new WaitForSeconds(0.9f);
        Assert.That(clock.IsAnomalyActive, Is.False);
        Assert.That(bulb.enabled, Is.True);
        Assert.That(outside.mute, Is.False);
        cat.enabled = true;
    }

    private static void AssertPending(PatrolClock clock, AudioSource outside)
    {
        Assert.That(clock.IsAnomalyResolved(2), Is.False);
        Assert.That(outside.mute, Is.True);
    }

    internal static IEnumerator ReachPatrolPoints(PatrolClock clock, CatController cat)
    {
        for (int point = 1; point <= PatrolProgress.PointCount; point++)
        {
            var marker = clock.transform.Find($"PatrolPoint{point}").gameObject;
            Assert.That(marker.activeSelf, Is.True);
            MoveCat(cat, marker.transform.position);
            yield return null;
            Assert.That(marker.activeSelf, Is.False);
        }
    }

    internal static void MoveCat(CatController cat, Vector3 position)
    {
        var body = cat.GetComponent<CharacterController>();
        body.enabled = false;
        position.y = 0.02f;
        cat.transform.position = position;
        body.enabled = true;
    }

    private static IEnumerator WaitForLight(Light light, bool lit)
    {
        float deadline = Time.time + 4f;
        while (light.enabled != lit && Time.time < deadline)
            yield return null;
        Assert.That(light.enabled, Is.EqualTo(lit));
    }

    internal static IEnumerator WaitForResolution(PatrolClock clock, int phase)
    {
        float deadline = Time.time + 7f;
        while (!clock.IsAnomalyResolved(phase) && Time.time < deadline)
            yield return null;
        Assert.That(clock.IsAnomalyResolved(phase), Is.True, $"Anomaly {phase + 1} did not resolve.");
    }
}
