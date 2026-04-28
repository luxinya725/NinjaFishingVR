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

        FishCatch fish = other.GetComponentInParent<FishCatch>();
        XRGrabInteractable grabInteractable = other.GetComponentInParent<XRGrabInteractable>();
        if (!fish.HasOwnerBait && !grabInteractable.isSelected)
        {
            if (other.TryGetComponent<Rigidbody>(out var rb)) { rb.isKinematic = true; }
            coolerCollector.Collect(other.gameObject);
        }
    }
}