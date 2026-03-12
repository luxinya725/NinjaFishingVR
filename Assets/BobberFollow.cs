using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class BobberLine : MonoBehaviour
{
    public Transform rodTip;

    [Header("Line")]
    public float lineLength = 5f;
    public float tensionStrength = 60f;
    public float tensionDamping = 8f;

    [Header("Casting")]
    public float castVelocityThreshold = 3f;
    public float castMultiplier = 1.5f;

    [Header("Reel")]
    public float reelSpeed = 10f;
    public float minLength = 0.01f;
    public float maxLength = 20f;

    [Header("Input")]
    public bool reelReleased = false; // VR button will control this

    public InputActionProperty reelReleaseAction;
    public InputActionProperty reelStickAction;

    Rigidbody rb;
    Vector3 lastRodTipPos;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = true;
        rb.linearDamping = 1.2f;
        rb.angularDamping = 10f;

        lastRodTipPos = rodTip.position;
    }

    void FixedUpdate()
    {
        Vector3 rodVelocity = (rodTip.position - lastRodTipPos) / Time.fixedDeltaTime;
        lastRodTipPos = rodTip.position;

        // casting impulse
        if (rodVelocity.magnitude > castVelocityThreshold)
        {
            rb.linearVelocity += rodVelocity * castMultiplier;
        }

        HandleSlack();

        ApplyLineTension();
    }

    void HandleSlack()
    {
        float dist = Vector3.Distance(transform.position, rodTip.position);

        if (reelReleased)
        {
            // line can freely extend
            if (dist > lineLength)
                lineLength = Mathf.Min(dist, maxLength);
        }
    }

    void ApplyLineTension()
    {
        Vector3 delta = transform.position - rodTip.position;
        float dist = delta.magnitude;

        if (dist <= lineLength) return;

        Vector3 dir = delta.normalized;

        float stretch = dist - lineLength;

        Vector3 tensionForce = stretch * tensionStrength * -dir;

        rb.AddForce(tensionForce);

        float velocityAlongLine = Vector3.Dot(rb.linearVelocity, dir);
        rb.AddForce(tensionDamping * velocityAlongLine * -dir);

        if (!reelReleased)
        {
            Vector3 sidewaysVel = rb.linearVelocity - Vector3.Project(rb.linearVelocity, dir);
            rb.linearVelocity -= sidewaysVel * 0.2f;
        }
    }

    void Update()
    {
        reelReleased = reelReleaseAction.action.IsPressed();

        Vector2 stick = reelStickAction.action.ReadValue<Vector2>();

        lineLength += stick.y * reelSpeed * Time.deltaTime;
        lineLength = Mathf.Clamp(lineLength, minLength, maxLength);
    }

    void OnEnable()
    {
        reelReleaseAction.action.Enable();
        reelStickAction.action.Enable();
    }

    void OnDisable()
    {
        reelReleaseAction.action.Disable();
        reelStickAction.action.Disable();
    }
}