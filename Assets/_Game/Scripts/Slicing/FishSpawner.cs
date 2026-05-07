using System.Collections.Generic;
using UnityEngine;

public class FishSpawner : MonoBehaviour
{
  [Header("Spawn Timing")]
  public float minInterval = 0.85f;
  public float maxInterval = 1.35f;
  public int minSpawnCount = 1;
  public int maxSpawnCount = 2;
  [SerializeField] private bool spawnImmediatelyOnStart = true;

  [Header("Launch")]
  public float upForce = 4.75f;
  public float sideForce = 1.15f;
  [SerializeField] private float forwardForce = 1.75f;
  [SerializeField] private float upwardForceVariance = 0.45f;
  [SerializeField] private float spawnPositionJitterRadius = 0.12f;
  [SerializeField] private float spawnTorque = 1.25f;

  [Header("Slicing Fish")]
  public Vector3 slicingTargetScale = new Vector3(0.5f, 0.5f, 0.5f);
  [SerializeField] private float spawnedFishLifetime = 7.5f;
  public bool isRunning = false;

  private float timer;
  private float nextSpawnTime;
  private readonly List<Collider> spawnedFishColliders = new List<Collider>();

  public bool IsRunning => isRunning;

  void Awake()
  {
  }

  void Start()
  {
    SetNextSpawnTime();
  }

  void Update()
  {
    if (!isRunning)
    {
      return;
    }

    timer += Time.deltaTime;

    if (timer >= nextSpawnTime)
    {
      SpawnBatch();
      timer = 0f;
      SetNextSpawnTime();
    }
  }

  public void StartSpawning()
  {
    if (isRunning)
    {
      return;
    }

    if (!HasAnyRawFishAvailable())
    {
      Debug.Log("[FishSpawner] No raw fish in the cooler to spawn.", this);
      return;
    }

    timer = 0f;
    SetNextSpawnTime();
    isRunning = true;
    TutorialManager.NotifySlicingStarted();

    if (spawnImmediatelyOnStart)
    {
      SpawnBatch();
    }
  }

  public void StopSpawning()
  {
    isRunning = false;
  }

  public void ToggleSpawning()
  {
    if (isRunning)
    {
      StopSpawning();
      return;
    }

    StartSpawning();
  }

  void SetNextSpawnTime()
  {
    float low = Mathf.Min(minInterval, maxInterval);
    float high = Mathf.Max(minInterval, maxInterval);
    nextSpawnTime = Random.Range(Mathf.Max(0.05f, low), Mathf.Max(0.05f, high));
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
    int count = Random.Range(minCount, maxCount + 1);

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
        Debug.LogWarning("FishSpawner: no fish prefab available to spawn.", this);
        return;
      }

      SpawnSingleFish(prefab);
    }
  }

  FishCompetitor ChooseSpawnPrefab()
  {
    if (Inventory.storage == null)
    {
      return null;
    }

    return ChooseRandomPrefabFromFishData(Inventory.storage.GetAvailableRawFish());
  }

  FishCompetitor ChooseRandomPrefabFromFishData(List<FishCompetitor> fishDataList)
  {
    List<FishCompetitor> validPrefabs = new List<FishCompetitor>();
    for (int i = 0; i < fishDataList.Count; i++)
    {
      FishCompetitor fishPrefab = fishDataList[i];
      if (fishPrefab != null)
      {
        validPrefabs.Add(fishPrefab);
      }
    }

    if (validPrefabs.Count == 0)
    {
      return null;
    }

    return validPrefabs[Random.Range(0, validPrefabs.Count)];
  }

  void SpawnSingleFish(FishCompetitor prefab)
  {
    CleanupSpawnedColliderCache();

    Vector3 spawnPosition = transform.position + Random.insideUnitSphere * spawnPositionJitterRadius;
    FishCompetitor newFish = Instantiate(prefab, spawnPosition, Random.rotation, transform);
    SlicingFishMarker.EnsureOn(newFish.gameObject, prefab, spawnedFishLifetime);

    if (Inventory.storage != null)
    {
      Inventory.storage.RemoveFishRaw(prefab);
    }

    FishCompetitor fish = newFish.GetComponent<FishCompetitor>();
    if (fish != null)
    {
      fish.OnCaught();
    }

    newFish.transform.localScale = slicingTargetScale;

    Rigidbody rb = newFish.GetComponent<Rigidbody>();
    if (rb != null)
    {
      rb.isKinematic = false;
      rb.useGravity = true;
      rb.linearVelocity = Vector3.zero;
      rb.angularVelocity = Vector3.zero;

      Vector3 force =
        transform.right * Random.Range(-sideForce, sideForce)
        + Vector3.up * (upForce + Random.Range(-upwardForceVariance, upwardForceVariance))
        + transform.forward * forwardForce;

      rb.AddForce(force, ForceMode.Impulse);
      rb.AddTorque(Random.insideUnitSphere * spawnTorque, ForceMode.Impulse);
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

  void CleanupSpawnedColliderCache()
  {
    for (int i = spawnedFishColliders.Count - 1; i >= 0; i--)
    {
      if (spawnedFishColliders[i] == null)
      {
        spawnedFishColliders.RemoveAt(i);
      }
    }
  }
}

public class SlicingFishMarker : MonoBehaviour
{
  private bool registered;
  private FishCompetitor sourceFish;
  private bool consumedBySlicing;

  public static int ActiveCount { get; private set; }

  public FishCompetitor SourceFish => sourceFish;

  public static SlicingFishMarker EnsureOn(GameObject fishObject, FishCompetitor sourceFish, float lifetimeSeconds)
  {
    SlicingFishMarker marker = fishObject.GetComponent<SlicingFishMarker>();
    if (marker == null)
    {
      marker = fishObject.AddComponent<SlicingFishMarker>();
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

    if (collider.GetComponentInParent<SlicingFishMarker>() != null)
    {
      return true;
    }

    Rigidbody attachedBody = collider.attachedRigidbody;
    return attachedBody != null && attachedBody.GetComponent<SlicingFishMarker>() != null;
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

public class FishLife : MonoBehaviour
{
  private void OnCollisionEnter(Collision collision)
  {
    if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Water"))
    {
      Destroy(gameObject);
    }
  }
}
