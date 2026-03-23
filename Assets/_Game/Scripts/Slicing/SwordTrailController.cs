using UnityEngine;

public class SwordTrailController : MonoBehaviour
{
  public TrailRenderer trail;
  public Transform swordTip;
  public float speedThreshold = 2.0f;
  public float keepAliveTime = 0.15f;

  [Header("Debug")]
  public float currentSpeed;
  public float smoothSpeed;
  public float maxSpeedRecorded;

  private Vector3 lastPosition;
  private float timer;

  void Start()
  {
    if (trail == null) trail = GetComponentInChildren<TrailRenderer>();
    if (swordTip == null) swordTip = transform;
    lastPosition = swordTip.position;
  }

  void Update()
  {
    Vector3 currentPos = swordTip.position;
    float distance = Vector3.Distance(currentPos, lastPosition);

    if (Time.deltaTime > 0)
    {
      currentSpeed = distance / Time.deltaTime;
    }

    smoothSpeed = Mathf.Lerp(smoothSpeed, currentSpeed, Time.deltaTime * 10f);

    if (currentSpeed > maxSpeedRecorded)
    {
      maxSpeedRecorded = currentSpeed;
    }

    lastPosition = currentPos;

    if (currentSpeed > speedThreshold)
    {
      timer = keepAliveTime;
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
  }

  [ContextMenu("Reset Max Speed")]
  public void ResetMaxSpeed()
  {
    maxSpeedRecorded = 0;
  }
}