using UnityEngine;
using Unity.XR.CoreUtils;

public class SpawnPoint : MonoBehaviour
{
    // public XROrigin xrOrigin;
    // public Transform spawnPoint;

    // [Header("Spawn Settings")]
    // public bool matchHeight = true;

    void Start()
    {
        XROrigin xrOrigin = GetComponent<XROrigin>();
        Vector3 targetPos = transform.position;

        // If height should NOT change, keep current XR Origin Y
        // if (!matchHeight)
        // {
        //     targetPos.y = xrOrigin.transform.position.y;
        // }

        xrOrigin.MoveCameraToWorldLocation(targetPos);
        xrOrigin.MatchOriginUpCameraForward(
            transform.up,
            transform.forward
        );
    }
}

