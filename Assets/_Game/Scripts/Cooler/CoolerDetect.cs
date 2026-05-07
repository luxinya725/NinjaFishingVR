using UnityEngine;

public class CoolerDetect : MonoBehaviour
{
    private CoolerAnimation coolerAnimation;
    private bool lidIsOpen = false;
    private bool sawCollectableFishThisPhysicsStep;

    private void Awake()
    {
        coolerAnimation = GetComponentInParent<CoolerAnimation>();
    }

    private void FixedUpdate()
    {
        SetLidState(sawCollectableFishThisPhysicsStep);
        sawCollectableFishThisPhysicsStep = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsValidFish(other)) return;
        sawCollectableFishThisPhysicsStep = true;
    }

    private void OnTriggerStay(Collider other)
    {
        if (!IsValidFish(other)) return;
        sawCollectableFishThisPhysicsStep = true;
    }

    private bool IsValidFish(Collider other)
    {
        if (other == null) return false;
        if (!other.CompareTag("Fish")) return false;
        if (SlicingFishMarker.IsSlicingFish(other)) return false;

        FishCompetitor fish = other.GetComponentInParent<FishCompetitor>();
        if (fish == null) return false;

        return fish.CanDetect();
    }

    private void SetLidState(bool shouldOpen)
    {
        if (shouldOpen == lidIsOpen) return;

        lidIsOpen = shouldOpen;

        if (lidIsOpen)
            coolerAnimation.Hide();
        else
            coolerAnimation.Show();
    }
}