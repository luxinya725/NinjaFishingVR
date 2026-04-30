using System.Collections.Generic;
using UnityEngine;

public class FishSpawner : MonoBehaviour
{
  [Header("Fish Pool")]
  public FishRaceManager fishRaceManager;
  public List<FishCompetitor> fishPool = new List<FishCompetitor>();
  [SerializeField] private bool useFishRaceManagerPool = true;
  public FishCompetitor fishPrefab;

  public float minInterval = 1.0f;
  public float maxInterval = 3.0f;

  public int minSpawnCount = 1;
  public int maxSpawnCount = 3;

  public float upForce = 5f;
  public float sideForce = 2f;

  public Vector3 slicingTargetScale = new Vector3(0.5f, 0.5f, 0.5f);
  public bool isRunning = false;

  private float timer;
  private float nextSpawnTime;
  private readonly List<Collider> spawnedFishColliders = new List<Collider>();

  void Awake()
  {
    if (fishRaceManager == null)
    {
      fishRaceManager = FindAnyObjectByType<FishRaceManager>();
    }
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
      timer = 0;
      SetNextSpawnTime();
    }
  }

  public void StartSpawning()
  {
    Debug.Log("Oi?");
    timer = 0f;
    SetNextSpawnTime();
    isRunning = true;
  }

  public void StopSpawning()
  {
    isRunning = false;
  }

  void SetNextSpawnTime()
  {
    nextSpawnTime = Random.Range(minInterval, maxInterval);
  }

  void SpawnBatch()
  {
    int count = Random.Range(minSpawnCount, maxSpawnCount + 1);

    for (int i = 0; i < count; i++)
    {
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
    if (useFishRaceManagerPool && fishRaceManager != null && fishRaceManager.allActiveFish != null)
    {
      FishCompetitor prefab = ChooseRandomPrefabFromFishData(fishRaceManager.allActiveFish);
      if (prefab != null)
      {
        return prefab;
      }
    }

    if (fishPool.Count > 0)
    {
      FishCompetitor prefab = ChooseRandomPrefabFromFishData(fishPool);
      if (prefab != null)
      {
        return prefab;
      }
    }

    return fishPrefab;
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

    FishCompetitor newFish = Instantiate(prefab, transform.position, Random.rotation, transform);
    FishCompetitor fish = newFish.GetComponent<FishCompetitor>();
    if (fish != null)
    {
      fish.currentState = FishCompetitor.FishState.Caught;
    }

    newFish.transform.localScale = slicingTargetScale;

    Rigidbody rb = newFish.GetComponent<Rigidbody>();
    if (rb != null)
    {
      rb.isKinematic = false;
      rb.useGravity = true;

      Vector3 force = new Vector3(
          Random.Range(-sideForce, sideForce),
          upForce + Random.Range(-1f, 1f),
          0f
      );

      rb.AddForce(force, ForceMode.Impulse);
    }

    RegisterNoCollisionWithOtherSpawnedFish(newFish);
    newFish.gameObject.AddComponent<FishLife>();

    Destroy(newFish, 5f);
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
