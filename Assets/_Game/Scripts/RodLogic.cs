using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRCommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRInputDeviceCharacteristics = UnityEngine.XR.InputDeviceCharacteristics;
using XRInputDevices = UnityEngine.XR.InputDevices;

public class RodLogic : MonoBehaviour
{
    public Transform rodTip;
    public Rigidbody bobber;

    public Transform spool;

    public float lineLength = 5f;

    [Header("Reel")]
    public float reelSpeed = 10f;
    public float reelRotateAnimSpeed = 10f;
    public float minLength = 0.01f;
    public float maxLength = 20f;

    [Header("Input (Right Handle)")]
    private bool reelReleased = false; // VR button will control this
    public InputActionProperty reelReleaseAction;
    [Tooltip("Hold to extend the line.")]
    public InputActionProperty extendLineAction;
    [Tooltip("Hold to retract the line.")]
    public InputActionProperty retractLineAction;
    [Tooltip("Right joystick used to move the bobber across the water surface.")]
    public InputActionProperty reelStickAction;

    [Header("Bobber Surface Steering")]
    [SerializeField] private float bobberSurfaceMoveSpeed = 2.5f;
    [SerializeField] private float bobberSurfaceVelocityBlend = 8f;
    [SerializeField] private float stickDeadzone = 0.2f;
    [SerializeField] private float surfaceHeightOffset = 0.03f;
    [SerializeField] private bool useFishManagerWaterSurface = true;
    [SerializeField] private float waterSurfaceY = 45f;
    [SerializeField] private Transform steeringReference;
    [SerializeField] private bool useReferenceSpaceSteering = true;
    [SerializeField] private bool invertSteerX = false;
    [SerializeField] private bool invertSteerY = false;
    [SerializeField] private bool swapSteerAxes = false;

    [Header("Right Controller Fallback")]
    [SerializeField] private bool useDirectRightControllerFallback = true;
    [SerializeField] private float triggerPressThreshold = 0.15f;

    [SerializeField] AnimationCurve castPowerCurve;

    public float bounceCorrection = 0.2f;

    Vector3 lastRodTipPos;

    float prevLength;
    Vector2 steerInput;
    Bait bobberBait;
    FishRaceManager fishRaceManager;
    XRInputDevice cachedRightController;

    private float effectiveLineLength = 0f;

    void Start()
    {
        bobber.useGravity = true;
        bobber.linearDamping = 1.2f;
        bobber.angularDamping = 10f;

        if (steeringReference == null)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                steeringReference = mainCam.transform;
            }
        }

        bobberBait = bobber != null ? bobber.GetComponent<Bait>() : null;
        fishRaceManager = FindAnyObjectByType<FishRaceManager>();
        if (useFishManagerWaterSurface && fishRaceManager != null)
        {
            waterSurfaceY = fishRaceManager.waterSurfaceY;
        }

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
        ApplySurfaceSteering();

        // Vector3 rodVelocity = (rodTip.position - lastRodTipPos) / Time.fixedDeltaTime;
        // lastRodTipPos = rodTip.position;
        ApplyLineTension();
    }

    void HandleSlack()
    {
        effectiveLineLength = Vector3.Distance(bobber.position, rodTip.position);

        if (reelReleased)
        {
            if (effectiveLineLength > lineLength)
                lineLength = Mathf.Min(effectiveLineLength, maxLength);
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
        reelReleased = IsActionPressed(reelReleaseAction);

        float buttonInput = 0f;
        if (ReadExtendPressed())
        {
            buttonInput += 1f;
        }

        if (ReadRetractPressed())
        {
            buttonInput -= 1f;
        }

        float relLineLength = lineLength / effectiveLineLength;
        float reelFixedSpeed = reelSpeed * relLineLength;
        lineLength += buttonInput * reelFixedSpeed * Time.deltaTime;
        lineLength = Mathf.Clamp(lineLength, minLength, maxLength);

        steerInput = ReadSteerInput();


        float delta = lineLength - prevLength;
        prevLength = lineLength;
        spool.Rotate(0f, 0f, delta * reelRotateAnimSpeed);
    }

    void OnEnable()
    {
        EnableAction(reelReleaseAction);
        EnableAction(extendLineAction);
        EnableAction(retractLineAction);
        EnableAction(reelStickAction);
    }

    void OnDisable()
    {
        DisableAction(reelReleaseAction);
        DisableAction(extendLineAction);
        DisableAction(retractLineAction);
        DisableAction(reelStickAction);
    }

    void ApplySurfaceSteering()
    {
        if (bobber == null)
        {
            return;
        }

        if (bobberBait != null && !bobberBait.IsInWater)
        {
            return;
        }

        if (useFishManagerWaterSurface && fishRaceManager != null)
        {
            waterSurfaceY = fishRaceManager.waterSurfaceY;
        }

        Vector2 stick = steerInput;
        if (stick.sqrMagnitude < stickDeadzone * stickDeadzone)
        {
            return;
        }

        stick = NormalizeStickMapping(stick);
        Vector3 moveDirection = CalculateMoveDirection(stick);
        if (moveDirection.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Vector3 targetVelocity = moveDirection * bobberSurfaceMoveSpeed;

        Vector3 currentVelocity = bobber.linearVelocity;
        Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        Vector3 blendedHorizontal = Vector3.Lerp(horizontalVelocity, targetVelocity, bobberSurfaceVelocityBlend * Time.fixedDeltaTime);

        bobber.linearVelocity = new Vector3(blendedHorizontal.x, 0f, blendedHorizontal.z);

        Vector3 pos = bobber.position;
        pos.y = waterSurfaceY + surfaceHeightOffset;
        bobber.position = pos;
    }

    Vector2 NormalizeStickMapping(Vector2 stick)
    {
        if (swapSteerAxes)
        {
            stick = new Vector2(stick.y, stick.x);
        }

        if (invertSteerX)
        {
            stick.x = -stick.x;
        }

        if (invertSteerY)
        {
            stick.y = -stick.y;
        }

        return stick;
    }

    Vector3 CalculateMoveDirection(Vector2 stick)
    {
        if (!useReferenceSpaceSteering || steeringReference == null)
        {
            return new Vector3(stick.x, 0f, stick.y).normalized;
        }

        Vector3 planarForward = Vector3.ProjectOnPlane(steeringReference.forward, Vector3.up).normalized;
        Vector3 planarRight = Vector3.ProjectOnPlane(steeringReference.right, Vector3.up).normalized;

        if (planarForward.sqrMagnitude < 0.0001f || planarRight.sqrMagnitude < 0.0001f)
        {
            return new Vector3(stick.x, 0f, stick.y).normalized;
        }

        return (planarRight * stick.x + planarForward * stick.y).normalized;
    }

    bool IsActionPressed(InputActionProperty actionProperty)
    {
        return actionProperty.action != null && actionProperty.action.IsPressed();
    }

    bool ReadExtendPressed()
    {
        if (IsActionPressed(extendLineAction))
        {
            return true;
        }

        if (!useDirectRightControllerFallback)
        {
            return false;
        }

        if (TryGetRightController(out XRInputDevice rightController)
            && rightController.TryGetFeatureValue(XRCommonUsages.trigger, out float triggerValue))
        {
            return triggerValue >= triggerPressThreshold;
        }

        return false;
    }

    bool ReadRetractPressed()
    {
        if (IsActionPressed(retractLineAction))
        {
            return true;
        }

        if (!useDirectRightControllerFallback)
        {
            return false;
        }

        if (TryGetRightController(out XRInputDevice rightController)
            && rightController.TryGetFeatureValue(XRCommonUsages.secondaryButton, out bool bPressed))
        {
            return bPressed;
        }

        return false;
    }

    Vector2 ReadSteerInput()
    {
        Vector2 actionStick = ReadStickValue(reelStickAction);
        if (actionStick.sqrMagnitude > 0.0001f)
        {
            return actionStick;
        }

        if (!useDirectRightControllerFallback)
        {
            return Vector2.zero;
        }

        if (TryGetRightController(out XRInputDevice rightController)
            && rightController.TryGetFeatureValue(XRCommonUsages.primary2DAxis, out Vector2 rightStick))
        {
            return rightStick;
        }

        return Vector2.zero;
    }

    Vector2 ReadStickValue(InputActionProperty actionProperty)
    {
        if (actionProperty.action == null)
        {
            return Vector2.zero;
        }

        return actionProperty.action.ReadValue<Vector2>();
    }

    void EnableAction(InputActionProperty actionProperty)
    {
        if (actionProperty.action != null)
        {
            actionProperty.action.Enable();
        }
    }

    void DisableAction(InputActionProperty actionProperty)
    {
        if (actionProperty.action != null)
        {
            actionProperty.action.Disable();
        }
    }

    bool TryGetRightController(out XRInputDevice rightController)
    {
        if (cachedRightController.isValid)
        {
            rightController = cachedRightController;
            return true;
        }

        XRInputDeviceCharacteristics desired = XRInputDeviceCharacteristics.HeldInHand
            | XRInputDeviceCharacteristics.Controller
            | XRInputDeviceCharacteristics.Right;

        var devices = new System.Collections.Generic.List<XRInputDevice>();
        XRInputDevices.GetDevicesWithCharacteristics(desired, devices);
        if (devices.Count > 0)
        {
            cachedRightController = devices[0];
            rightController = cachedRightController;
            return true;
        }

        rightController = default;
        return false;
    }
}