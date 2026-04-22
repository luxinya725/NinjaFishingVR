using UnityEngine;

public class FishSpawner : MonoBehaviour
{
  public GameObject fishPrefab;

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
    if (fishPrefab == null) return;

    int count = Random.Range(minSpawnCount, maxSpawnCount + 1);

    for (int i = 0; i < count; i++)
    {
      SpawnSingleFish();
    }
  }

  void SpawnSingleFish()
  {
    GameObject newFish = Instantiate(fishPrefab, transform.position, Random.rotation, transform);
    newFish.GetComponent<FishCompetitor>().currentState = FishCompetitor.FishState.Caught;
    // newFish.transform.localScale = slicingTargetScale;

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

    newFish.AddComponent<FishLife>();

    Destroy(newFish, 5f);
  }
}

public class FishLife : MonoBehaviour
{
  private void OnCollisionEnter(Collision collision)
  {
    if (collision.gameObject.CompareTag("Ground"))
    {
      Destroy(gameObject);
    }
  }
}
