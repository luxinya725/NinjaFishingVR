using UnityEngine;

public class XRWorldSpaceTutorialFollower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerRoot;
    [SerializeField] private Transform cameraTransform;

    [Header("Distance")]
    [SerializeField] private float targetRadius = 2.0f;
    [SerializeField] private float minRadius = 1.5f;
    [SerializeField] private float maxRadius = 2.5f;

    [Header("Dead Zones")]
    [SerializeField] private float minViewAngleBeforeMove = 25f;
    [SerializeField] private float horizontalPositionDeadZone = 0.15f;
    [SerializeField] private float heightDeadZone = 0.12f;

    [Header("Height")]
    [SerializeField] private float heightOffset = -0.15f;
    [SerializeField] private float heightSmoothTime = 0.25f;

    [Header("Smoothing")]
    [SerializeField] private float orbitSmoothSpeed = 5f;
    [SerializeField] private float positionSmoothSpeed = 6f;
    [SerializeField] private float rotationSmoothSpeed = 8f;

    private Vector3 currentRadialDirection;
    private Vector3 targetRadialDirection;
    private Vector3 smoothedPlayerAnchor;
    private float heightVelocity;

    private void Start()
    {
        Vector3 flatForward = Flatten(cameraTransform.forward);

        if (flatForward.sqrMagnitude < 0.001f)
            flatForward = Flatten(playerRoot.forward);

        currentRadialDirection = flatForward.normalized;
        targetRadialDirection = currentRadialDirection;

        smoothedPlayerAnchor = playerRoot.position;

        Vector3 startPos = smoothedPlayerAnchor + currentRadialDirection * targetRadius;
        startPos.y = cameraTransform.position.y + heightOffset;

        transform.position = startPos;
    }

    private void LateUpdate()
    {
        if (!playerRoot || !cameraTransform)
            return;

        Vector3 desiredViewDirection = Flatten(cameraTransform.forward);

        if (desiredViewDirection.sqrMagnitude < 0.001f)
            return;

        desiredViewDirection.Normalize();

        float angleFromTarget = Vector3.Angle(targetRadialDirection, desiredViewDirection);

        // When the threshold is exceeded, update the target directly to the current camera view.
        if (angleFromTarget > minViewAngleBeforeMove)
        {
            targetRadialDirection = desiredViewDirection;
        }

        currentRadialDirection = Vector3.Slerp(
            currentRadialDirection,
            targetRadialDirection,
            1f - Mathf.Exp(-orbitSmoothSpeed * Time.deltaTime)
        ).normalized;

        Vector3 rawAnchor = playerRoot.position;
        Vector3 anchorDelta = Flatten(rawAnchor - smoothedPlayerAnchor);

        // Ignore small horizontal head/body jitter.
        if (anchorDelta.magnitude > horizontalPositionDeadZone)
        {
            smoothedPlayerAnchor += anchorDelta - anchorDelta.normalized * horizontalPositionDeadZone;
        }

        Vector3 desiredPosition = smoothedPlayerAnchor + currentRadialDirection * targetRadius;

        float targetHeight = cameraTransform.position.y + heightOffset;
        float currentHeight = transform.position.y;

        if (Mathf.Abs(targetHeight - currentHeight) > heightDeadZone)
        {
            desiredPosition.y = Mathf.SmoothDamp(
                currentHeight,
                targetHeight,
                ref heightVelocity,
                heightSmoothTime
            );
        }
        else
        {
            desiredPosition.y = currentHeight;
        }

        Vector3 finalPosition = Vector3.Lerp(
            transform.position,
            desiredPosition,
            1f - Mathf.Exp(-positionSmoothSpeed * Time.deltaTime)
        );

        Vector3 flatFromPlayer = Flatten(finalPosition - playerRoot.position);
        float distance = flatFromPlayer.magnitude;

        if (distance < minRadius)
        {
            finalPosition = playerRoot.position + flatFromPlayer.normalized * minRadius;
            finalPosition.y = desiredPosition.y;
        }
        else if (distance > maxRadius)
        {
            finalPosition = playerRoot.position + flatFromPlayer.normalized * maxRadius;
            finalPosition.y = desiredPosition.y;
        }

        transform.position = finalPosition;

        FaceCameraYawOnly();
    }

    private void FaceCameraYawOnly()
    {
        Vector3 directionToCamera = Flatten(cameraTransform.position - transform.position);

        if (directionToCamera.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(-directionToCamera.normalized, Vector3.up);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            1f - Mathf.Exp(-rotationSmoothSpeed * Time.deltaTime)
        );
    }

    private static Vector3 Flatten(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}