using NUnit.Framework;

// T25: NightFlowLogic の EditMode テスト。
// 見ていない魔法でゲージ増加ゼロ／間接知覚の増加／満タン排出／誤射即時排出／
// ゲージ減少／レジ優先とシード再現性／買い物段階遷移を固定する。
public class NightFlowLogicTests
{
    private static NightFlowLogic LogicWith(params CustomerKind[] kinds)
    {
        var logic = new NightFlowLogic(seed: 42, nightDurationSeconds: 600f);
        logic.EnqueueCustomers(kinds);
        return logic;
    }

    [Test]
    public void CustomersSpawnInOrderWithTellsOnlyOnMonsters()
    {
        NightFlowLogic logic = LogicWith(
            CustomerKind.Normal, CustomerKind.Monster, CustomerKind.Monster);

        NightCustomerState normal = logic.SpawnNextCustomer();
        NightCustomerState monster1 = logic.SpawnNextCustomer();
        NightCustomerState monster2 = logic.SpawnNextCustomer();

        Assert.That(normal.Kind, Is.EqualTo(CustomerKind.Normal));
        Assert.That(normal.Tells, Is.EqualTo(CustomerTell.None));
        Assert.That(normal.ShelfItemDecreases, Is.True);

        Assert.That(monster1.Kind, Is.EqualTo(CustomerKind.Monster));
        Assert.That(monster1.Tells, Is.Not.EqualTo(CustomerTell.None));
        // 影以外の要素も含まれる。
        Assert.That(monster1.Tells & ~CustomerTell.WrongShadow,
            Is.Not.EqualTo(CustomerTell.None));
        Assert.That(monster1.ShelfItemDecreases, Is.False);

        // 怪物ごとに違和感セットが変わる。
        Assert.That(monster2.Tells, Is.Not.EqualTo(monster1.Tells));

        Assert.That(logic.SpawnNextCustomer(), Is.Null);
        Assert.That(logic.State.WaitingCustomerCount, Is.Zero);
    }

    [Test]
    public void ShoppingStageAdvancesThroughRegisterToDone()
    {
        NightFlowLogic logic = LogicWith(CustomerKind.Normal);
        NightCustomerState customer = logic.SpawnNextCustomer();

        Assert.That(customer.Stage, Is.EqualTo(ShoppingStage.Entering));
        Assert.That(logic.AdvanceShoppingStage(customer.Id), Is.True);
        Assert.That(customer.Stage, Is.EqualTo(ShoppingStage.BrowsingShelf));
        Assert.That(logic.AdvanceShoppingStage(customer.Id), Is.True);
        Assert.That(customer.Stage, Is.EqualTo(ShoppingStage.TakingItem));
        Assert.That(logic.AdvanceShoppingStage(customer.Id), Is.True);
        Assert.That(customer.Stage, Is.EqualTo(ShoppingStage.AtRegister));
        Assert.That(logic.State.HasCustomerAtRegister, Is.True);
        Assert.That(logic.AdvanceShoppingStage(customer.Id), Is.True);
        Assert.That(customer.Stage, Is.EqualTo(ShoppingStage.Leaving));
        Assert.That(logic.State.HasCustomerAtRegister, Is.False);
        Assert.That(logic.AdvanceShoppingStage(customer.Id), Is.True);
        Assert.That(customer.Stage, Is.EqualTo(ShoppingStage.Done));
        Assert.That(logic.AdvanceShoppingStage(customer.Id), Is.False);
    }

    [Test]
    public void UnseenMagicAddsNoGaugeEvenWhenConspicuous()
    {
        NightFlowLogic logic = LogicWith(CustomerKind.Monster);
        NightCustomerState monster = logic.SpawnNextCustomer();

        NightMagicOutcome outcome = logic.TryUseMagic(
            monster.Id, ClerkPerception.None, conspicuousness: 1f);

        Assert.That(outcome.Result, Is.EqualTo(NightMagicResult.RepelledMonster));
        Assert.That(outcome.GaugeDelta, Is.Zero);
        Assert.That(logic.State.AlertGauge, Is.Zero);
        Assert.That(monster.Stage, Is.EqualTo(ShoppingStage.Repelled));
        Assert.That(logic.State.Experience,
            Is.EqualTo(NightFlowLogic.ExperiencePerRepel));
    }

    [Test]
    public void IndirectPerceptionScalesWithConspicuousness()
    {
        NightFlowLogic logic = LogicWith(CustomerKind.Monster, CustomerKind.Monster);
        NightCustomerState quiet = logic.SpawnNextCustomer();
        NightCustomerState flashy = logic.SpawnNextCustomer();

        NightMagicOutcome quietOutcome = logic.TryUseMagic(
            quiet.Id, ClerkPerception.Indirect, conspicuousness: 0f);
        NightMagicOutcome flashyOutcome = logic.TryUseMagic(
            flashy.Id, ClerkPerception.Indirect, conspicuousness: 1f);

        Assert.That(quietOutcome.GaugeDelta,
            Is.EqualTo(NightFlowLogic.IndirectPerceptionBaseGain));
        Assert.That(flashyOutcome.GaugeDelta, Is.EqualTo(
            NightFlowLogic.IndirectPerceptionBaseGain +
            NightFlowLogic.IndirectPerceptionConspicuousGain));
        Assert.That(flashyOutcome.GaugeDelta,
            Is.GreaterThan(quietOutcome.GaugeDelta));
        Assert.That(logic.State.AlertGauge,
            Is.EqualTo(quietOutcome.GaugeDelta + flashyOutcome.GaugeDelta));
        // 満タンでなければ追い払いは成立する。
        Assert.That(flashy.Stage, Is.EqualTo(ShoppingStage.Repelled));
    }

    [Test]
    public void DirectPerceptionFillsGaugeAndEjectsWithoutRepel()
    {
        NightFlowLogic logic = LogicWith(
            CustomerKind.Monster, CustomerKind.Monster, CustomerKind.Monster);
        NightCustomerState m1 = logic.SpawnNextCustomer();
        NightCustomerState m2 = logic.SpawnNextCustomer();
        NightCustomerState m3 = logic.SpawnNextCustomer();

        logic.TryUseMagic(m1.Id, ClerkPerception.Direct, 0f);
        logic.TryUseMagic(m2.Id, ClerkPerception.Direct, 0f);
        Assert.That(logic.State.AlertGauge, Is.EqualTo(80f));

        NightMagicOutcome outcome =
            logic.TryUseMagic(m3.Id, ClerkPerception.Direct, 0f);

        Assert.That(outcome.Result, Is.EqualTo(NightMagicResult.GaugeFullEjected));
        Assert.That(outcome.EjectionReason,
            Is.EqualTo(EjectionReason.ClerkGaugeFull));
        // 満タン時は追い払いが成立しない。
        Assert.That(m3.Stage, Is.Not.EqualTo(ShoppingStage.Repelled));
        Assert.That(logic.State.CatLocation,
            Is.EqualTo(CatLocation.EjectedOutside));
        Assert.That(logic.State.LastEjectionReason,
            Is.EqualTo(EjectionReason.ClerkGaugeFull));
        // 排出後はゲージが 0 に戻る。
        Assert.That(logic.State.AlertGauge, Is.Zero);
        // 排出中は魔法で守れない。
        Assert.That(logic.TryUseMagic(m3.Id, ClerkPerception.None, 0f).Result,
            Is.EqualTo(NightMagicResult.NotReady));

        Assert.That(logic.BeginReturn(), Is.True);
        Assert.That(logic.CompleteReturn(), Is.True);
        Assert.That(logic.State.CatLocation, Is.EqualTo(CatLocation.Inside));
        Assert.That(logic.TryUseMagic(m3.Id, ClerkPerception.None, 0f).Result,
            Is.EqualTo(NightMagicResult.RepelledMonster));
    }

    [Test]
    public void WrongTargetEjectsImmediatelyRegardlessOfGauge()
    {
        NightFlowLogic logic = LogicWith(CustomerKind.Normal);
        NightCustomerState normal = logic.SpawnNextCustomer();

        // 見られていなくても、ゲージが空でも、誤射は即時排出。
        NightMagicOutcome outcome = logic.TryUseMagic(
            normal.Id, ClerkPerception.None, conspicuousness: 0f);

        Assert.That(outcome.Result,
            Is.EqualTo(NightMagicResult.WrongTargetEjected));
        Assert.That(outcome.EjectionReason,
            Is.EqualTo(EjectionReason.AngryCustomer));
        Assert.That(logic.State.CatLocation,
            Is.EqualTo(CatLocation.EjectedOutside));
        Assert.That(logic.State.Experience, Is.Zero);
        // 怒った客自体は店に残る。
        Assert.That(normal.IsActive, Is.True);
    }

    [Test]
    public void AlertGaugeDecaysOverTime()
    {
        NightFlowLogic logic = LogicWith(CustomerKind.Monster);
        NightCustomerState monster = logic.SpawnNextCustomer();
        logic.TryUseMagic(monster.Id, ClerkPerception.Direct, 0f);
        Assert.That(logic.State.AlertGauge,
            Is.EqualTo(NightFlowLogic.DirectPerceptionGaugeGain));

        logic.Tick(10f);

        Assert.That(logic.State.AlertGauge, Is.EqualTo(
            NightFlowLogic.DirectPerceptionGaugeGain -
            NightFlowLogic.AlertGaugeDecayPerSecond * 10f).Within(0.001f));

        logic.Tick(20f);
        Assert.That(logic.State.AlertGauge, Is.Zero);
    }

    [Test]
    public void ClerkPrioritizesRegisterWhenCustomerWaits()
    {
        var clerk = new ClerkActivityLogic(seed: 7);
        // 空き作業へ移るまで時間を進める。
        for (int i = 0; i < 100 && clerk.CurrentActivity == ClerkActivity.AtRegister; i++)
            clerk.Update(1f, customerWaitingAtRegister: false);
        Assert.That(clerk.CurrentActivity, Is.Not.EqualTo(ClerkActivity.AtRegister));

        bool changed = clerk.Update(0.1f, customerWaitingAtRegister: true);

        Assert.That(changed, Is.True);
        Assert.That(clerk.CurrentActivity, Is.EqualTo(ClerkActivity.AtRegister));
    }

    [Test]
    public void ClerkActivitySequenceIsReproducibleWithSeed()
    {
        var a = new ClerkActivityLogic(seed: 123);
        var b = new ClerkActivityLogic(seed: 123);

        for (int i = 0; i < 50; i++)
        {
            bool changedA = a.Update(1f, customerWaitingAtRegister: false);
            bool changedB = b.Update(1f, customerWaitingAtRegister: false);
            Assert.That(changedA, Is.EqualTo(changedB));
            Assert.That(a.CurrentActivity, Is.EqualTo(b.CurrentActivity));
        }
    }

    [Test]
    public void DawnClearsAndMonsterReachingClerkFails()
    {
        var cleared = new NightFlowLogic(seed: 1, nightDurationSeconds: 60f);
        cleared.Tick(59f);
        Assert.That(cleared.State.Phase, Is.EqualTo(NightPhase.Running));
        cleared.Tick(1f);
        Assert.That(cleared.State.Phase, Is.EqualTo(NightPhase.Cleared));

        NightFlowLogic failed = LogicWith(CustomerKind.Monster);
        NightCustomerState monster = failed.SpawnNextCustomer();
        // 排出中でも怪物は店員に近づき続け、到達すれば失敗。
        failed.State.CatLocation = CatLocation.EjectedOutside;
        Assert.That(failed.MarkMonsterReachedClerk(monster.Id), Is.True);
        Assert.That(failed.State.Phase, Is.EqualTo(NightPhase.Failed));
        Assert.That(failed.MarkMonsterReachedClerk(monster.Id), Is.False);
    }

    [Test]
    public void JumpScareTriggersOncePerMonster()
    {
        NightFlowLogic logic = LogicWith(CustomerKind.Normal, CustomerKind.Monster);
        NightCustomerState normal = logic.SpawnNextCustomer();
        NightCustomerState monster = logic.SpawnNextCustomer();

        Assert.That(logic.TryTriggerJumpScare(normal.Id, true), Is.False);
        Assert.That(logic.TryTriggerJumpScare(monster.Id, false), Is.False);
        Assert.That(logic.TryTriggerJumpScare(monster.Id, true), Is.True);
        Assert.That(logic.TryTriggerJumpScare(monster.Id, true), Is.False);
    }
}
