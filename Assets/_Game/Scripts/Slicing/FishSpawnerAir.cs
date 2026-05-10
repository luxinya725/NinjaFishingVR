using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FishSpawnerAir : MonoBehaviour
{
    [Header("Spawn Volume")]
    [SerializeField] private BoxCollider airSpawnBox;

    [Header("Slicing Fish")]
    [SerializeField] private Vector3 slicingTargetScale = new Vector3(0.5f, 0.5f, 0.5f);
    [SerializeField] private float spawnedFishLifetime = 7.5f;
    [SerializeField] private Transform targetHeight;

    [Header("Height Slowdown")]
    [SerializeField, Min(0f)] private float slowdownDuration = 1.5f;

    public bool IsRunning => isRunning;
    public bool IsFinished => hasSpawnedAllFish && activeSpawnedFishCount == 0;

    public bool hasReachedHeight = false;
    public float averageHeight = 0f;

    private bool isRunning;
    private bool hasSpawnedAllFish;
    private int activeSpawnedFishCount;
    private Coroutine slowdownRoutine;

    private readonly List<Collider> spawnedFishColliders = new List<Collider>();
    private readonly List<Transform> spawnedFishTransforms = new List<Transform>();

    private void Awake()
    {
        if (airSpawnBox == null)
            airSpawnBox = GetComponent<BoxCollider>();
    }

    private void Update()
    {
        if (!hasReachedHeight && spawnedFishTransforms.Count > 0 && AreFishAverageHeightBelowTarget())
        {
            hasReachedHeight = true;

            if (slowdownRoutine != null)
                StopCoroutine(slowdownRoutine);

            slowdownRoutine = StartCoroutine(SlowDownSpawnedFish());
        }
    }

    public bool StartSpawning()
    {
        hasReachedHeight = false;
        hasSpawnedAllFish = false;

        if (!HasAnyRawFishAvailable())
        {
            Debug.Log("[FishCutsceneSpawnPoint] No raw fish available to spawn.", this);
            return false;
        }

        isRunning = true;
        SpawnAllFish();
        isRunning = false;
        hasSpawnedAllFish = true;

        return true;
    }

    public void StopSpawning()
    {
        isRunning = false;
    }

    public bool HasAnyRawFishAvailable()
    {
        return Inventory.storage != null && Inventory.storage.GetAvailableRawFish().Count > 0;
    }

    private void SpawnAllFish()
    {
        while (HasAnyRawFishAvailable())
        {
            FishCompetitor prefab = ChooseSpawnPrefab();
            if (prefab == null)
            {
                Debug.LogWarning("[FishCutsceneSpawnPoint] No valid fish prefab available to spawn.", this);
                break;
            }

            SpawnSingleFish(prefab);
        }
    }

    private FishCompetitor ChooseSpawnPrefab()
    {
        if (Inventory.storage == null)
            return null;

        return ChooseRandomPrefabFromFishData(Inventory.storage.GetAvailableRawFish());
    }

    private FishCompetitor ChooseRandomPrefabFromFishData(List<FishCompetitor> fishDataList)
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

    public bool AreFishAverageHeightBelowTarget()
    {
        CleanupSpawnedTransformCache();

        if (spawnedFishTransforms.Count == 0 || targetHeight == null)
            return false;

        float totalHeight = 0f;

        for (int i = 0; i < spawnedFishTransforms.Count; i++)
        {
            Transform child = spawnedFishTransforms[i];
            totalHeight += child.position.y;
        }

        averageHeight = totalHeight / spawnedFishTransforms.Count;
        return averageHeight < targetHeight.position.y;
    }

    private IEnumerator SlowDownSpawnedFish()
    {
        if (slowdownDuration <= 0f)
        {
            ForceStopAllSpawnedFish();
            yield break;
        }

        List<Rigidbody> rigidbodies = GetActiveSpawnedRigidbodies();
        if (rigidbodies.Count == 0)
            yield break;

        // Stop gravity from continuing to accelerate them while we blend to zero.
        for (int i = 0; i < rigidbodies.Count; i++)
        {
            if (rigidbodies[i] != null)
                rigidbodies[i].useGravity = false;
        }

        float elapsed = 0f;

        while (elapsed < slowdownDuration)
        {
            float t = Mathf.Clamp01(elapsed / slowdownDuration);
            float damp = Mathf.Lerp(1f, 0f, t);

            for (int i = 0; i < rigidbodies.Count; i++)
            {
                Rigidbody rb = rigidbodies[i];
                if (rb == null)
                    continue;

                rb.linearVelocity *= damp;
                rb.angularVelocity *= damp;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        ForceStopAllSpawnedFish();
    }

    private void ForceStopAllSpawnedFish()
    {
        List<Rigidbody> rigidbodies = GetActiveSpawnedRigidbodies();

        for (int i = 0; i < rigidbodies.Count; i++)
        {
            Rigidbody rb = rigidbodies[i];
            if (rb == null)
                continue;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false;
        }
    }

    private List<Rigidbody> GetActiveSpawnedRigidbodies()
    {
        CleanupSpawnedTransformCache();

        List<Rigidbody> result = new List<Rigidbody>(spawnedFishTransforms.Count);

        for (int i = 0; i < spawnedFishTransforms.Count; i++)
        {
            Transform t = spawnedFishTransforms[i];
            if (t == null)
                continue;

            Rigidbody rb = t.GetComponent<Rigidbody>();
            if (rb != null)
                result.Add(rb);
        }

        return result;
    }

    private void SpawnSingleFish(FishCompetitor prefab)
    {
        CleanupSpawnedColliderCache();

        Vector3 spawnPosition = GetRandomPointOnTopFace(airSpawnBox);
        spawnPosition += airSpawnBox.transform.up * 10f; // TODO: Hotfix

        FishCompetitor newFish = Instantiate(prefab, spawnPosition, UnityEngine.Random.rotation, transform);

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

    private Vector3 GetRandomPointOnTopFace(BoxCollider box)
    {
        if (box == null)
            return transform.position;

        Vector3 local = box.center;
        local.x += UnityEngine.Random.Range(-box.size.x * 0.5f, box.size.x * 0.5f);
        local.z += UnityEngine.Random.Range(-box.size.z * 0.5f, box.size.z * 0.5f);
        local.y += box.size.y * 0.5f;

        return box.transform.TransformPoint(local);
    }

    private void TrackSpawnedFishForCompletion(GameObject obj)
    {
        if (obj == null)
            return;

        activeSpawnedFishCount++;
        spawnedFishTransforms.Add(obj.transform);

        var tracker = obj.AddComponent<SpawnedFishDestroyTracker>();
        tracker.Init(() =>
        {
            activeSpawnedFishCount = Mathf.Max(0, activeSpawnedFishCount - 1);
            spawnedFishTransforms.Remove(obj.transform);
        });
    }

    private void RegisterNoCollisionWithOtherSpawnedFish(FishCompetitor newFish)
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

    private void CleanupSpawnedColliderCache()
    {
        for (int i = spawnedFishColliders.Count - 1; i >= 0; i--)
        {
            if (spawnedFishColliders[i] == null)
                spawnedFishColliders.RemoveAt(i);
        }
    }

    private void CleanupSpawnedTransformCache()
    {
        for (int i = spawnedFishTransforms.Count - 1; i >= 0; i--)
        {
            if (spawnedFishTransforms[i] == null)
                spawnedFishTransforms.RemoveAt(i);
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