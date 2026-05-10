using System;
using System.Collections.Generic;
using UnityEngine;

public class FishSpawnerAir : MonoBehaviour
{
    [Header("Spawn Volume")]
    [SerializeField] private BoxCollider airSpawnBox;

    [Header("Spawn Timing")]
    [SerializeField] private float minInterval = 0.85f;
    [SerializeField] private float maxInterval = 1.35f;
    [SerializeField] private int minSpawnCount = 1;
    [SerializeField] private int maxSpawnCount = 2;
    [SerializeField] private bool spawnImmediatelyOnStart = true;

    [Header("Slicing Fish")]
    [SerializeField] private Vector3 slicingTargetScale = new Vector3(0.5f, 0.5f, 0.5f);
    [SerializeField] private float spawnedFishLifetime = 7.5f;

    public bool IsRunning => isRunning;
    public bool IsFinished => (!isRunning && activeSpawnedFishCount == 0 && !HasAnyRawFishAvailable()) || ForceFinished();

    private bool isRunning;
    public float timer;
    private float nextSpawnTime;
    private int activeSpawnedFishCount;

    private readonly List<Collider> spawnedFishColliders = new List<Collider>();

    private void Awake()
    {
        if (airSpawnBox == null)
            airSpawnBox = GetComponent<BoxCollider>();
    }

    private void Start()
    {
        SetNextSpawnTime();
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (!isRunning)
            return;

        if (timer >= nextSpawnTime)
        {
            SpawnBatch();
            timer = 0f;
            SetNextSpawnTime();
        }
    }

    private bool ForceFinished()
    {
        // Force finish if there has gone too long time between the last fish
        if (!HasAnyRawFishAvailable() && timer > 15f)
        {
            return true;
        }
        return false;
    }

    public bool StartSpawning()
    {
        if (isRunning)
            return true;

        if (!HasAnyRawFishAvailable())
        {
            Debug.Log("[FishCutsceneSpawnPoint] No raw fish available to spawn.", this);
            return false;
        }

        timer = 0f;
        SetNextSpawnTime();
        isRunning = true;

        if (spawnImmediatelyOnStart)
            SpawnBatch();

        return true;
    }

    public void StopSpawning()
    {
        isRunning = false;
        Debug.LogWarning("STOPPED");
    }

    public bool HasAnyRawFishAvailable()
    {
        return Inventory.storage != null && Inventory.storage.GetAvailableRawFish().Count > 0;
    }

    void SetNextSpawnTime()
    {
        float low = Mathf.Min(minInterval, maxInterval);
        float high = Mathf.Max(minInterval, maxInterval);
        nextSpawnTime = UnityEngine.Random.Range(Mathf.Max(0.05f, low), Mathf.Max(0.05f, high));
    }

    void SpawnBatch()
    {
        if (!HasAnyRawFishAvailable())
        {
            StopSpawning();
            return;
        }

        int minCount = Mathf.Max(1, Mathf.Min(minSpawnCount, maxSpawnCount));
        int maxCount = Mathf.Max(minCount, Mathf.Max(minSpawnCount, maxSpawnCount));
        int count = UnityEngine.Random.Range(minCount, maxCount + 1);

        for (int i = 0; i < count; i++)
        {
            if (!HasAnyRawFishAvailable())
            {
                StopSpawning();
                return;
            }

            FishCompetitor prefab = ChooseSpawnPrefab();
            if (prefab == null)
            {
                Debug.LogWarning("[FishCutsceneSpawnPoint] No fish prefab available to spawn.", this);
                StopSpawning();
                return;
            }

            SpawnSingleFish(prefab);
        }
    }

    FishCompetitor ChooseSpawnPrefab()
    {
        if (Inventory.storage == null)
            return null;

        return ChooseRandomPrefabFromFishData(Inventory.storage.GetAvailableRawFish());
    }

    FishCompetitor ChooseRandomPrefabFromFishData(List<FishCompetitor> fishDataList)
    {
        List<FishCompetitor> validPrefabs = new List<FishCompetitor>();

        for (int i = 0; i < fishDataList.Count; i++)
        {
            FishCompetitor fishPrefab = fishDataList[i];
            if (fishPrefab != null)
                validPrefabs.Add(fishPrefab);
        }

        if (validPrefabs.Count == 0)
            return null;

        return validPrefabs[UnityEngine.Random.Range(0, validPrefabs.Count)];
    }

    void SpawnSingleFish(FishCompetitor prefab)
    {
        CleanupSpawnedColliderCache();

        Vector3 spawnPosition = GetRandomPointOnTopFace(airSpawnBox);
        spawnPosition += airSpawnBox.transform.up * 10f; // TODO: Hotfix
        FishCompetitor newFish = Instantiate(prefab, spawnPosition, UnityEngine.Random.rotation, transform);

        // Same component logic as your old spawner.
        SlicingFishMarker.EnsureOn(newFish.gameObject, prefab, spawnedFishLifetime);

        if (Inventory.storage != null)
            Inventory.storage.RemoveFishRaw(prefab);

        FishCompetitor fish = newFish.GetComponent<FishCompetitor>();
        if (fish != null)
            fish.OnCaught();

        newFish.transform.localScale = slicingTargetScale;

        Rigidbody rb = newFish.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp();

            Physics.SyncTransforms();
            rb.AddForce(Vector3.up * 0.01f, ForceMode.Impulse);
        }

        RegisterNoCollisionWithOtherSpawnedFish(newFish);
        TrackSpawnedFishForCompletion(newFish.gameObject);
    }

    Vector3 GetRandomPointOnTopFace(BoxCollider box)
    {
        if (box == null)
            return transform.position;

        Vector3 local = box.center;

        local.x += UnityEngine.Random.Range(-box.size.x * 0.5f, box.size.x * 0.5f);
        local.z += UnityEngine.Random.Range(-box.size.z * 0.5f, box.size.z * 0.5f);
        local.y += box.size.y * 0.5f;

        return box.transform.TransformPoint(local);
    }

    void TrackSpawnedFishForCompletion(GameObject obj)
    {
        if (obj == null)
            return;

        activeSpawnedFishCount++;

        var tracker = obj.AddComponent<SpawnedFishDestroyTracker>();
        tracker.Init(() =>
        {
            activeSpawnedFishCount = Mathf.Max(0, activeSpawnedFishCount - 1);
        });
    }

    void RegisterNoCollisionWithOtherSpawnedFish(FishCompetitor newFish)
    {
        Collider[] newFishColliders = newFish.GetComponentsInChildren<Collider>(includeInactive: false);
        if (newFishColliders == null || newFishColliders.Length == 0)
            return;

        for (int i = 0; i < newFishColliders.Length; i++)
        {
            Collider newCollider = newFishColliders[i];
            if (newCollider == null)
                continue;

            for (int j = 0; j < spawnedFishColliders.Count; j++)
            {
                Collider otherCollider = spawnedFishColliders[j];
                if (otherCollider == null)
                    continue;

                Physics.IgnoreCollision(newCollider, otherCollider, true);
            }
        }

        for (int i = 0; i < newFishColliders.Length; i++)
        {
            if (newFishColliders[i] != null)
                spawnedFishColliders.Add(newFishColliders[i]);
        }
    }

    void CleanupSpawnedColliderCache()
    {
        for (int i = spawnedFishColliders.Count - 1; i >= 0; i--)
        {
            if (spawnedFishColliders[i] == null)
                spawnedFishColliders.RemoveAt(i);
        }
    }
}

public class SpawnedFishDestroyTracker : MonoBehaviour
{
    private Action onDestroyed;

    public void Init(Action onDestroyedCallback)
    {
        onDestroyed = onDestroyedCallback;
    }

    private void OnDestroy()
    {
        onDestroyed?.Invoke();
    }
}