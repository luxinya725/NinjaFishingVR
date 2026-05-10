using System.Collections.Generic;
using UnityEngine;

public class FishSpawnerAll : MonoBehaviour
{
    [SerializeField] private float spawnedFishLifetime = 30f;

    [Header("Fall controls")]
    [SerializeField] private Transform startStoppingHeight;
    [SerializeField] private Transform TargetHeight;
    [SerializeField] private float stopDuration = 1f;
    [SerializeField] private float normalFallSpeed = 5f;

    [Header("Spawn controls")]
    [SerializeField] private float spawnPositionJitterRadius = 0.5f;

    public bool hasReachedTargetHeight = false;

    private readonly List<Collider> spawnedFishColliders = new List<Collider>();
    private readonly List<Rigidbody> spawnedFishBodies = new List<Rigidbody>();

    public bool isSlowingDown;
    private float slowdownFallSpeed;

    void Update()
    {
        CleanupSpawnedCaches();

        if (hasReachedTargetHeight)
        {
            return;
        }

        if (spawnedFishBodies.Count == 0)
        {
            return;
        }

        float averageHeight = GetAverageSpawnedFishHeight();

        float stopY = startStoppingHeight != null ? startStoppingHeight.position.y : float.NegativeInfinity;
        float targetY = TargetHeight != null ? TargetHeight.position.y : float.NegativeInfinity;

        if (!isSlowingDown && averageHeight <= stopY)
        {
            isSlowingDown = true;

            float remainingDistance = Mathf.Max(0f, averageHeight - targetY);
            slowdownFallSpeed = stopDuration > 0f ? remainingDistance / stopDuration : 0f;
        }

        float currentFallSpeed = isSlowingDown ? slowdownFallSpeed : normalFallSpeed;
        ApplyFallSpeed(currentFallSpeed);

        if (averageHeight <= targetY)
        {
            Debug.Log("Stopped!");
            Debug.Log(averageHeight);
            hasReachedTargetHeight = true;
            ApplyFallSpeed(0f);
        }
    }

    public void StartSpawning()
    {
        if (!HasAnyRawFishAvailable())
        {
            Debug.Log("[FishSpawner] No raw fish in the cooler to spawn.", this);
            return;
        }

        hasReachedTargetHeight = false;
        isSlowingDown = false;
        slowdownFallSpeed = normalFallSpeed;

        TutorialManager.NotifySlicingStarted();
        SpawnBatch();
    }

    void SpawnBatch()
    {
        var availableFishPrefabList = Inventory.storage != null ? Inventory.storage.GetAvailableRawFish() : null;
        if (availableFishPrefabList == null || availableFishPrefabList.Count == 0)
        {
            Debug.LogWarning("No fish found!");
            return;
        }

        for (int i = 0; i < availableFishPrefabList.Count; i++)
        {
            SpawnSingleFish(availableFishPrefabList[i]);
        }
    }

    void SpawnSingleFish(FishCompetitor prefab)
    {
        CleanupSpawnedCaches();

        Vector3 spawnPosition = transform.position + Random.insideUnitSphere * spawnPositionJitterRadius;
        FishCompetitor newFish = Instantiate(prefab, spawnPosition, Random.rotation, transform);

        SlicingFishMarkerAll.EnsureOn(newFish.gameObject, prefab, spawnedFishLifetime);

        if (Inventory.storage != null)
        {
            Inventory.storage.RemoveFishRaw(prefab);
        }

        FishCompetitor fish = newFish.GetComponent<FishCompetitor>();
        if (fish != null)
        {
            fish.OnCaught();
        }

        Rigidbody rb = newFish.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            spawnedFishBodies.Add(rb);
        }

        RegisterNoCollisionWithOtherSpawnedFish(newFish);
    }

    bool HasAnyRawFishAvailable()
    {
        return Inventory.storage != null && Inventory.storage.GetAvailableRawFish().Count > 0;
    }

    void RegisterNoCollisionWithOtherSpawnedFish(FishCompetitor newFish)
    {
        Collider[] newFishColliders = newFish.GetComponentsInChildren<Collider>(includeInactive: false);
        if (newFishColliders == null || newFishColliders.Length == 0)
        {
            return;
        }

        for (int i = 0; i < newFishColliders.Length; i++)
        {
            Collider newCollider = newFishColliders[i];
            if (newCollider == null)
            {
                continue;
            }

            for (int j = 0; j < spawnedFishColliders.Count; j++)
            {
                Collider otherCollider = spawnedFishColliders[j];
                if (otherCollider == null)
                {
                    continue;
                }

                Physics.IgnoreCollision(newCollider, otherCollider, true);
            }
        }

        for (int i = 0; i < newFishColliders.Length; i++)
        {
            if (newFishColliders[i] != null)
            {
                spawnedFishColliders.Add(newFishColliders[i]);
            }
        }
    }

    void CleanupSpawnedCaches()
    {
        for (int i = spawnedFishColliders.Count - 1; i >= 0; i--)
        {
            if (spawnedFishColliders[i] == null)
            {
                spawnedFishColliders.RemoveAt(i);
            }
        }

        for (int i = spawnedFishBodies.Count - 1; i >= 0; i--)
        {
            if (spawnedFishBodies[i] == null)
            {
                spawnedFishBodies.RemoveAt(i);
            }
        }
    }

    float GetAverageSpawnedFishHeight()
    {
        float sum = 0f;
        int count = 0;

        for (int i = 0; i < spawnedFishBodies.Count; i++)
        {
            Rigidbody rb = spawnedFishBodies[i];
            if (rb == null)
            {
                continue;
            }

            sum += rb.transform.position.y;
            count++;
        }

        return count > 0 ? sum / count : transform.position.y;
    }

    void ApplyFallSpeed(float fallSpeed)
    {
        for (int i = 0; i < spawnedFishBodies.Count; i++)
        {
            Rigidbody rb = spawnedFishBodies[i];
            if (rb == null)
            {
                continue;
            }

            rb.useGravity = false;

            Vector3 velocity = rb.linearVelocity;
            velocity.x = 0f;
            velocity.z = 0f;
            velocity.y = -fallSpeed;
            rb.linearVelocity = velocity;
        }
    }
}

public class SlicingFishMarkerAll : MonoBehaviour
{
    private bool registered;
    private FishCompetitor sourceFish;
    private bool consumedBySlicing;

    public static int ActiveCount { get; private set; }

    public FishCompetitor SourceFish => sourceFish;

    public static SlicingFishMarkerAll EnsureOn(GameObject fishObject, FishCompetitor sourceFish, float lifetimeSeconds)
    {
        SlicingFishMarkerAll marker = fishObject.GetComponent<SlicingFishMarkerAll>();
        if (marker == null)
        {
            marker = fishObject.AddComponent<SlicingFishMarkerAll>();
        }

        marker.Arm(sourceFish, lifetimeSeconds);
        return marker;
    }

    public static bool IsSlicingFish(Collider collider)
    {
        if (collider == null)
        {
            return false;
        }

        if (collider.GetComponentInParent<SlicingFishMarkerAll>() != null)
        {
            return true;
        }

        Rigidbody attachedBody = collider.attachedRigidbody;
        return attachedBody != null && attachedBody.GetComponent<SlicingFishMarkerAll>() != null;
    }

    private void OnEnable()
    {
        if (registered)
        {
            return;
        }

        registered = true;
        ActiveCount++;
    }

    private void OnDisable()
    {
        if (!registered)
        {
            return;
        }

        registered = false;
        ActiveCount = Mathf.Max(0, ActiveCount - 1);
    }

    private void OnDestroy()
    {
        if (!consumedBySlicing && sourceFish != null && Inventory.storage != null)
        {
            Inventory.storage.AddFishRaw(sourceFish);
        }
    }

    public void ConsumeForSlicing()
    {
        consumedBySlicing = true;
    }

    private void Arm(FishCompetitor fishPrefab, float lifetimeSeconds)
    {
        sourceFish = fishPrefab;
        consumedBySlicing = false;

        if (lifetimeSeconds > 0f)
        {
            Destroy(gameObject, lifetimeSeconds);
        }
    }
}
