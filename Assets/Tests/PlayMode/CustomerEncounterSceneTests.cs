using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class CustomerEncounterSceneTests
{
    private static readonly Vector3 Concealed = new(-2.2f, 0f, 6.65f);
    private static readonly Vector3 Exposed = new(-4.2f, 0f, 4.4f);

    private CustomerEncounterScene scene;
    private CatController cat;

    [UnityTest]
    public IEnumerator HiddenMagicRepelsOnlyTheSuspiciousCustomerAndAwardsExperience()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(HiddenMagicRepelsOnlyTheSuspiciousCustomerAndAwardsExperience));
#endif
        yield return EnterFromTitle();
        Assert.That(scene.NormalShadow.GetComponent<Renderer>().enabled, Is.True);
        Assert.That(scene.MonsterShadow, Is.Null);
        Assert.That(scene.NormalCustomer.gameObject.activeInHierarchy, Is.True);
        Assert.That(scene.Monster.gameObject.activeInHierarchy, Is.True);
        yield return Walk(new Vector3(1.6f, 0f, 6.65f));
        Aim(scene.NormalCustomer, 0.2f);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.7f);
        Aim(scene.Monster, 0.2f);
        yield return new WaitForSeconds(0.7f);
#endif
        Assert.That(scene.State.JumpScareTriggered, Is.False, "Observing from afar must not trigger the head turn.");

        cat.PointView(Vector3.back);
        yield return Walk(Concealed, keepGaze: true);
        Assert.That(scene.IsSeenByClerk(), Is.False);

        Aim(scene.NormalCustomer, 0.80f);
        Assert.That(scene.HandleMagicInput(true), Is.EqualTo(MagicResult.WrongTarget));
        Assert.That(scene.State.Experience, Is.Zero);
        Assert.That(scene.NormalCustomer.gameObject.activeInHierarchy, Is.True);
        Assert.That(scene.CurrentCue, Is.EqualTo(CustomerEncounterScene.Cue.WrongTarget));
        Assert.That(scene.State.JumpScareTriggered, Is.False, "Looking at the normal customer does not trigger the scare.");
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.65f);
#endif
        Quaternion bodyFacing = scene.Monster.rotation;
        Aim(scene.Monster, 1.42f);
        yield return Until(() => scene.State.JumpScareTriggered, 1f);
        Assert.That(Quaternion.Angle(scene.MonsterHead.localRotation, Quaternion.identity), Is.GreaterThan(75f));
        Assert.That(scene.Monster.rotation, Is.EqualTo(bodyFacing), "Only the head turns.");
#if NEKO_TEST_VIDEO
        yield return null;
        VideoCapture.MarkPreview();
#endif
        yield return Until(() => Quaternion.Angle(scene.MonsterHead.localRotation, Quaternion.identity) < 1f, 1f);
        yield return Walk(new Vector3(-2.2f, 0f, 6.05f));
        yield return Walk(Concealed);
        Aim(scene.Monster, 1.42f);
        yield return new WaitForSeconds(0.35f);
        Assert.That(Quaternion.Angle(scene.MonsterHead.localRotation, Quaternion.identity), Is.LessThan(1f));
        Aim(scene.Monster, 0.80f);
        Assert.That(scene.HandleMagicInput(false), Is.EqualTo(MagicResult.NotReady));
        Assert.That(scene.HandleMagicInput(true), Is.EqualTo(MagicResult.RepelledMonster));
        Assert.That(scene.State.Phase, Is.EqualTo(EncounterPhase.Repelled));
        Assert.That(scene.State.Experience, Is.EqualTo(10));
        Assert.That(scene.CurrentCue, Is.EqualTo(CustomerEncounterScene.Cue.Success));
        Assert.That(scene.Monster.gameObject.activeSelf, Is.False);
        Assert.That(scene.HandleMagicInput(true), Is.EqualTo(MagicResult.NotReady));
        Assert.That(scene.State.Experience, Is.EqualTo(10));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }

    [UnityTest]
    public IEnumerator SeenMagicEjectsCatAndRearDoorAllowsRetry()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(SeenMagicEjectsCatAndRearDoorAllowsRetry));
#endif
        yield return EnterFromTitle();
        yield return CastInClerkSight();
        Vector3 firstPosition = scene.Monster.position;
        yield return Walk(new Vector3(6.25f, 0f, -1.25f));
        yield return Walk(new Vector3(6.25f, 0f, 1.0f));
        Assert.That(scene.State.Phase, Is.EqualTo(EncounterPhase.Returning));
        Assert.That(scene.HandleMagicInput(true), Is.EqualTo(MagicResult.NotReady));
        Assert.That(Vector3.Distance(firstPosition, scene.Monster.position), Is.GreaterThan(0.25f));
        yield return Walk(new Vector3(6.25f, 0f, 11.25f));
        yield return Walk(new Vector3(3.5f, 0f, 11.25f));
        Assert.That(scene.State.Phase, Is.EqualTo(EncounterPhase.Returning));
        yield return Walk(new Vector3(3.5f, 0f, 9.1f));
        Assert.That(scene.State.Phase, Is.EqualTo(EncounterPhase.Observing));
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return Walk(new Vector3(0.4f, 0f, 8.65f));
        yield return Walk(new Vector3(-2.75f, 0f, 8.65f));
        yield return Walk(new Vector3(-2.75f, 0f, 6.45f));
        Aim(scene.Monster, 0.80f);
        Assert.That(scene.IsSeenByClerk(), Is.False);
        Assert.That(scene.HandleMagicInput(true), Is.EqualTo(MagicResult.RepelledMonster));
        Assert.That(scene.State.Experience, Is.EqualTo(10));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }

    [UnityTest]
    public IEnumerator StayingOutsideLetsTheCustomerReachTheClerk()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(StayingOutsideLetsTheCustomerReachTheClerk));
#endif
        yield return EnterFromTitle();
        yield return CastInClerkSight();
        float openingDistance = Vector3.Distance(scene.Clerk.position, scene.Monster.position);
        // Stay outside and observe through the rear window beside the clerk's aisle.
        yield return Walk(new Vector3(6.25f, 0f, -1.25f));
        yield return Walk(new Vector3(6.25f, 0f, 11.25f));
        yield return Walk(new Vector3(-3.8f, 0f, 11.25f));
        yield return Walk(new Vector3(-3.8f, 0f, 10.43f));
        Assert.That(scene.State.Phase, Is.EqualTo(EncounterPhase.Returning));
        Aim(scene.Monster, 0.72f);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        float deadline = Time.time + 26f;
        while (scene.State.Phase != EncounterPhase.Failed && Time.time < deadline)
        {
            Aim(scene.Monster, 0.72f);
            yield return null;
        }
        Assert.That(scene.State.Phase, Is.EqualTo(EncounterPhase.Failed));
        Assert.That(Vector3.Distance(scene.Clerk.position, scene.Monster.position), Is.LessThan(0.65f));
        Assert.That(Vector3.Distance(scene.Clerk.position, scene.Monster.position), Is.LessThan(openingDistance));
        Assert.That(scene.CurrentCue, Is.EqualTo(CustomerEncounterScene.Cue.Failure));
        Assert.That(scene.State.Experience, Is.Zero);
        Assert.That(cat.InputSuppressed, Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }

    private IEnumerator EnterFromTitle()
    {
        yield return SceneManager.LoadSceneAsync("Title");
        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
        Assert.That(TitleMenu.VersionText, Does.StartWith($"ver. {Application.version}"));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.55f);
#endif
        menu.StartCustomerEncounter();
        yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("CustomerEncounterPrototype"));
        scene = Object.FindFirstObjectByType<CustomerEncounterScene>();
        cat = Object.FindFirstObjectByType<CatController>();
        Assert.That(scene, Is.Not.Null);
        Assert.That(cat, Is.Not.Null);
        Assert.That(scene.State.Phase, Is.EqualTo(EncounterPhase.Arriving));
        Assert.That(scene.CurrentCue, Is.EqualTo(CustomerEncounterScene.Cue.Watch));
        Assert.That(scene.HandleMagicInput(true), Is.EqualTo(MagicResult.NotReady));
        Assert.That(Object.FindFirstObjectByType<PatrolClock>(), Is.Null);
        yield return Until(() => scene.State.Phase == EncounterPhase.Observing, 7f);
        Assert.That(scene.CurrentCue, Is.EqualTo(CustomerEncounterScene.Cue.Cast));
    }

    private IEnumerator CastInClerkSight()
    {
        yield return Walk(new Vector3(1.6f, 0f, 4.4f));
        // Stay far enough into the west aisle that Walk's stopping tolerance
        // cannot leave the camera aiming through the corner of the shelf.
        yield return Walk(Exposed);
        Aim(scene.Monster, 0.80f);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.65f);
#endif
        Assert.That(scene.State.Phase, Is.EqualTo(EncounterPhase.Observing));
        Assert.That(scene.IsSeenByClerk(), Is.True);
        Physics.SyncTransforms();
        Transform camera = Camera.main.transform;
        float targetDistance = Vector3.Distance(camera.position, scene.Monster.position + Vector3.up * 0.80f);
        bool hitTarget = Physics.Raycast(camera.position, camera.forward, out RaycastHit hit, targetDistance);
        Assert.That(hitTarget ? hit.transform : null, Is.EqualTo(scene.Monster),
            $"The monster should be the first collider from {camera.position:F3}. Hit: {hit.collider?.name ?? "nothing"}.");
        Assert.That(scene.HandleMagicInput(true), Is.EqualTo(MagicResult.SpottedByClerk));
        Assert.That(scene.State.Phase, Is.EqualTo(EncounterPhase.CaughtOutside));
        Assert.That(scene.CurrentCue, Is.EqualTo(CustomerEncounterScene.Cue.Return));
        Assert.That(cat.transform.position.z, Is.LessThan(0f));
        Assert.That(cat.InputSuppressed, Is.False);
        Assert.That(scene.State.Experience, Is.Zero);
        Assert.That(scene.Monster.gameObject.activeSelf, Is.True);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.65f);
#endif
    }

    private void Aim(Transform target, float height)
    {
        cat.PointView(target.position + Vector3.up * height - Camera.main.transform.position);
    }

    private IEnumerator Walk(Vector3 target, bool keepGaze = false)
    {
        float deadline = Time.time + 8f;
        while (Time.time < deadline)
        {
            Vector3 delta = Vector3.ProjectOnPlane(target - cat.transform.position, Vector3.up);
            if (delta.magnitude <= 0.09f)
                yield break;

            if (!keepGaze)
                cat.PointView(delta);
            var direction = new Vector2(Vector3.Dot(delta, cat.transform.right), Vector3.Dot(delta, cat.transform.forward));
            float speed = Mathf.Min(1f, delta.magnitude / (2.5f * Time.deltaTime));
            cat.Step(direction.normalized * speed, Vector2.zero, Time.deltaTime);
            yield return null;
        }
        Assert.Fail($"Cat could not walk to {target}; stopped at {cat.transform.position}.");
    }

    private static IEnumerator Until(Func<bool> condition, float timeout)
    {
        float deadline = Time.time + timeout;
        while (!condition() && Time.time < deadline)
            yield return null;
        Assert.That(condition(), Is.True);
    }
}
