using UnityEngine;

public sealed class StoreEmployee : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHp = 100;

    private EmployeeHealth health;
    private EmployeeHealth Health => health ??= new EmployeeHealth(Mathf.Max(1, maxHp));

    public int MaxHp => Health.MaxHp;
    public int CurrentHp => Health.CurrentHp;
    public bool IsDead => Health.IsDead;

    internal string HudText => $"Employee HP: {CurrentHp}/{MaxHp}" + (IsDead ? " (Dead)" : "");

    public void TakeDamage(int amount) => Health.TakeDamage(amount);

    private void OnGUI()
    {
        GUI.Box(new Rect(12f, 12f, 200f, 36f), HudText);
    }
}
