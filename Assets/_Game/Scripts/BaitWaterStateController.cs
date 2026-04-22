using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class BaitWaterStateController : MonoBehaviour
{
    [SerializeField] private string waterTag = "Water";
    [SerializeField] private float inWaterLinearDamping = 5f;
    [SerializeField] private float outOfWaterLinearDamping = 0f;

    [SerializeField] private AudioClip splashSoundClip;
    // Alexander attempted addition:
    [SerializeField] private AudioVariations plopVariation;

    private Bait owner;
    private Rigidbody cachedRigidbody;
    private bool isInWater = false;
    private int waterContactCount = 0;
    private float initialLinearDamping = 0f;

    public bool IsInWater => isInWater;

    public void Initialize(Bait baitOwner)
    {
        owner = baitOwner;
        cachedRigidbody = GetComponent<Rigidbody>();
        initialLinearDamping = cachedRigidbody != null ? cachedRigidbody.linearDamping : 0f;
    }

    private void OnCollisionEnter(Collision other)
    {
        HandleWaterContactEnter(other.gameObject);
    }

    private void OnCollisionExit(Collision other)
    {
        HandleWaterContactExit(other.gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleWaterContactEnter(other.gameObject);
    }

    private void OnTriggerExit(Collider other)
    {
        HandleWaterContactExit(other.gameObject);
    }

    private void HandleWaterContactEnter(GameObject otherObject)
    {
        if (!IsWaterObject(otherObject))
        {
            return;
        }

        waterContactCount++;
        if (isInWater)
        {
            return;
        }

        isInWater = true;

        if (cachedRigidbody != null)
        {
            cachedRigidbody.linearDamping = inWaterLinearDamping;
        }

        // Debug.Log("Splash! Attracting fish...");
        if (owner != null)
        {
            // owner.HandleWaterEntered(splashSoundClip);
            float speed = cachedRigidbody.linearVelocity.magnitude;
            plopVariation.Play(Mathf.InverseLerp(0f, 4f, speed));
        }
    }

    private void HandleWaterContactExit(GameObject otherObject)
    {
        if (!IsWaterObject(otherObject))
        {
            return;
        }

        waterContactCount = Mathf.Max(0, waterContactCount - 1);
        if (waterContactCount > 0 || !isInWater)
        {
            return;
        }

        isInWater = false;

        if (cachedRigidbody != null)
        {
            float resetDamping = outOfWaterLinearDamping > 0f ? outOfWaterLinearDamping : initialLinearDamping;
            cachedRigidbody.linearDamping = resetDamping;
        }

        // Debug.Log("Bait left the water! Resetting...");

        if (owner != null)
        {
            owner.HandleWaterExited();
        }
    }

    private bool IsWaterObject(GameObject otherObject)
    {
        if (otherObject == null)
        {
            return false;
        }

        if (otherObject.CompareTag(waterTag))
        {
            return true;
        }

        return string.Equals(otherObject.tag, waterTag, System.StringComparison.OrdinalIgnoreCase);
    }
}
