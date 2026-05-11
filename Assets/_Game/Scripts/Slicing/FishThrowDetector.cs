using UnityEngine;

public class FishThrowDetector : MonoBehaviour
{
    public float velocityThreshold = 1.5f;
    public float upwardDotThreshold = 0.7f;

    public Transform Hand;

    private Vector3 lastPosition;
    private Vector3 velocity;
    public bool isTracking; // Set to true to start tracking
    public bool ThrowDetected { get; private set; }

    public float speed;

    private void Update()
    {
        if (!isTracking || Hand == null) return;

        Vector3 current = Hand.position;

        velocity = (current - lastPosition) / Time.unscaledDeltaTime;
        lastPosition = current;

        Vector3 dir = velocity.normalized;

        //for display purposes
        speed = velocity.magnitude;

        bool movingFastEnough = velocity.magnitude > velocityThreshold;
        bool movingUp = Vector3.Dot(dir, Vector3.up) > upwardDotThreshold;

        ThrowDetected = movingFastEnough && movingUp;
    }

    public void StartTracking(Transform throwHand)
    {
        isTracking = true;
        Hand = throwHand;
    }

    public void ResetDetection()
    {
        ThrowDetected = false;
        isTracking = false;
        Hand = null;
    }
}