using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class OutdoorAmbienceTests
{
    [UnityTest]
    public IEnumerator OutdoorAmbienceFadesAtDoorAndMutesUntilAnomalyResolves()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(OutdoorAmbienceFadesAtDoorAndMutesUntilAnomalyResolves));
#endif
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        var cat = Object.FindFirstObjectByType<CatController>();
        cat.enabled = false;
        var clock = Object.FindFirstObjectByType<PatrolClock>();
        var anomalyTime = new ControlledAnomalyTime(clock);
        var fridge = Object.FindFirstObjectByType<FridgeSoundAnomaly>();
        var ambience = Object.FindFirstObjectByType<ParkingLotLightAnomaly>().GetComponent<AudioSource>();
        Assert.That(ambience.clip.name, Is.EqualTo("ParkingLotWind"));
        Assert.That(ambience.loop, Is.True);
        Assert.That(ambience.spatialBlend, Is.EqualTo(1f));
        Assert.That(ambience.rolloffMode, Is.EqualTo(AudioRolloffMode.Linear));
        Assert.That(ambience.minDistance, Is.EqualTo(4f));
        Assert.That(ambience.maxDistance, Is.EqualTo(14f));

        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, -6.5f));
        yield return null;
        Assert.That(ambience.volume, Is.Zero);
        Assert.That(ambience.mute, Is.False);
        ParkingLotLightAnomalyTests.MoveCat(cat, new Vector3(0f, 0f, -7.425f));
        yield return new WaitForSeconds(0.1f);
        Assert.That(ambience.volume, Is.EqualTo(0.325f).Within(0.01f));

        var outside = new Vector3(0f, 0f, -9.4f);
        yield return FridgeSoundAnomalyTests.WalkTo(cat, outside);
        yield return null;
        Assert.That(ambience.volume, Is.EqualTo(0.65f).Within(0.01f));
        Assert.That(ambience.mute, Is.False);
        float outdoorLevel = ambience.volume;
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.4f);
        VideoCapture.MarkPreview();
#endif
        for (int phase = 0; phase < 2; phase++)
        {
            yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
            yield return anomalyTime.BeginNext();
            if (phase == 0)
            {
                ParkingLotLightAnomalyTests.MoveCat(cat, fridge.transform.position + Vector3.back * 0.5f);
                Assert.That(cat.HandleRepairInput(true), Is.True);
            }
            yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, phase);
        }

        var fridgeAudio = fridge.GetComponent<AudioSource>();
        var fridgeClip = fridgeAudio.clip;
        bool fridgeMuted = fridgeAudio.mute;
        yield return ParkingLotLightAnomalyTests.ReachPatrolPoints(clock, cat);
        yield return anomalyTime.BeginNext();
        ParkingLotLightAnomalyTests.MoveCat(cat, outside);
        yield return new WaitForSeconds(0.2f);
        Assert.That(clock.IsAnomalyResolved(2), Is.False);
        Assert.That(ambience.volume, Is.EqualTo(outdoorLevel).Within(0.01f));
        Assert.That(ambience.mute, Is.True);
        Assert.That(fridgeAudio.clip, Is.SameAs(fridgeClip));
        Assert.That(fridgeAudio.mute, Is.EqualTo(fridgeMuted));

        var safeArea = GameObject.Find("ParkingLotSafeArea");
        ParkingLotLightAnomalyTests.MoveCat(cat, safeArea.transform.position);
        yield return ParkingLotLightAnomalyTests.WaitForResolution(clock, 2);
        ParkingLotLightAnomalyTests.MoveCat(cat, outside);
        yield return new WaitForSeconds(0.2f);
        Assert.That(ambience.volume, Is.EqualTo(outdoorLevel).Within(0.01f));
        Assert.That(ambience.mute, Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        cat.enabled = true;
    }
}
