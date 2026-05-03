using UnityEngine;

public class SimpleSlicer : MonoBehaviour
{
  public GameObject halfFishPrefab;
  public float explosionForce = 5f;

  void OnTriggerEnter(Collider other)
  {
    // Debug.Log(other);
    GameObject rootObject = other.attachedRigidbody != null
      ? other.attachedRigidbody.gameObject
      : other.transform.root.gameObject;

    if (rootObject.CompareTag("Fish"))
    {
      Vector3 spawnPos = other.bounds.center;
      Quaternion spawnRot = rootObject.transform.rotation;

      SpawnHalf(spawnPos, spawnRot, Vector3.left);
      SpawnHalf(spawnPos, spawnRot, Vector3.right);

      ConvertFishToSushiIngredient(rootObject);
      
      Destroy(rootObject);
      HapticManager.Instance.Play(HapticManager.HapticType.Slice, "right");
      TutorialManager.NotifyFishSliced();
      // Debug.Log("Sliced!");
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

  void ConvertFishToSushiIngredient(GameObject rootObject)
  {
    if (Inventory.storage == null)
    {
      return;
    }

    SlicingFishMarker slicingMarker = rootObject.GetComponent<SlicingFishMarker>();
    FishCompetitor fish = slicingMarker != null
      ? slicingMarker.SourceFish
      : rootObject.GetComponentInChildren<FishCompetitor>();

    if (fish == null)
    {
      return;
    }

    if (slicingMarker != null)
    {
      slicingMarker.ConsumeForSlicing();
    }
    else
    {
      Inventory.storage.RemoveFishRaw(fish);
    }

    Inventory.storage.AddFishSushiIngredient(fish);
  }
}
