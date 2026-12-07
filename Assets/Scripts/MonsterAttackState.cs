using System;

internal sealed class MonsterAttackState
{
    private const double DamageInterval = 1d;
    private double elapsed;

    internal bool IsAttacking { get; private set; }
    internal bool IsRepelled { get; private set; }

    internal int Tick(bool withinReach, double deltaSeconds)
    {
        if (IsRepelled || !withinReach)
        {
            IsAttacking = false;
            elapsed = 0d;
            return 0;
        }

        if (!IsAttacking)
        {
            IsAttacking = true;
            return 0;
        }

        elapsed += deltaSeconds;
        int ticks = (int)Math.Floor(elapsed / DamageInterval);
        elapsed -= ticks * DamageInterval;
        return ticks;
    }

    internal bool Repel()
    {
        if (IsRepelled)
            return false;

        IsRepelled = true;
        IsAttacking = false;
        elapsed = 0d;
        return true;
    }
}
