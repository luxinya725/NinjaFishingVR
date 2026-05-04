using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class CoolerCollect : MonoBehaviour
{
    private CoolerCollector coolerCollector;

    private void Awake()
    {
        coolerCollector = GetComponentInParent<CoolerCollector>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Fish")) return;
        if (SlicingFishMarker.IsSlicingFish(other)) return;

        FishCatch fish = other.GetComponentInParent<FishCatch>();
        XRGrabInteractable grabInteractable = other.GetComponentInParent<XRGrabInteractable>();
        if (fish != null && grabInteractable != null && !fish.HasOwnerBait && !grabInteractable.isSelected)
        {
            Rigidbody rb = fish.GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = true; }
            coolerCollector.Collect(fish.gameObject);
        }
    }
}
