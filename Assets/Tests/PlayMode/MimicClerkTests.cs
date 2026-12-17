using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class MimicClerkTests
{
    [UnityTest]
    public IEnumerator MimicRevealsOnlyWhenCatApproachesAndLooks()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(MimicRevealsOnlyWhenCatApproachesAndLooks));
#endif
        yield return StartPrototypeFromTitle();

        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MimicPrototype"));
        Assert.That(Object.FindFirstObjectByType<PatrolClock>(), Is.Null);
        Assert.That(Object.FindFirstObjectByType<MonsterSpawner>(), Is.Null);
        var cat = Object.FindFirstObjectByType<CatController>();
        var encounter = Object.FindFirstObjectByType<MimicClerkEncounter>();
        var camera = Camera.main;
        Assert.That(cat, Is.Not.Null);
        Assert.That(encounter, Is.Not.Null);
        Assert.That(encounter.OpeningLineVisible, Is.True, "The clerk line must be visible on entry.");
        Assert.That(cat.isActiveAndEnabled, Is.True, "The opening line must leave movement available.");
        Assert.That(camera, Is.Not.Null);
        Assert.That(camera.transform.parent, Is.EqualTo(cat.transform));
        Assert.That(camera.transform.localPosition.y, Is.EqualTo(0.30f).Within(0.02f));
        cat.enabled = false;

        var real = GameObject.Find("Clerk at Register").transform;
        var shelf = GameObject.Find("Entrance shelf back").GetComponent<BoxCollider>();
        var mimic = FindMimic();
        var fridge = GameObject.Find("Prototype refrigerated case");
        Assert.That(fridge, Is.Not.Null);
        var knockSource = fridge.GetComponentInChildren<AudioSource>();
        Assert.That(knockSource, Is.Not.Null);
        Assert.That(knockSource.spatialBlend, Is.EqualTo(1f));
        Assert.That(knockSource.playOnAwake, Is.False);
        Assert.That(knockSource.loop, Is.False);
        Assert.That(knockSource.rolloffMode, Is.EqualTo(AudioRolloffMode.Linear));
        Assert.That(knockSource.clip.channels, Is.EqualTo(1));
        Assert.That(knockSource.clip.length, Is.InRange(3f, 3.5f));
        float spawnDistance = Vector3.Distance(camera.transform.position, knockSource.transform.position);
        float spawnGain = knockSource.volume * (1f - Mathf.InverseLerp(
            knockSource.minDistance, knockSource.maxDistance, spawnDistance));
        Assert.That(spawnGain, Is.GreaterThan(0.6f), "The cue should retain level at the starting ear position.");
        var caseLighting = GameObject.Find("Prototype case lighting");
        Assert.That(caseLighting, Is.Not.Null);
        var floorSpill = caseLighting.transform.Find("Case light on aisle floor").GetComponent<Renderer>();
        var caseStrip = caseLighting.transform.Find("White case strip").GetComponent<Renderer>();
        var casePointLight = caseLighting.transform.Find("Refrigerated case point light").GetComponent<Light>();
        var aisleLight = caseLighting.transform.Find("Aisle fluorescent").GetComponent<Light>();
        var aisleDiffuser = caseLighting.transform.Find("Aisle fluorescent diffuser").GetComponent<Renderer>();
        float steadyCaseIntensity = casePointLight.intensity;
        float steadyAisleIntensity = aisleLight.intensity;
        int surfaceTint = Shader.PropertyToID("_Color");
        var surfaceProperties = new MaterialPropertyBlock();
        var caseSurfaces = new[] { floorSpill, caseStrip, aisleDiffuser };
        Vector3 spillPoint = floorSpill.transform.TransformPoint(new Vector3(-0.24f, -0.19f, 0f));
        var nearbyShelf = Array.Find(Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None),
            renderer => renderer.name == "Shelf Back" && renderer.bounds.center.x > 0f);
        Assert.That(nearbyShelf, Is.Not.Null);
        Vector3 lightPosition = casePointLight.transform.position;
        Assert.That(Vector3.Distance(lightPosition, nearbyShelf.bounds.ClosestPoint(lightPosition)),
            Is.LessThan(casePointLight.range), "The case should illuminate the adjacent shelf.");
        Assert.That(Vector3.Distance(lightPosition, real.position), Is.GreaterThan(casePointLight.range));
        Assert.That(Vector3.Distance(lightPosition, shelf.bounds.ClosestPoint(lightPosition)),
            Is.GreaterThan(casePointLight.range), "The reach should stop before the entrance shelf.");
        Assert.That(floorSpill.bounds.min.z, Is.GreaterThan(3.5f), "The floor spill should stay at the case end of the aisle.");
        var floorInView = camera.WorldToViewportPoint(spillPoint);
        Assert.That(floorInView.z, Is.GreaterThan(0f));
        Assert.That(floorInView.x, Is.InRange(0f, 1f));
        Assert.That(floorInView.y, Is.InRange(0f, 1f));
        Physics.SyncTransforms();
        Assert.That(BlockingCollider(camera, fridge.transform.position, fridge.transform), Is.SameAs(shelf));
        Assert.That(BlockingCollider(camera, spillPoint, caseLighting.transform), Is.Null,
            "A portion of the floor light must be visible even with the case hidden by the shelf.");
        Assert.That(aisleLight.type, Is.EqualTo(LightType.Spot));
        Assert.That(Vector3.Dot(aisleLight.transform.forward, Vector3.down), Is.GreaterThan(0.99f));
        float coneFloorRadius = aisleLight.transform.position.y *
            Mathf.Tan(aisleLight.spotAngle * 0.5f * Mathf.Deg2Rad);
        Assert.That(coneFloorRadius, Is.InRange(0.5f, 0.9f));
        Assert.That(aisleLight.range, Is.GreaterThan(aisleLight.transform.position.y));
        Assert.That(Vector3.Distance(aisleLight.transform.position, real.position), Is.GreaterThan(aisleLight.range));
        var otherLights = Array.FindAll(Object.FindObjectsByType<Light>(FindObjectsSortMode.None),
            light => light != casePointLight && light != aisleLight);
        var steadyIntensities = Array.ConvertAll(otherLights, light => light.intensity);
        Assert.That(otherLights, Has.Length.EqualTo(2));
        Assert.That(encounter.KnockPlayCount, Is.Zero);
        Assert.That(encounter.ReactionLineVisible, Is.False);
        Assert.That(mimic.gameObject.activeSelf, Is.False);
        yield return new WaitForSeconds(1.5f);
        Assert.That(encounter.OpeningLineVisible, Is.True);

        yield return WaitForStage(() => !encounter.OpeningLineVisible, "the end of the opening line");
        float quietStartedAt = Time.time;
        Assert.That(encounter.KnockPlayCount, Is.Zero);
        Assert.That(encounter.ReactionLineVisible, Is.False);
        yield return WaitForStage(() => encounter.KnockPlayCount > 0, "the knock");
        Assert.That(Time.time - quietStartedAt, Is.GreaterThan(2f));
        Assert.That(encounter.KnockPlayCount, Is.EqualTo(1));
        float faultStartedAt = Time.time;
        Assert.That(encounter.ReactionLineVisible, Is.False, "The knock must come before the excuse.");
        var lightTransitions = new List<float>();
        bool previouslyPowered = true;
        bool sawReaction = false;
        float elapsed;
        do
        {
            elapsed = Time.time - faultStartedAt;
            float level = casePointLight.intensity / steadyCaseIntensity;
            bool powered = level > 0.5f;
            Assert.That(level, Is.EqualTo(powered ? 1f : 0.02f).Within(0.001f), "The case light must switch without fading.");
            if (powered != previouslyPowered)
            {
                lightTransitions.Add(elapsed);
                previouslyPowered = powered;
            }

            Assert.That(caseLighting.activeInHierarchy, Is.True);
            Assert.That(aisleLight.intensity, Is.EqualTo(steadyAisleIntensity * level).Within(0.001f));
            for (int i = 0; i < otherLights.Length; i++)
            {
                Assert.That(otherLights[i].isActiveAndEnabled, Is.True);
                Assert.That(otherLights[i].intensity, Is.EqualTo(steadyIntensities[i]));
            }
            foreach (var surface in caseSurfaces)
            {
                surface.GetPropertyBlock(surfaceProperties);
                float fullAlpha = surface.sharedMaterial.GetColor(surfaceTint).a;
                Assert.That(surfaceProperties.GetColor(surfaceTint).a, Is.EqualTo(fullAlpha * level).Within(0.001f));
            }

            if (encounter.ReactionLineVisible)
            {
                sawReaction = true;
                Assert.That(mimic.gameObject.activeSelf, Is.False);
            }
            yield return null;
        } while (elapsed < 5.90f);

        Assert.That(lightTransitions, Has.Count.EqualTo(10), "Four brief interruptions and one long outage must each switch off and on.");
        for (int fourthStart = 6; fourthStart < lightTransitions.Count; fourthStart += 2)
        {
            Assert.That(lightTransitions[fourthStart] - lightTransitions[fourthStart - 6],
                Is.GreaterThan(1f), "No one-second window may contain four outage starts.");
        }

        float[] burstIntervals = { 0.18f, 0.28f, 0.26f, 0.21f, 0.24f, 0.29f, 0.22f };
        for (int i = 0; i < burstIntervals.Length; i++)
        {
            Assert.That(lightTransitions[i + 1] - lightTransitions[i],
                Is.EqualTo(burstIntervals[i]).Within(0.10f), $"Burst interval {i + 1}.");
        }

        Assert.That(lightTransitions[0], Is.InRange(0f, 0.24f));
        Assert.That(lightTransitions[7] - lightTransitions[0], Is.InRange(1.58f, 1.78f));
        Assert.That(lightTransitions[8] - lightTransitions[7], Is.InRange(2.05f, 2.35f));
        Assert.That(lightTransitions[9] - lightTransitions[8], Is.InRange(1.55f, 1.85f));
        Assert.That(casePointLight.intensity, Is.EqualTo(steadyCaseIntensity).Within(0.001f));
        Assert.That(encounter.KnockPlayCount, Is.EqualTo(1));
        Assert.That(sawReaction, Is.True);
        yield return WaitForStage(() => mimic.gameObject.activeSelf, "the clerk to appear behind the shelf");
        Assert.That(encounter.ReactionLineVisible, Is.False);
        var face = mimic.Find("Revealed Face");
        var focus = mimic.Find("Clerk Gaze Target");
        var shadow = real.Find("Clerk Contact Shadow").GetComponent<MeshRenderer>();
        Assert.That(shadow.enabled && shadow.gameObject.activeInHierarchy, Is.True);
        Assert.That(shadow.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
        Assert.That(shadow.sharedMaterial.mainTexture, Is.Not.Null);
        Assert.That(mimic.Find("Clerk Contact Shadow"), Is.Null);
        Assert.That(mimic.Find("Uniform").GetComponent<Renderer>().sharedMaterial,
            Is.SameAs(real.Find("Uniform").GetComponent<Renderer>().sharedMaterial));
        foreach (var part in mimic.GetComponentsInChildren<Renderer>(true))
            Assert.That(part.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));

        Vector3 shadowInView = camera.WorldToViewportPoint(shadow.bounds.center);
        Assert.That(shadowInView.z, Is.GreaterThan(0f));
        Assert.That(shadowInView.x, Is.InRange(0f, 1f));
        Assert.That(shadowInView.y, Is.InRange(0f, 1f));
        Assert.That(Vector3.Dot(mimic.forward, mimic.position - camera.transform.position),
            Is.LessThan(0f), "The cat starts on the back side of the clerk model.");
        Physics.SyncTransforms();
        AssertClerkVisible(camera, real);
        Assert.That(mimic.gameObject.activeInHierarchy, Is.True);
        foreach (var part in mimic.GetComponentsInChildren<Renderer>())
        {
            Assert.That(part.enabled, Is.True);
            foreach (Vector3 corner in Corners(part.bounds))
                Assert.That(BlockingCollider(camera, corner, mimic), Is.SameAs(shelf),
                    $"{part.name} must be hidden by the shelf from the starting eye position.");
        }

        Quaternion startingView = camera.transform.rotation;
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, -1.35f));
        Assert.That(Quaternion.Angle(camera.transform.rotation, startingView), Is.LessThan(0.01f),
            "The shelf should clear with a short walk straight ahead.");
        AssertClerkVisible(camera, mimic);
        Assert.That(encounter.RevealStarted, Is.False, "Discovering the clerk from here must not start the reveal.");

        camera.transform.LookAt(focus);
        yield return null;
        Assert.That(encounter.RevealStarted, Is.False, "Looking from far away must not start the reveal.");
        Assert.That(face.gameObject.activeSelf, Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, 0.2f));
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.25f, 0f, 4.8f));
        Vector3 difference = mimic.position - cat.transform.position;
        Assert.That(new Vector2(difference.x, difference.z).magnitude, Is.LessThan(2f));
        Vector3 towardCamera = Vector3.ProjectOnPlane(camera.transform.position - mimic.position, Vector3.up);
        camera.transform.rotation = Quaternion.LookRotation(Vector3.Cross(towardCamera, Vector3.up));
        yield return null;
        Assert.That(encounter.RevealStarted, Is.False, "Walking close without looking must not start the reveal.");
        Assert.That(face.gameObject.activeSelf, Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.65f);
#endif

        camera.transform.LookAt(focus);
        Quaternion gaze = camera.transform.rotation;
        Vector3 eyePosition = camera.transform.position;
        yield return new WaitForSeconds(0.75f);
        Assert.That(encounter.RevealStarted && face.gameObject.activeInHierarchy, Is.True);
        Assert.That(face.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
        Assert.That(Vector3.Dot(-mimic.forward, towardCamera.normalized), Is.GreaterThan(0.98f));
        Assert.That(Quaternion.Angle(camera.transform.rotation, gaze), Is.LessThan(0.01f));
        Assert.That(camera.transform.position, Is.EqualTo(eyePosition));
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return WaitForStage(() => !mimic.gameObject.activeSelf, "the silent disappearance");
        Assert.That(encounter.KnockPlayCount, Is.EqualTo(1));
        Assert.That(mimic.GetComponentsInChildren<AudioSource>(true), Is.Empty);
        Assert.That(caseLighting.activeInHierarchy, Is.True);
        Assert.That(encounter.ReactionLineVisible, Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }

    [UnityTest]
    public IEnumerator EarlyArrivalDoesNotSkipTheOpeningOrSpawnTheClerkInView()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(EarlyArrivalDoesNotSkipTheOpeningOrSpawnTheClerkInView));
#endif
        yield return StartPrototypeFromTitle();
        var encounter = Object.FindFirstObjectByType<MimicClerkEncounter>();
        var cat = Object.FindFirstObjectByType<CatController>();
        var view = Camera.main.transform;
        var mimic = FindMimic();
        var focus = mimic.Find("Clerk Gaze Target");
        Assert.That(encounter.OpeningLineVisible, Is.True);
        Assert.That(cat.isActiveAndEnabled, Is.True);
        cat.enabled = false;
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(0f, 0f, 2.5f));
        var aisleDiffuser = GameObject.Find("Aisle fluorescent diffuser").transform;
        Vector3 shaftCenter = aisleDiffuser.position;
        Vector3 litFloor = new Vector3(shaftCenter.x, 0.009f, shaftCenter.z);
        view.LookAt(Vector3.Lerp(litFloor, shaftCenter, 0.5f) + Vector3.right * 0.55f);
        AssertPointInView(Camera.main, shaftCenter);
        AssertPointInView(Camera.main, litFloor);
        Assert.That(BlockingCollider(Camera.main, litFloor, aisleDiffuser), Is.Null);
        yield return WaitForStage(() => encounter.KnockPlayCount == 1, "the near view of the fault");
        yield return new WaitForSeconds(1.85f);
        yield return FridgeSoundAnomalyTests.WalkTo(cat, new Vector3(2.25f, 0f, 4.8f));
        Vector3 direction = Vector3.ProjectOnPlane(focus.position - cat.transform.position, Vector3.up);
        Assert.That(direction.magnitude, Is.LessThan(2f));
        view.LookAt(focus);
        Quaternion gaze = view.rotation;
        yield return WaitForStage(() => encounter.ReactionLineVisible, "the clerk's excuse");
        Assert.That(encounter.KnockPlayCount, Is.EqualTo(1));
        Assert.That(mimic.gameObject.activeSelf, Is.False);
        Assert.That(encounter.RevealStarted, Is.False);
        yield return WaitForStage(() => !encounter.ReactionLineVisible, "the end of the excuse");
        yield return new WaitForSeconds(0.4f);
        Assert.That(mimic.gameObject.activeSelf, Is.False, "The clerk's spot is still in view.");
        Assert.That(Quaternion.Angle(view.rotation, gaze), Is.LessThan(0.01f));

        view.LookAt(view.position - direction);
        yield return WaitForStage(() => mimic.gameObject.activeSelf, "the clerk to appear out of view");
        Assert.That(encounter.RevealStarted, Is.False);
        view.LookAt(focus);
        yield return WaitForStage(() => mimic.Find("Revealed Face").gameObject.activeInHierarchy,
            "the face to be revealed after looking back");
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return WaitForStage(() => !mimic.gameObject.activeSelf, "the silent disappearance");
        Assert.That(encounter.KnockPlayCount, Is.EqualTo(1));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }

    private static IEnumerator StartPrototypeFromTitle()
    {
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        menu.StartMimicPrototype();
        yield return null;
    }

    private static Transform FindMimic()
    {
        var root = Array.Find(SceneManager.GetActiveScene().GetRootGameObjects(),
            candidate => candidate.name == "Clerk at Back of Aisle");
        Assert.That(root, Is.Not.Null);
        return root.transform;
    }

    private static IEnumerator WaitForStage(Func<bool> condition, string stage)
    {
        float deadline = Time.time + 9f;
        while (!condition() && Time.time < deadline)
            yield return null;
        Assert.That(condition(), Is.True, $"Timed out waiting for {stage}.");
    }

    private static void AssertClerkVisible(Camera camera, Transform clerk)
    {
        foreach (string partName in new[] { "Uniform", "Head" })
        {
            Vector3 point = clerk.Find(partName).GetComponent<Renderer>().bounds.center;
            AssertPointInView(camera, point);
            Assert.That(BlockingCollider(camera, point, clerk), Is.Null, $"{clerk.name} {partName} must be visible.");
        }
    }

    private static void AssertPointInView(Camera camera, Vector3 point)
    {
        Vector3 viewport = camera.WorldToViewportPoint(point);
        Assert.That(viewport.z, Is.GreaterThan(0f));
        Assert.That(viewport.x, Is.InRange(0f, 1f));
        Assert.That(viewport.y, Is.InRange(0f, 1f));
    }

    private static Collider BlockingCollider(Camera camera, Vector3 point, Transform clerk)
    {
        Vector3 eye = camera.transform.position;
        Vector3 origin = eye + (point - eye).normalized * 0.18f;
        if (Physics.Linecast(origin, point, out RaycastHit hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.transform != clerk && !hit.transform.IsChildOf(clerk))
            return hit.collider;

        return null;
    }

    private static IEnumerable<Vector3> Corners(Bounds bounds)
    {
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
            yield return bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
    }
}
