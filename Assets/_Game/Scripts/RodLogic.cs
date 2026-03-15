using UnityEngine;
using UnityEngine.InputSystem;

public class RodLogic : MonoBehaviour
{
    public Transform rodTip;
    public Rigidbody bobber;

    public Transform spool;

    [Header("Line")]
    public float lineLength = 5f;

    [Header("Reel")]
    public float reelSpeed = 10f;
    public float reelRotateAnimSpeed = 10f;
    public float minLength = 0.01f;
    public float maxLength = 20f;

    [Header("Input")]
    public bool reelReleased = false; // VR button will control this
    public InputActionProperty reelReleaseAction;
    public InputActionProperty reelStickAction;

    [SerializeField] AnimationCurve castPowerCurve;

    public float bounceCorrection = 0.2f;

    Vector3 lastRodTipPos;

    float prevLength;

    void Start()
    {
        bobber.useGravity = true;
        bobber.linearDamping = 1.2f;
        bobber.angularDamping = 10f;

        lastRodTipPos = rodTip.position;
    }

    void FixedUpdate()
    {
        // Vector3 rodToBobber = (bobber.position - rodTip.position).normalized;
        // float alignment = Vector3.Dot(rodVelocity, rodToBobber);

        // float speed = rodVelocity.magnitude;
        // float power = castPowerCurve.Evaluate(speed);

        // if (alignment <= 0)
        // {
        //     bobber.linearVelocity += rodVelocity.normalized * power;
        // }

        HandleSlack();

        // Vector3 rodVelocity = (rodTip.position - lastRodTipPos) / Time.fixedDeltaTime;
        // lastRodTipPos = rodTip.position;
        ApplyLineTension();
    }

    void HandleSlack()
    {
        float dist = Vector3.Distance(bobber.position, rodTip.position);

        if (reelReleased)
        {
            if (dist > lineLength)
                lineLength = Mathf.Min(dist, maxLength);
        }
    }

    void ApplyLineTension()
    {
        Vector3 delta = bobber.position - rodTip.position;
        float dist = delta.magnitude;

        if (dist <= lineLength) return;

        Vector3 dir = delta / dist;
        float excess = dist - lineLength;
        bobber.position -= dir * excess;

        float outwardVel = Vector3.Dot(bobber.linearVelocity, dir);

        if (outwardVel > 0)
            bobber.linearVelocity -= dir * outwardVel;
            
            Vector3 rodVelocity = (rodTip.position - lastRodTipPos) / Time.fixedDeltaTime;
            float rodPull = Vector3.Dot(rodVelocity, -dir);
            if (rodPull > 0)
            {
                bobber.linearVelocity -= bounceCorrection * rodPull * dir;
            }
            lastRodTipPos = rodTip.position;
    }

    void Update()
    {
        reelReleased = reelReleaseAction.action.IsPressed();

        Vector2 stick = reelStickAction.action.ReadValue<Vector2>();

        lineLength += stick.y * reelSpeed * Time.deltaTime;
        lineLength = Mathf.Clamp(lineLength, minLength, maxLength);


        float delta = lineLength - prevLength;
        prevLength = lineLength;
        spool.Rotate(0f, 0f, delta * reelRotateAnimSpeed);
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