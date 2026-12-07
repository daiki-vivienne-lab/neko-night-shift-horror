using System;
using NUnit.Framework;

public class EmployeeHealthTests
{
    [Test]
    public void EmployeeStartsAliveAtFullHealthAndTakesDamage()
    {
        var health = new EmployeeHealth(100);
        Assert.That(health.MaxHp, Is.EqualTo(100));
        Assert.That(health.CurrentHp, Is.EqualTo(100));
        Assert.That(health.IsDead, Is.False);

        health.TakeDamage(30);
        Assert.That(health.CurrentHp, Is.EqualTo(70));
        Assert.That(health.IsDead, Is.False);
    }

    [TestCase(7)]
    [TestCase(int.MaxValue)]
    public void LethalDamageClampsToZeroAndStaysDead(int damage)
    {
        var health = new EmployeeHealth(7);
        health.TakeDamage(damage);
        Assert.That(health.CurrentHp, Is.Zero);
        Assert.That(health.IsDead, Is.True);

        health.TakeDamage(1);
        health.TakeDamage(-1);
        Assert.That(health.CurrentHp, Is.Zero);
        Assert.That(health.IsDead, Is.True);
    }

    [Test]
    public void NonPositiveDamageDoesNotChangeHealth()
    {
        var health = new EmployeeHealth(100);
        health.TakeDamage(20);
        health.TakeDamage(0);
        health.TakeDamage(-10);
        Assert.That(health.CurrentHp, Is.EqualTo(80));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void NonPositiveMaximumIsInvalid(int maxHp)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EmployeeHealth(maxHp));
    }
}
