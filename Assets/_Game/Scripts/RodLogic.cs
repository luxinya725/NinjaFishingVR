using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRCommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRInputDeviceCharacteristics = UnityEngine.XR.InputDeviceCharacteristics;
using XRInputDevices = UnityEngine.XR.InputDevices;

public class RodLogic : MonoBehaviour
{
    [Header("References")]
    public Transform rodTip;
    public Rigidbody bobber;
    public Transform spool;
    private ReelAudio reelAudio;

    [Header("Line")]
    public float lineLength = 5f;
    public float minLength = 0.25f;
    public float maxLength = 20f;
    [Tooltip("Extra slack added while the release is held so the rope solver does not go taut too early during fast casts.")]
    public float releaseLengthBuffer = 0.15f;

    [Header("Reel")]
    public float reelSpeed = 10f;
    public float reelRotateAnimSpeed = 10f;

    [Header("Input (Right Handle)")]
    public InputActionProperty reelReleaseAction;
    [Tooltip("Hold to extend the line.")]
    public InputActionProperty extendLineAction;
    [Tooltip("Hold to retract the line.")]
    public InputActionProperty retractLineAction;
    [Tooltip("Right joystick used to move the bobber across the water surface.")]
    public InputActionProperty reelStickAction;

    [Header("Bobber Surface Steering")]
    [SerializeField] private float bobberSurfaceMoveSpeed = 2.5f;
    [SerializeField] private float stickDeadzone = 0.2f;
    [SerializeField] private float surfaceHeightOffset = 0.03f;
    [SerializeField] private bool useFishManagerWaterSurface = true;
    [SerializeField] private float waterSurfaceY = 45f;
    [SerializeField] private Transform steeringReference;
    [SerializeField] private bool useReferenceSpaceSteering = true;
    [SerializeField] private bool invertSteerX = false;
    [SerializeField] private bool invertSteerY = false;
    [SerializeField] private bool swapSteerAxes = false;
    [Tooltip("Only enable this when you explicitly want the bobber constrained to float on the water surface.")]
    public bool lockBobberToWaterSurface = false;

    [Header("Right Controller Fallback")]
    [SerializeField] private bool useDirectRightControllerFallback = true;
    [SerializeField] private float triggerPressThreshold = 0.15f;

    [Header("Casting")]
    [SerializeField] private float rodVelocityBoost = 0.8f;

    private bool reelReleased;
    private float prevLength;
    private Vector2 steerInput;
    private Vector3 lastRodTipPos;
    private Vector3 rodTipVelocity;

    private Bait bobberBait;
    private FishRaceManager fishRaceManager;
    private XRInputDevice cachedRightController;

    public Vector3 RodTipPosition => rodTip != null ? rodTip.position : transform.position;
    public Vector3 RodTipVelocity => rodTipVelocity;
    public Vector2 SurfaceSteerInput => steerInput;
    public bool ReelReleased => reelReleased;

    void Awake()
    {
        reelAudio = GetComponent<ReelAudio>();
    }

    void Start()
    {
        if (bobber != null)
        {
            bobber.useGravity = true;
            bobber.linearDamping = 1.2f;
            bobber.angularDamping = 10f;
        }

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

        if (rodTip != null)
        {
            lastRodTipPos = rodTip.position;
        }

        prevLength = lineLength;
    }

    void Update()
    {
        reelReleased = IsActionPressed(reelReleaseAction);

        float buttonInput = 0f;
        if (ReadExtendPressed()) buttonInput += 1f;
        if (ReadRetractPressed()) buttonInput -= 1f;

        float effectiveReelSpeed = reelSpeed;
        if (buttonInput < 0) { effectiveReelSpeed *= 1 + lineLength*3f/maxLength; }
        
        lineLength += buttonInput * effectiveReelSpeed * Time.deltaTime;
        lineLength = Mathf.Clamp(lineLength, minLength, maxLength);

        steerInput = ReadSteerInput();

        float delta = lineLength - prevLength; 
        prevLength = lineLength;

        spool?.Rotate(0f, 0f, delta * reelRotateAnimSpeed);
        reelAudio.currentAngularVelocity = delta / Time.deltaTime;
    }

    void FixedUpdate()
    {
        if (rodTip == null)
        {
            rodTipVelocity = Vector3.zero;
            return;
        }

        rodTipVelocity = (rodTip.position - lastRodTipPos) / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
        lastRodTipPos = rodTip.position;

        if (useFishManagerWaterSurface && fishRaceManager != null)
        {
            waterSurfaceY = fishRaceManager.waterSurfaceY;
        }
    }

    public void SyncReleasedLineLengthToDistance()
    {
        if (!reelReleased || bobber == null || rodTip == null)
        {
            return;
        }

        float currentDistance = Vector3.Distance(bobber.position, rodTip.position);
        float desired = currentDistance + releaseLengthBuffer;
        lineLength = Mathf.Clamp(Mathf.Max(lineLength, desired), minLength, maxLength);
    }

    public Vector3 GetSurfaceSteeringVelocity()
    {
        if (bobber == null)
        {
            return Vector3.zero;
        }

        if (bobberBait != null && !bobberBait.IsInWater)
        {
            return Vector3.zero;
        }

        Vector2 stick = steerInput;
        if (stick.sqrMagnitude < stickDeadzone * stickDeadzone)
        {
            return Vector3.zero;
        }

        stick = NormalizeStickMapping(stick);
        Vector3 moveDirection = CalculateMoveDirection(stick);
        if (moveDirection.sqrMagnitude < 0.0001f)
        {
            return Vector3.zero;
        }

        return moveDirection * bobberSurfaceMoveSpeed;
    }

    public bool TryGetWaterSurfaceY(out float y)
    {
        y = waterSurfaceY + surfaceHeightOffset;

        if (!lockBobberToWaterSurface)
        {
            return false;
        }

        if (bobberBait != null && !bobberBait.IsInWater)
        {
            return false;
        }

        return true;
    }

    public float GetRodVelocityBoostAlong(Vector3 ropeDirectionFromTip)
    {
        if (ropeDirectionFromTip.sqrMagnitude < 0.0001f)
        {
            return 0f;
        }

        Vector3 dir = ropeDirectionFromTip.normalized;
        float along = Vector3.Dot(rodTipVelocity, dir);
        return Mathf.Max(0f, along) * rodVelocityBoost;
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

        if (TryGetRightController(out XRInputDevice rightController) &&
            rightController.TryGetFeatureValue(XRCommonUsages.trigger, out float triggerValue))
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

        if (TryGetRightController(out XRInputDevice rightController) &&
            rightController.TryGetFeatureValue(XRCommonUsages.secondaryButton, out bool bPressed))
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

        if (TryGetRightController(out XRInputDevice rightController) &&
            rightController.TryGetFeatureValue(XRCommonUsages.primary2DAxis, out Vector2 rightStick))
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

    bool TryGetRightController(out XRInputDevice rightController)
    {
        if (cachedRightController.isValid)
        {
            rightController = cachedRightController;
            return true;
        }

        XRInputDeviceCharacteristics desired =
            XRInputDeviceCharacteristics.HeldInHand |
            XRInputDeviceCharacteristics.Controller |
            XRInputDeviceCharacteristics.Right;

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
