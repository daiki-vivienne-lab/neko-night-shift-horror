using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class MonsterApproach : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float speed = 1.25f;
    [SerializeField, Min(0.01f)] private float stopDistance = 0.75f;

    private const int DamagePerTick = 5;
    private readonly MonsterAttackState attack = new MonsterAttackState();
    private PatrolClock clock;

    public bool IsAttacking => attack.IsAttacking;
    public StoreEmployee Target { get; private set; }
    public bool HasReachedEmployee { get; private set; }

    internal void SetTarget(StoreEmployee employee, PatrolClock shift)
    {
        Target = employee;
        clock = shift;
    }

    internal bool TryRepel()
    {
        if (clock == null || clock.IsShiftOver || Target.IsDead || !attack.Repel())
            return false;

        GetComponent<BoxCollider>().enabled = false;
        Destroy(gameObject);
        return true;
    }

    private void LateUpdate()
    {
        if (Target == null || Target.IsDead || clock.IsShiftOver || attack.IsRepelled)
            return;

        Vector3 offset = Target.transform.position - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;
        if (distance > stopDistance)
        {
            Vector3 direction = offset / distance;
            transform.rotation = Quaternion.LookRotation(direction);
            float travel = Mathf.Min(speed * Time.deltaTime, distance - stopDistance);
            transform.position += direction * travel;
            distance -= travel;
        }

        HasReachedEmployee = distance <= stopDistance + 0.001f;
        int ticks = attack.Tick(HasReachedEmployee, Time.deltaTime);
        if (ticks > 0)
            Target.TakeDamage(ticks * DamagePerTick);
    }
}
