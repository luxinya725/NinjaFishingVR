using System.Collections.Generic;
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
    [SerializeField] private Transform rodTip;
    [SerializeField] private Rigidbody bobber;
    [SerializeField] private Transform spool;
    [SerializeField] private Transform steeringReference;

    private ReelAudio reelAudio;
    private Bait bobberBait;
    private FishRaceManager fishRaceManager;
    private XRInputDevice cachedRightController;

    [Header("Line")]
    [SerializeField] private float lineLength = 5f;
    [SerializeField] private float minLength = 0.25f;
    [SerializeField] private float maxLength = 20f;
    [SerializeField] private float releaseLengthBuffer = 0.15f;

    [Header("Reel")]
    [SerializeField] private float reelSpeed = 10f;
    [SerializeField] private float reelRotateAnimSpeed = 10f;

    [Header("Input (Right Handle)")]
    [SerializeField] private InputActionProperty reelReleaseAction;
    [SerializeField] private InputActionProperty extendLineAction;
    [SerializeField] private InputActionProperty retractLineAction;
    [SerializeField] private InputActionProperty reelStickAction;

    [Header("Bobber Surface Steering")]
    [SerializeField] private float bobberSurfaceMoveSpeed = 2.5f;
    [SerializeField] private float stickDeadzone = 0.2f;
    [SerializeField] private bool useReferenceSpaceSteering = true;
    [SerializeField] private bool invertSteerX = false;
    [SerializeField] private bool invertSteerY = false;
    [SerializeField] private bool swapSteerAxes = false;
    [SerializeField] private bool lockBobberToWaterSurface = false;
    [SerializeField] private float surfaceHeightOffset = 0.03f;

    [Header("Water")]
    [SerializeField] private bool useFishManagerWaterSurface = true;
    [SerializeField] private float waterSurfaceY = 45f;

    [Header("Right Controller Fallback")]
    [SerializeField] private bool useDirectRightControllerFallback = true;
    [SerializeField] private float triggerPressThreshold = 0.15f;

    [Header("Casting")]
    [SerializeField] private float rodVelocityBoost = 0.8f;

    private bool reelReleased;
    private float previousLineLength;
    private Vector2 cachedSteerInput;
    private Vector3 lastRodTipPos;
    private Vector3 rodTipVelocity;

    public Vector3 RodTipPosition => rodTip != null ? rodTip.position : transform.position;
    public Vector3 RodTipVelocity => rodTipVelocity;
    public bool ReelReleased => reelReleased;
    public float LineLength => lineLength;

    private void Awake()
    {
        reelAudio = GetComponent<ReelAudio>();
        bobberBait = bobber != null ? bobber.GetComponent<Bait>() : null;
        fishRaceManager = FindAnyObjectByType<FishRaceManager>();

        if (steeringReference == null && Camera.main != null)
        {
            steeringReference = Camera.main.transform;
        }
    }

    private void Start()
    {
        if (bobber != null)
        {
            bobber.useGravity = true;
            bobber.linearDamping = 1.2f;
            bobber.angularDamping = 10f;
        }

        if (rodTip != null)
        {
            lastRodTipPos = rodTip.position;
        }

        RefreshWaterSurface();
        previousLineLength = lineLength;
    }

    private void OnEnable()
    {
        EnableAction(reelReleaseAction);
        EnableAction(extendLineAction);
        EnableAction(retractLineAction);
        EnableAction(reelStickAction);
    }

    private void OnDisable()
    {
        DisableAction(reelReleaseAction);
        DisableAction(extendLineAction);
        DisableAction(retractLineAction);
        DisableAction(reelStickAction);
    }

    private void Update()
    {
        reelReleased = IsPressed(reelReleaseAction);

        float reelInput = 0f;
        if (ReadExtendPressed()) reelInput += 1f;
        if (ReadRetractPressed()) reelInput -= 1f;

        float effectiveReelSpeed = reelSpeed;
        if (reelInput < 0f && maxLength > 0f)
        {
            effectiveReelSpeed *= 1f + (lineLength * 3f / maxLength);
        }

        lineLength += reelInput * effectiveReelSpeed * Time.deltaTime;
        lineLength = Mathf.Clamp(lineLength, minLength, maxLength);

        cachedSteerInput = ReadSteerInput();

        float deltaLength = lineLength - previousLineLength;
        previousLineLength = lineLength;

        if (spool != null)
        {
            spool.Rotate(0f, 0f, deltaLength * reelRotateAnimSpeed, Space.Self);
        }

        if (reelAudio != null)
        {
            reelAudio.currentAngularVelocity = Mathf.Abs(deltaLength) / Mathf.Max(Time.deltaTime, 0.0001f);
        }
    }

    private void FixedUpdate()
    {
        RefreshRodTipVelocity();
        RefreshWaterSurface();
        ApplyBobberSurfaceSteering();
        ApplyWaterSurfaceLock();
    }

    public void SyncReleasedLineLengthToDistance()
    {
        if (!reelReleased || bobber == null || rodTip == null)
        {
            return;
        }

        float currentDistance = Vector3.Distance(bobber.position, rodTip.position);
        float desiredLength = currentDistance + releaseLengthBuffer;
        lineLength = Mathf.Clamp(Mathf.Max(lineLength, desiredLength), minLength, maxLength);
    }

    public float GetRodVelocityBoostAlong(Vector3 ropeDirectionFromTip)
    {
        if (ropeDirectionFromTip.sqrMagnitude < 0.0001f)
        {
            return 0f;
        }

        Vector3 direction = ropeDirectionFromTip.normalized;
        float along = Vector3.Dot(rodTipVelocity, direction);
        return Mathf.Max(0f, along) * rodVelocityBoost;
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

    private void RefreshRodTipVelocity()
    {
        if (rodTip == null)
        {
            rodTipVelocity = Vector3.zero;
            return;
        }

        rodTipVelocity = (rodTip.position - lastRodTipPos) / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
        lastRodTipPos = rodTip.position;
    }

    private void RefreshWaterSurface()
    {
        if (useFishManagerWaterSurface && fishRaceManager != null)
        {
            waterSurfaceY = fishRaceManager.waterSurfaceY;
        }
    }

    private void ApplyBobberSurfaceSteering()
    {
        if (bobber == null)
        {
            return;
        }

        if (bobberBait != null && !bobberBait.IsInWater)
        {
            return;
        }

        Vector2 stick = cachedSteerInput;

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

        if (stick.sqrMagnitude < stickDeadzone * stickDeadzone)
        {
            return;
        }

        Vector3 moveDirection;

        if (useReferenceSpaceSteering && steeringReference != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(steeringReference.forward, Vector3.up);
            Vector3 right = Vector3.ProjectOnPlane(steeringReference.right, Vector3.up);

            if (forward.sqrMagnitude < 0.0001f || right.sqrMagnitude < 0.0001f)
            {
                moveDirection = new Vector3(stick.x, 0f, stick.y).normalized;
            }
            else
            {
                forward.Normalize();
                right.Normalize();
                moveDirection = (right * stick.x + forward * stick.y).normalized;
            }
        }
        else
        {
            moveDirection = new Vector3(stick.x, 0f, stick.y).normalized;
        }

        Vector3 currentVelocity = bobber.linearVelocity;
        Vector3 steeringVelocity = moveDirection * bobberSurfaceMoveSpeed;

        currentVelocity.x = steeringVelocity.x;
        currentVelocity.z = steeringVelocity.z;

        bobber.linearVelocity = currentVelocity;
    }

    private void ApplyWaterSurfaceLock()
    {
        if (bobber == null)
        {
            return;
        }

        if (!TryGetWaterSurfaceY(out float surfaceY))
        {
            return;
        }

        Vector3 position = bobber.position;
        position.y = surfaceY;
        bobber.MovePosition(position);

        Vector3 velocity = bobber.linearVelocity;
        if (velocity.y < 0f)
        {
            velocity.y = 0f;
            bobber.linearVelocity = velocity;
        }
    }

    private bool IsPressed(InputActionProperty actionProperty)
    {
        return actionProperty.action != null && actionProperty.action.IsPressed();
    }

    private bool ReadExtendPressed()
    {
        if (IsPressed(extendLineAction))
        {
            return true;
        }

        if (!useDirectRightControllerFallback)
        {
            return false;
        }

        return TryGetRightController(out XRInputDevice rightController) &&
               rightController.TryGetFeatureValue(XRCommonUsages.trigger, out float triggerValue) &&
               triggerValue >= triggerPressThreshold;
    }

    private bool ReadRetractPressed()
    {
        if (IsPressed(retractLineAction))
        {
            return true;
        }

        if (!useDirectRightControllerFallback)
        {
            return false;
        }

        return TryGetRightController(out XRInputDevice rightController) &&
               rightController.TryGetFeatureValue(XRCommonUsages.secondaryButton, out bool pressed) &&
               pressed;
    }

    private Vector2 ReadSteerInput()
    {
        Vector2 actionValue = reelStickAction.action != null
            ? reelStickAction.action.ReadValue<Vector2>()
            : Vector2.zero;

        if (actionValue.sqrMagnitude > 0.0001f)
        {
            return actionValue;
        }

        if (!useDirectRightControllerFallback)
        {
            return Vector2.zero;
        }

        if (TryGetRightController(out XRInputDevice rightController) &&
            rightController.TryGetFeatureValue(XRCommonUsages.primary2DAxis, out Vector2 stick))
        {
            return stick;
        }

        return Vector2.zero;
    }

    private bool TryGetRightController(out XRInputDevice rightController)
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

        List<XRInputDevice> devices = new();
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

    private static void EnableAction(InputActionProperty actionProperty)
    {
        actionProperty.action?.Enable();
    }

    private static void DisableAction(InputActionProperty actionProperty)
    {
        actionProperty.action?.Disable();
    }
}