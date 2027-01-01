using NUnit.Framework;

// T24: CustomerEncounterLogic の EditMode テスト。
// 見抜く・隠れて魔法・見つかると外、の状態遷移と判定優先順位を固定する。
public class CustomerEncounterLogicTests
{
    private static CustomerEncounterLogic ObservingMonster()
    {
        var logic = new CustomerEncounterLogic();
        logic.StartEncounter(CustomerKind.Monster);
        logic.BeginObserving();
        return logic;
    }

    [Test]
    public void StartEncounterBeginsInArrivingAndMagicIsNotReady()
    {
        var logic = new CustomerEncounterLogic();
        Assert.That(logic.State, Is.Null);
        Assert.That(logic.TryUseMagic(true, false), Is.EqualTo(MagicResult.NotReady));

        CustomerEncounterState state = logic.StartEncounter(CustomerKind.Monster);

        Assert.That(state, Is.SameAs(logic.State));
        Assert.That(state.Kind, Is.EqualTo(CustomerKind.Monster));
        Assert.That(state.Phase, Is.EqualTo(EncounterPhase.Arriving));
        Assert.That(state.Experience, Is.Zero);
        Assert.That(state.JumpScareTriggered, Is.False);
        Assert.That(logic.TryUseMagic(true, false), Is.EqualTo(MagicResult.NotReady));
        Assert.That(state.Phase, Is.EqualTo(EncounterPhase.Arriving));
    }

    [Test]
    public void BeginObservingOnlyMovesArrivingToObserving()
    {
        var logic = new CustomerEncounterLogic();
        Assert.That(logic.BeginObserving(), Is.False);

        logic.StartEncounter(CustomerKind.Normal);
        Assert.That(logic.BeginObserving(), Is.True);
        Assert.That(logic.State.Phase, Is.EqualTo(EncounterPhase.Observing));
        Assert.That(logic.BeginObserving(), Is.False);
        Assert.That(logic.State.Phase, Is.EqualTo(EncounterPhase.Observing));
    }

    [Test]
    public void HiddenMagicOnMonsterRepelsAndGrantsExperience()
    {
        CustomerEncounterLogic logic = ObservingMonster();

        MagicResult result = logic.TryUseMagic(targetIsMonster: true, seenByClerk: false);

        Assert.That(result, Is.EqualTo(MagicResult.RepelledMonster));
        Assert.That(logic.State.Phase, Is.EqualTo(EncounterPhase.Repelled));
        Assert.That(logic.State.Experience, Is.EqualTo(CustomerEncounterLogic.ExperiencePerRepel));
        // 追い払った後は魔法を重ねられない（経験値の二重取り防止）。
        Assert.That(logic.TryUseMagic(true, false), Is.EqualTo(MagicResult.NotReady));
        Assert.That(logic.State.Experience, Is.EqualTo(CustomerEncounterLogic.ExperiencePerRepel));
    }

    [Test]
    public void SeenByClerkTakesPriorityOverRepelAndSendsCatOutside()
    {
        CustomerEncounterLogic logic = ObservingMonster();

        MagicResult result = logic.TryUseMagic(targetIsMonster: true, seenByClerk: true);

        Assert.That(result, Is.EqualTo(MagicResult.SpottedByClerk));
        Assert.That(logic.State.Phase, Is.EqualTo(EncounterPhase.CaughtOutside));
        Assert.That(logic.State.Experience, Is.Zero);
    }

    [Test]
    public void MagicOnNormalCustomerIsWrongTargetAndKeepsObserving()
    {
        CustomerEncounterLogic logic = ObservingMonster();

        MagicResult result = logic.TryUseMagic(targetIsMonster: false, seenByClerk: false);

        Assert.That(result, Is.EqualTo(MagicResult.WrongTarget));
        Assert.That(logic.State.Phase, Is.EqualTo(EncounterPhase.Observing));
        Assert.That(logic.State.Experience, Is.Zero);
        // 間違えた後でも、見抜き直して怪物に使えば成功できる。
        Assert.That(logic.TryUseMagic(true, false), Is.EqualTo(MagicResult.RepelledMonster));
    }

    [Test]
    public void SeenByClerkOnNormalCustomerStillGetsCatCaught()
    {
        CustomerEncounterLogic logic = ObservingMonster();

        MagicResult result = logic.TryUseMagic(targetIsMonster: false, seenByClerk: true);

        Assert.That(result, Is.EqualTo(MagicResult.SpottedByClerk));
        Assert.That(logic.State.Phase, Is.EqualTo(EncounterPhase.CaughtOutside));
    }

    [Test]
    public void ReturnFromOutsideGoesThroughReturningBackToObserving()
    {
        CustomerEncounterLogic logic = ObservingMonster();
        Assert.That(logic.BeginReturn(), Is.False);
        Assert.That(logic.CompleteReturn(), Is.False);

        logic.TryUseMagic(true, seenByClerk: true);
        Assert.That(logic.State.Phase, Is.EqualTo(EncounterPhase.CaughtOutside));
        // 店外にいる間は魔法で守れない。
        Assert.That(logic.TryUseMagic(true, false), Is.EqualTo(MagicResult.NotReady));
        Assert.That(logic.CompleteReturn(), Is.False);

        Assert.That(logic.BeginReturn(), Is.True);
        Assert.That(logic.State.Phase, Is.EqualTo(EncounterPhase.Returning));
        Assert.That(logic.TryUseMagic(true, false), Is.EqualTo(MagicResult.NotReady));

        Assert.That(logic.CompleteReturn(), Is.True);
        Assert.That(logic.State.Phase, Is.EqualTo(EncounterPhase.Observing));
        // 戻った後は再挑戦できる。
        Assert.That(logic.TryUseMagic(true, false), Is.EqualTo(MagicResult.RepelledMonster));
    }

    [Test]
    public void JumpScareTriggersOnlyOnceNearMonsterWhileObserving()
    {
        var logic = new CustomerEncounterLogic();
        logic.StartEncounter(CustomerKind.Monster);
        Assert.That(logic.TryTriggerJumpScare(true), Is.False);

        logic.BeginObserving();
        Assert.That(logic.TryTriggerJumpScare(false), Is.False);
        Assert.That(logic.State.JumpScareTriggered, Is.False);
        Assert.That(logic.TryTriggerJumpScare(true), Is.True);
        Assert.That(logic.State.JumpScareTriggered, Is.True);
        Assert.That(logic.TryTriggerJumpScare(true), Is.False);
    }

    [Test]
    public void JumpScareDoesNotTriggerForNormalCustomer()
    {
        var logic = new CustomerEncounterLogic();
        logic.StartEncounter(CustomerKind.Normal);
        logic.BeginObserving();

        Assert.That(logic.TryTriggerJumpScare(true), Is.False);
        Assert.That(logic.State.JumpScareTriggered, Is.False);
    }

    [Test]
    public void MarkFailedEndsEncounterUnlessAlreadyRepelled()
    {
        CustomerEncounterLogic caught = ObservingMonster();
        caught.TryUseMagic(true, seenByClerk: true);
        Assert.That(caught.MarkFailed(), Is.True);
        Assert.That(caught.State.Phase, Is.EqualTo(EncounterPhase.Failed));
        Assert.That(caught.BeginReturn(), Is.False);
        Assert.That(caught.TryUseMagic(true, false), Is.EqualTo(MagicResult.NotReady));

        CustomerEncounterLogic repelled = ObservingMonster();
        repelled.TryUseMagic(true, false);
        Assert.That(repelled.MarkFailed(), Is.False);
        Assert.That(repelled.State.Phase, Is.EqualTo(EncounterPhase.Repelled));
    }

    [Test]
    public void ExperienceCarriesOverToNextEncounter()
    {
        CustomerEncounterLogic logic = ObservingMonster();
        logic.TryUseMagic(true, false);
        int earned = logic.State.Experience;

        CustomerEncounterState next = logic.StartEncounter(CustomerKind.Monster);

        Assert.That(next.Phase, Is.EqualTo(EncounterPhase.Arriving));
        Assert.That(next.Experience, Is.EqualTo(earned));
        Assert.That(next.JumpScareTriggered, Is.False);
    }
}
