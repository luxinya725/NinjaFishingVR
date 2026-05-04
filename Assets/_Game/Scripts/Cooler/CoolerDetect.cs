using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class CoolerDetect : MonoBehaviour
{
    [SerializeField] private float detectionRadius = 1f;
    [SerializeField] private LayerMask fishLayer;

    private CoolerAnimation coolerAnimation;
    private readonly Collider[] hitBuffer = new Collider[16];
    private bool lidIsOpen = false;

    private void Awake()
    {
        coolerAnimation = GetComponentInParent<CoolerAnimation>();
    }

    private void FixedUpdate()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position, detectionRadius, hitBuffer, fishLayer);

        bool fishNearby = false;
        for (int i = 0; i < count; i++)
        {
            Collider hit = hitBuffer[i];
            if (hit != null && hit.CompareTag("Fish") && !SlicingFishMarker.IsSlicingFish(hit))
            {
                fishNearby = true;
                break;
            }
        }

        if (fishNearby == lidIsOpen) return;

        lidIsOpen = fishNearby;
        if (lidIsOpen) coolerAnimation.Hide();
        else coolerAnimation.Show();
    }
}
