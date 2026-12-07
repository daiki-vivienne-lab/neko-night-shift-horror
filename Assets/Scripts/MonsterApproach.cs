using UnityEngine;

public sealed class MonsterApproach : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float speed = 1.25f;
    [SerializeField, Min(0.01f)] private float stopDistance = 0.75f;

    public StoreEmployee Target { get; private set; }
    public bool HasReachedEmployee { get; private set; }

    internal void SetTarget(StoreEmployee employee) => Target = employee;

    private void Update()
    {
        if (Target == null || Target.IsDead)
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
    }
}
