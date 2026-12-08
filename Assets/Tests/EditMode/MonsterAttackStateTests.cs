using NUnit.Framework;

public class MonsterAttackStateTests
{
    [Test]
    public void AttackDealsDamageOnlyAfterArrivalAndAtOneSecondIntervals()
    {
        var attack = new MonsterAttackState();
        Assert.That(attack.Tick(false, 10d), Is.Zero);
        Assert.That(attack.IsAttacking, Is.False);
        Assert.That(attack.Tick(true, 0.5d), Is.Zero);
        Assert.That(attack.IsAttacking, Is.True);
        Assert.That(attack.Tick(true, 0.75d), Is.Zero);
        Assert.That(attack.Tick(true, 0.25d), Is.EqualTo(1));
        Assert.That(attack.Tick(true, 2.5d), Is.EqualTo(2));
        Assert.That(attack.Tick(true, 0.5d), Is.EqualTo(1));
    }

    [Test]
    public void LeavingReachResetsTheDamageTimer()
    {
        var attack = new MonsterAttackState();
        attack.Tick(true, 0d);
        attack.Tick(true, 0.75d);
        Assert.That(attack.Tick(false, 0.25d), Is.Zero);
        Assert.That(attack.IsAttacking, Is.False);
        Assert.That(attack.Tick(true, 0d), Is.Zero);
        Assert.That(attack.Tick(true, 0.25d), Is.Zero);
        Assert.That(attack.Tick(true, 0.75d), Is.EqualTo(1));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void RepelStopsAllFutureDamage(bool alreadyAttacking)
    {
        var attack = new MonsterAttackState();
        if (alreadyAttacking)
        {
            attack.Tick(true, 0d);
            attack.Tick(true, 0.75d);
        }

        Assert.That(attack.Repel(), Is.True);
        Assert.That(attack.IsRepelled, Is.True);
        Assert.That(attack.IsAttacking, Is.False);
        Assert.That(attack.Tick(true, 10d), Is.Zero);
        Assert.That(attack.Repel(), Is.False);
    }
}
