using UnityEngine;

public class SimpleSlicer : MonoBehaviour
{
  public GameObject halfFishPrefab;
  public float explosionForce = 5f;

  void OnTriggerEnter(Collider other)
  {
    Debug.Log(other);
    if (other.CompareTag("Fish"))
    {
      Vector3 spawnPos = other.transform.position;
      Quaternion spawnRot = other.transform.rotation;

      SpawnHalf(spawnPos, spawnRot, Vector3.left);
      SpawnHalf(spawnPos, spawnRot, Vector3.right);

      Destroy(other.gameObject);

      Debug.Log("Sliced!");
    }
  }

  void SpawnHalf(Vector3 pos, Quaternion rot, Vector3 direction)
  {
    GameObject half = Instantiate(halfFishPrefab, pos, rot);

    Rigidbody rb = half.GetComponent<Rigidbody>();
    if (rb != null)
    {
      Vector3 force = (direction + Vector3.up * 0.5f) * explosionForce;
      rb.AddForce(force, ForceMode.Impulse);
    }

    Destroy(half, 3f);
  }
}