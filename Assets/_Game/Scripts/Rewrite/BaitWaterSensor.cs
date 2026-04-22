using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class BaitWaterSensor : MonoBehaviour
{
    [Header("Water Detection")]
    [SerializeField] private string waterTag = "Water";
    [SerializeField] private float inWaterLinearDamping = 5f;
    [SerializeField] private float outOfWaterLinearDamping = 0f;
    [SerializeField] private AudioClip splashSoundClip;
    [SerializeField] private AudioVariations plopVariation;

    private BaitController owner;
    private Rigidbody body;
    private bool isInWater;
    private int waterContactCount;
    private float initialLinearDamping;

    public bool IsInWater => isInWater;

    public void Initialize(BaitController baitController)
    {
        owner = baitController;
        body = GetComponent<Rigidbody>();
        initialLinearDamping = body != null ? body.linearDamping : 0f;
    }

    private void Awake()
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody>();
            initialLinearDamping = body != null ? body.linearDamping : 0f;
        }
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

        if (body != null)
        {
            body.linearDamping = inWaterLinearDamping;
        }

        PlaySplashFeedback();
        owner?.NotifyEnteredWater();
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

        if (body != null)
        {
            float damping = outOfWaterLinearDamping > 0f ? outOfWaterLinearDamping : initialLinearDamping;
            body.linearDamping = damping;
        }

        owner?.NotifyExitedWater();
    }

    private void PlaySplashFeedback()
    {
        if (plopVariation != null && body != null)
        {
            float speed = body.linearVelocity.magnitude;
            plopVariation.Play(Mathf.InverseLerp(0f, 4f, speed));
            return;
        }

        if (splashSoundClip != null && SoundFXManager.instance != null)
        {
            SoundFXManager.instance.PlaySoundFXClip(splashSoundClip, transform, 1f);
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