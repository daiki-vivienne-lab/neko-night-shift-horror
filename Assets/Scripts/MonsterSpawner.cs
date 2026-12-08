using UnityEngine;

public sealed class MonsterSpawner : MonoBehaviour
{
    [SerializeField] private PatrolClock clock;
    [SerializeField] private StoreEmployee employee;
    [SerializeField] private MonsterApproach monsterPrefab;
    [SerializeField, Min(0.2f)] private float normalIntervalSeconds = 30f;
    [SerializeField, Min(0.1f)] private float neglectedIntervalSeconds = 12f;
    [SerializeField, Min(0.1f)] private float neglectDelaySeconds = 8f;

    private MonsterSpawnTimer timer;
    private bool shiftEnded;

    internal double CurrentInterval => timer.CurrentInterval;

    private void Awake()
    {
        float normal = Mathf.Max(0.2f, normalIntervalSeconds);
        SetTiming(normal, Mathf.Clamp(neglectedIntervalSeconds, 0.1f, normal - 0.1f),
            Mathf.Max(0.1f, neglectDelaySeconds));
    }

    internal void SetTiming(float normal, float neglected, float delay)
    {
        timer = new MonsterSpawnTimer(normal, neglected, delay);
    }

    private void LateUpdate()
    {
        if (shiftEnded)
            return;

        if (clock.IsShiftOver)
        {
            shiftEnded = true;
            foreach (MonsterApproach monster in GetComponentsInChildren<MonsterApproach>())
                Destroy(monster.gameObject);
            return;
        }

        if (employee.IsDead || !timer.Tick(Time.deltaTime, clock.IsAnomalyActive))
            return;

        var monsterInstance = Instantiate(monsterPrefab, transform.position, transform.rotation, transform);
        monsterInstance.SetTarget(employee, clock);
    }
}
