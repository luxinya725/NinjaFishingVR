using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class BobberLine : MonoBehaviour
{
    public Transform rodTip;
    public Rigidbody bobber;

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

    Vector3 lastRodTipPos;

    void Start()
    {
        bobber.useGravity = true;
        bobber.linearDamping = 1.2f;
        bobber.angularDamping = 10f;

        lastRodTipPos = rodTip.position;
    }

    void FixedUpdate()
    {
        Vector3 rodVelocity = (rodTip.position - lastRodTipPos) / Time.fixedDeltaTime;
        lastRodTipPos = rodTip.position;

        // casting impulse
        if (rodVelocity.magnitude > castVelocityThreshold)
        {
            bobber.linearVelocity += rodVelocity * castMultiplier;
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

        bobber.AddForce(tensionForce);

        float velocityAlongLine = Vector3.Dot(bobber.linearVelocity, dir);
        bobber.AddForce(tensionDamping * velocityAlongLine * -dir);

        if (!reelReleased)
        {
            Vector3 sidewaysVel = bobber.linearVelocity - Vector3.Project(bobber.linearVelocity, dir);
            bobber.linearVelocity -= sidewaysVel * 0.2f;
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