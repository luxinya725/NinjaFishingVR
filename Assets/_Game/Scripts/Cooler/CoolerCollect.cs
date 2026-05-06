using UnityEngine;

public class CoolerCollect : MonoBehaviour
{
    private CoolerCollector coolerCollector;

    private void Awake()
    {
        coolerCollector = GetComponentInParent<CoolerCollector>();
    }

    private void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryCollect(other);
    }

    private void TryCollect(Collider other)
    {
        if (!other.CompareTag("Fish")) return;
        if (SlicingFishMarker.IsSlicingFish(other)) return;

        FishCompetitor fish = other.GetComponentInParent<FishCompetitor>();
        if (fish != null && fish.CanCollect()) coolerCollector.Collect(fish.gameObject);
    }
}