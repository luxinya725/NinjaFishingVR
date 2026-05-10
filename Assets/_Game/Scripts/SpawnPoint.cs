using UnityEngine;
using Unity.XR.CoreUtils;

public class SpawnPoint : MonoBehaviour
{
    // public XROrigin xrOrigin;
    // public Transform spawnPoint;

    void Start()
    {
        XROrigin xrOrigin = GetComponent<XROrigin>();
        xrOrigin.MoveCameraToWorldLocation(transform.position);
        xrOrigin.MatchOriginUpCameraForward(transform.up, transform.forward);
    }
}

