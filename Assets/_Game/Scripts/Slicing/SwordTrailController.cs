using UnityEngine;

public class SwordTrailController : MonoBehaviour
{
  public TrailRenderer trail;
  public Transform swordTip;
  public float speedThreshold = 2.0f;
  public float keepAliveTime = 0.15f;
  [SerializeField] private float directionChangeDotThreshold = -0.15f;
  [SerializeField] private float clearOnStopDelay = 0.04f;
  [SerializeField] private float stopSpeedMultiplier = 0.45f;

  [Header("Debug")]
  public float currentSpeed;
  public float smoothSpeed;
  public float maxSpeedRecorded;

  private Vector3 lastPosition;
  private Vector3 lastDirection;
  private float timer;
  private float idleTimer;

  void Start()
  {
    if (trail == null) trail = GetComponentInChildren<TrailRenderer>();
    if (swordTip == null) swordTip = transform;
    lastPosition = swordTip.position;
    lastDirection = Vector3.zero;
  }

  void Update()
  {
    if (trail == null || swordTip == null)
    {
      return;
    }

    Vector3 currentPos = swordTip.position;
    Vector3 displacement = currentPos - lastPosition;
    float distance = displacement.magnitude;
    Vector3 currentDirection = distance > 0.0001f ? displacement / distance : Vector3.zero;

    if (Time.deltaTime > 0)
    {
      currentSpeed = distance / Time.deltaTime;
    }

    smoothSpeed = Mathf.Lerp(smoothSpeed, currentSpeed, Time.deltaTime * 10f);

    if (currentSpeed > maxSpeedRecorded)
    {
      maxSpeedRecorded = currentSpeed;
    }

    bool hasDirectionHistory = lastDirection.sqrMagnitude > 0.0001f;
    bool hasCurrentDirection = currentDirection.sqrMagnitude > 0.0001f;

    if (hasDirectionHistory && hasCurrentDirection)
    {
      float directionDot = Vector3.Dot(lastDirection, currentDirection);

      // Rapid left-right reversals cause TrailRenderer to connect old and new
      // segments into folded ribbons. Clear the trail when the swing reverses.
      if (directionDot < directionChangeDotThreshold && trail.emitting)
      {
        trail.emitting = false;
        trail.Clear();
        timer = 0f;
      }
    }

    if (smoothSpeed > speedThreshold)
    {
      timer = keepAliveTime;
      idleTimer = 0f;
    }

    if (timer > 0)
    {
      trail.emitting = true;
      timer -= Time.deltaTime;
    }
    else
    {
      trail.emitting = false;
    }

    if (smoothSpeed < speedThreshold * stopSpeedMultiplier)
    {
      idleTimer += Time.deltaTime;
      if (idleTimer >= clearOnStopDelay)
      {
        trail.Clear();
      }
    }
    else
    {
      idleTimer = 0f;
    }

    lastPosition = currentPos;
    if (hasCurrentDirection)
    {
      lastDirection = currentDirection;
    }
  }

  [ContextMenu("Reset Max Speed")]
  public void ResetMaxSpeed()
  {
    maxSpeedRecorded = 0;
  }
}
