using UnityEngine;
using Unity.XR.CoreUtils;

public class SpawnPoint : MonoBehaviour
{
    public XROrigin xrOrigin;
    public Transform spawnPoint;

    [Header("Spawn Settings")]
    public bool matchHeight = true;

    void Start()
    {
        Vector3 targetPos = spawnPoint.position;

        // If height should NOT change, keep current XR Origin Y
        // if (!matchHeight)
        // {
        //     targetPos.y = xrOrigin.transform.position.y;
        // }

        xrOrigin.MoveCameraToWorldLocation(targetPos);
        xrOrigin.MatchOriginUpCameraForward(
            spawnPoint.up,
            spawnPoint.forward
        );
    }
}

