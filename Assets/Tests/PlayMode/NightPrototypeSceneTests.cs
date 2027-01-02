using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class NightPrototypeSceneTests
{
    private const float StepSeconds = 1f / 15f;
    private NightPrototypeScene scene;
    private CatController cat;
    private Camera eye;

    [UnityTest]
    public IEnumerator ShoppingClerkWorkAndConcealedMagicLeadToDawn()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(ShoppingClerkWorkAndConcealedMagicLeadToDawn));
#endif
        yield return Enter(17.8f);
        int stock = scene.RemainingStock;
        Transform clerkStart = scene.Clerk;
        Vector3 register = clerkStart.position;
        yield return Until(() => scene.State.Customers.Count == 1, 2f);
        Assert.That(scene.HasAudibleSteps(0), Is.True);
        yield return Until(() => scene.State.Customers[0].Stage == ShoppingStage.TakingItem, 7f);
        Assert.That(scene.RemainingStock, Is.EqualTo(stock - 1));
        Assert.That(scene.CustomerBody(0).Find("Basket item").gameObject.activeSelf, Is.True);
        bool workedAwayFromRegister = false;
        for (int i = 0; i < 65 && scene.State.Customers[0].Stage != ShoppingStage.Leaving; i++)
        {
            if (scene.Activity != ClerkActivity.AtRegister)
                workedAwayFromRegister |= Vector3.Distance(scene.Clerk.position, register) > 0.05f;
            bool waiting = scene.State.HasCustomerAtRegister;
            yield return Advance();
            if (waiting && scene.State.HasCustomerAtRegister)
                Assert.That(scene.Activity, Is.EqualTo(ClerkActivity.AtRegister));
        }
        Assert.That(workedAwayFromRegister, Is.True);
        Assert.That(scene.State.Customers[0].Stage, Is.EqualTo(ShoppingStage.Leaving));
        yield return Walk(new Vector3(1.60f, 0f, 6.48f));
        yield return Walk(new Vector3(-0.48f, 0f, 6.48f));

        yield return Until(() => scene.State.Customers[0].Stage == ShoppingStage.Done &&
            scene.State.Customers[1].Stage == ShoppingStage.AtRegister, 3f);
        Assert.That(scene.RemainingStock, Is.EqualTo(stock - 1));
        Assert.That(scene.HasAudibleSteps(1), Is.False);
        Assert.That(scene.CustomerBody(1).Find("Contact shadow").localPosition.x, Is.LessThan(0f));
        Assert.That(scene.CustomerBody(0).gameObject.activeSelf, Is.False);
        Physics.SyncTransforms();
        Vector3 clerkEye = scene.Clerk.position + Vector3.up * 1.36f;
        Assert.That(Physics.Linecast(clerkEye, eye.transform.position, out RaycastHit cover), Is.True);
        Assert.That(cover.collider.name, Is.EqualTo("Shelf cover"));
        Vector3 behindClerk = clerkEye - scene.Clerk.forward;
        Assert.That(scene.Perceive(behindClerk, behindClerk), Is.EqualTo(ClerkPerception.None));
        // This point is north of the shelf. Wait for a visitor visible around
        // its east corner while the clerk sees neither the caster nor the impact.
        NightMagicOutcome concealed = default;
        float deadline = scene.State.ElapsedSeconds + 3f;
        while (scene.State.ElapsedSeconds < deadline)
        {
            if (TryAimAtMonster(ClerkPerception.None))
            {
                concealed = scene.HandleMagicInput(true);
                break;
            }
            yield return Advance();
        }
        Assert.That(concealed.Result, Is.EqualTo(NightMagicResult.RepelledMonster));
        Assert.That(concealed.Perception, Is.EqualTo(ClerkPerception.None));
        Assert.That(concealed.GaugeDelta, Is.Zero);
        Assert.That(scene.State.AlertGauge, Is.Zero);
        Assert.That(scene.State.Experience, Is.EqualTo(10));
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return Until(() => scene.State.Phase != NightPhase.Running, 10f);
        Assert.That(scene.State.Phase, Is.EqualTo(NightPhase.Cleared));
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }

    [UnityTest]
    public IEnumerator WrongTargetIsCarriedOutWhileAMonsterKeepsApproaching()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(WrongTargetIsCarriedOutWhileAMonsterKeepsApproaching));
#endif
        yield return Enter(75f);
        yield return Until(() => scene.State.Customers.Count >= 2 && scene.CustomerBody(1).position.z > 0.75f, 8f);
        Transform visitor = scene.CustomerBody(0);
        Aim(visitor, 0.8f);
        Assert.That(FirstHit(out var hit) && hit.transform == visitor, Is.True, "The normal customer is the first hit.");
        Vector3 monster = scene.CustomerBody(1).position;
        Vector3 before = cat.transform.position;
        var outcome = scene.HandleMagicInput(true);
        Assert.That(outcome.EjectionReason, Is.EqualTo(EjectionReason.AngryCustomer));
        Assert.That(scene.Carrier, Is.EqualTo(visitor));
        Assert.That(scene.State.CatLocation, Is.EqualTo(CatLocation.EjectedOutside));
        Assert.That(cat.InputSuppressed, Is.True);
        Assert.That(cat.transform.position, Is.EqualTo(before));
        yield return Until(() => scene.IsCarrying, 4f);
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        Vector3 lifted = cat.transform.position;
        cat.Step(Vector2.up, Vector2.zero, StepSeconds);
        Assert.That(cat.transform.position, Is.EqualTo(lifted), "Walking input is suppressed while held.");
        yield return Advance(7);
        Assert.That(Vector3.Distance(lifted, cat.transform.position), Is.GreaterThan(0.12f));
        Assert.That(Vector3.Distance(monster, scene.CustomerBody(1).position), Is.GreaterThan(0.3f));
        yield return Until(() => scene.Carrier == null, 7f);
        Assert.That(cat.InputSuppressed, Is.False);
        Assert.That(cat.transform.position.z, Is.LessThan(-1f));
        Vector3 outsideMonster = scene.CustomerBody(1).position;
        yield return Advance(12);
        Assert.That(Vector3.Distance(outsideMonster, scene.CustomerBody(1).position), Is.GreaterThan(0.20f));
        yield return Until(() => scene.State.Phase != NightPhase.Running, 22f);
        Assert.That(scene.State.Phase, Is.EqualTo(NightPhase.Failed));
        Assert.That(scene.State.Experience, Is.Zero);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(1f);
#endif
    }

    [UnityTest]
    public IEnumerator VisibleMagicFillsGaugeAndClerkCarriesCatBeforeRearReturn()
    {
#if NEKO_TEST_VIDEO
        yield return VideoCapture.Begin(nameof(VisibleMagicFillsGaugeAndClerkCarriesCatBeforeRearReturn));
#endif
        yield return Enter(75f);
        yield return Walk(new Vector3(-1.75f, 0f, 4.22f));
        int visibleCasts = 0;
        float priorGauge = 0f;
        while (scene.State.ElapsedSeconds < 17f && scene.Carrier == null)
        {
            if (TryAimAtMonster(ClerkPerception.Direct))
            {
                NightMagicOutcome result = scene.HandleMagicInput(true);
                Assert.That(result.Perception, Is.EqualTo(ClerkPerception.Direct));
                Assert.That(result.GaugeDelta, Is.EqualTo(40f));
                visibleCasts++;
                if (result.EjectionReason == EjectionReason.None)
                {
                    Assert.That(result.Result, Is.EqualTo(NightMagicResult.RepelledMonster));
                    Assert.That(scene.State.AlertGauge, Is.GreaterThan(priorGauge));
                    priorGauge = scene.State.AlertGauge;
                }
            }
            if (scene.Carrier == null)
                yield return Advance();
        }
        Assert.That(visibleCasts, Is.EqualTo(3));
        Assert.That(scene.State.LastEjectionReason, Is.EqualTo(EjectionReason.ClerkGaugeFull));
        Assert.That(scene.Carrier, Is.EqualTo(scene.Clerk));
        Assert.That(scene.State.Experience, Is.EqualTo(20), "The full-gauge cast must not repel its target.");
        NightCustomerState attacker = null;
        foreach (NightCustomerState visitor in scene.State.Customers)
        {
            if (visitor.Kind == CustomerKind.Monster && visitor.IsActive)
                attacker = visitor;
        }
        Assert.That(attacker, Is.Not.Null, "The full-gauge cast leaves a live monster in the store.");
        Vector3 beforePickup = scene.CustomerBody(attacker.Id).position;
        yield return Until(() => scene.IsCarrying, 4f);
        Assert.That(scene.State.Phase, Is.EqualTo(NightPhase.Running), ReturnSnapshot(attacker));
#if NEKO_TEST_VIDEO
        VideoCapture.MarkPreview();
#endif
        yield return Until(() => scene.Carrier == null, 7f);
        Assert.That(scene.State.Phase, Is.EqualTo(NightPhase.Running), ReturnSnapshot(attacker));
        Assert.That(Vector3.Distance(beforePickup, scene.CustomerBody(attacker.Id).position), Is.GreaterThan(0.25f),
            ReturnSnapshot(attacker));
        Assert.That(cat.InputSuppressed, Is.False);
        Assert.That(scene.State.CatLocation, Is.EqualTo(CatLocation.EjectedOutside));
        yield return Walk(new Vector3(6.20f, 0f, -2.4f));
        yield return Walk(new Vector3(6.20f, 0f, 1.0f));
        Assert.That(scene.State.Phase, Is.EqualTo(NightPhase.Running), ReturnSnapshot(attacker));
        Assert.That(scene.State.CatLocation, Is.EqualTo(CatLocation.Returning), ReturnSnapshot(attacker));
        yield return Walk(new Vector3(6.20f, 0f, 11.15f));
        yield return Walk(new Vector3(3.50f, 0f, 11.15f));
        yield return Walk(new Vector3(3.50f, 0f, 9.50f));
        Assert.That(scene.State.Phase, Is.EqualTo(NightPhase.Running), ReturnSnapshot(attacker));
        Assert.That(scene.State.CatLocation, Is.EqualTo(CatLocation.Inside), ReturnSnapshot(attacker));
        Assert.That(cat.InputSuppressed, Is.False);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.65f);
#endif
    }

    private string ReturnSnapshot(NightCustomerState attacker) =>
        $"Night t={scene.State.ElapsedSeconds:F2}s, phase={scene.State.Phase}, location={scene.State.CatLocation}, " +
        $"cat={cat.transform.position:F2}, clerk={scene.Clerk.position:F2}, monster={scene.CustomerBody(attacker.Id).position:F2}, " +
        $"carrier={scene.Carrier?.name ?? "none"}.";

    private IEnumerator Enter(float duration)
    {
        yield return SceneManager.LoadSceneAsync("Title");
        var menu = Object.FindFirstObjectByType<TitleMenu>();
        Assert.That(menu, Is.Not.Null);
#if NEKO_TEST_VIDEO
        yield return new WaitForSeconds(0.5f);
#endif
        menu.StartNightPrototype();
        yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("NightPrototype"));
        scene = Object.FindFirstObjectByType<NightPrototypeScene>();
        Assert.That(scene, Is.Not.Null);
        Assert.That(Object.FindFirstObjectByType<CustomerEncounterScene>(), Is.Null);
        cat = Object.FindFirstObjectByType<CatController>();
        eye = Camera.main;
        scene.AutomaticTime = false;
        scene.ConfigureClock(14, duration);
    }

    private bool TryAimAtMonster(ClerkPerception perception)
    {
        foreach (NightCustomerState candidate in scene.State.Customers)
        {
            if (candidate.Kind != CustomerKind.Monster || !candidate.IsActive)
                continue;
            Transform target = scene.CustomerBody(candidate.Id);
            if (target.position.z < 0.4f)
                continue;
            Aim(target, 0.80f);
            if (FirstHit(out RaycastHit hit) && hit.transform == target &&
                scene.Perceive(eye.transform.position, hit.point, target) == perception)
                return true;
        }
        return false;
    }

    private bool FirstHit(out RaycastHit hit)
    {
        Physics.SyncTransforms();
        return Physics.Raycast(eye.transform.position, eye.transform.forward, out hit, 5.5f);
    }

    private void Aim(Transform target, float height) =>
        cat.PointView(target.position + Vector3.up * height - eye.transform.position);

    private IEnumerator Walk(Vector3 point)
    {
        for (int i = 0; i < 110; i++)
        {
            Vector3 direction = Vector3.ProjectOnPlane(point - cat.transform.position, Vector3.up);
            if (direction.magnitude <= 0.12f)
                yield break;
            cat.PointView(direction);
            float magnitude = Mathf.Min(1f, direction.magnitude / (2.5f * StepSeconds));
            cat.Step(new Vector2(0f, magnitude), Vector2.zero, StepSeconds);
            yield return Advance();
        }
        Assert.Fail($"Could not walk to {point}; stopped at {cat.transform.position}.");
    }

    private IEnumerator Until(Func<bool> condition, float seconds)
    {
        for (int i = 0; i < Mathf.CeilToInt(seconds / StepSeconds) && !condition(); i++)
            yield return Advance();
        Assert.That(condition(), Is.True);
    }

    private IEnumerator Advance(int frames = 1)
    {
        for (int i = 0; i < frames; i++)
        {
            scene.Tick(StepSeconds);
            yield return null;
        }
    }
}
