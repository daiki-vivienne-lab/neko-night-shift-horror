using System;

internal sealed class EmployeeHealth
{
    internal EmployeeHealth(int maxHp)
    {
        if (maxHp < 1)
            throw new ArgumentOutOfRangeException(nameof(maxHp));

        MaxHp = maxHp;
        CurrentHp = maxHp;
    }

    internal int MaxHp { get; }
    internal int CurrentHp { get; private set; }
    internal bool IsDead => CurrentHp == 0;

    internal void TakeDamage(int amount)
    {
        if (amount > 0)
            CurrentHp = Math.Max(0, CurrentHp - amount);
    }
}
