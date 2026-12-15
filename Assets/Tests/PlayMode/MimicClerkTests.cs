using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MimicClerkTests
{
    [UnityTest]
    public IEnumerator MimicRevealsOnlyWhenCatApproachesAndLooks()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(MimicRevealsOnlyWhenCatApproachesAndLooks));
#endif
        yield return SceneManager.LoadSceneAsync("Title", LoadSceneMode.Single);
        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        menu.StartMimicPrototype();
        yield return null;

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
        var mimic = GameObject.Find("Clerk at Back of Aisle").transform;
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
        yield return new WaitForSeconds(1.5f);
        Assert.That(encounter.OpeningLineVisible, Is.True, "The line must stay up long enough to read.");
        yield return new WaitForSeconds(3f);
        Assert.That(encounter.OpeningLineVisible, Is.False, "The line must clear without player input.");

        camera.transform.LookAt(focus);
        yield return null;
        Assert.That(encounter.RevealStarted, Is.False, "Looking from far away must not start the reveal.");
        Assert.That(face.gameObject.activeSelf, Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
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
        yield return new WaitForSeconds(2f);
#endif
    }
}
