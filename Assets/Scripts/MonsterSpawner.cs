using UnityEngine;

public sealed class MonsterSpawner : MonoBehaviour
{
    [SerializeField] private PatrolClock clock;
    [SerializeField] private StoreEmployee employee;
    [SerializeField] private MonsterApproach monsterPrefab;
    [SerializeField, Min(0.2f)] private float normalIntervalSeconds = 30f;
    [SerializeField, Min(0.1f)] private float neglectedIntervalSeconds = 12f;
    [SerializeField, Min(0.1f)] private float neglectDelaySeconds = 8f;

    [SerializeField] private Vector3[] spawnOffsets =
    {
        new Vector3(-1.4f, 0f, 0.05f),
        Vector3.zero,
        new Vector3(1.4f, 0f, -0.06f)
    };

    private ShiftRandom spawnPositions;
    private ShiftRandom spawnIntervals;
    private MonsterSpawnTimer timer;
    private bool shiftEnded;

    internal double CurrentInterval => timer.CurrentInterval;
    internal bool IsAccelerated => timer.IsAccelerated;

    private void Awake()
    {
        UseSeed(clock.Seed);
    }

    internal void UseSeed(int seed)
    {
        spawnPositions = new ShiftRandom(seed, 3);
        spawnIntervals = new ShiftRandom(seed, 4);
        float normal = Mathf.Max(0.2f, normalIntervalSeconds);
        timer = new MonsterSpawnTimer(normal, Mathf.Clamp(neglectedIntervalSeconds, 0.1f, normal - 0.1f),
            Mathf.Max(0.1f, neglectDelaySeconds), NextIntervalMultiplier);
    }

    internal void SetTiming(float normal, float neglected, float delay, bool varyInterval = false)
    {
        timer = new MonsterSpawnTimer(normal, neglected, delay, varyInterval ? new System.Func<double>(NextIntervalMultiplier) : null);
    }

    private double NextIntervalMultiplier() => spawnIntervals.Between(0.9d, 1.1d);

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

        Vector3 position = spawnOffsets.Length == 0 ? transform.position
            : transform.TransformPoint(spawnOffsets[spawnPositions.NextIndex(spawnOffsets.Length)]);
        var monsterInstance = Instantiate(monsterPrefab, position, transform.rotation, transform);
        monsterInstance.SetTarget(employee, clock);
    }
}
