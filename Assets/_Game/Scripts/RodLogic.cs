using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(ReelAudio))]
public class RodLogic : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform rodTip;
    [SerializeField] private Rigidbody bobber;
    [SerializeField] private Transform spool;
    [SerializeField] private Transform WaterPlane;

    private Transform steeringReference;
    private ReelAudio reelAudio;
    private Bait bobberBait;

    [Header("Line")]
    [SerializeField] private float lineLength = 5f;
    [SerializeField] private float minLength = 0.25f;
    [SerializeField] private float maxLength = 20f;
    const float releaseLengthBuffer = 0.15f;

    [Header("Reel")]
    [SerializeField] private float reelSpeed = 10f;
    [SerializeField] private float reelRotateAnimSpeed = 10f;

    [Header("Input (Right Handle)")]
    [SerializeField] private InputActionProperty reelReleaseAction;
    [SerializeField] private InputActionProperty retractLineAction;
    [SerializeField] private InputActionProperty reelStickAction;

    [Header("Bobber Surface Steering")]
    [SerializeField] private float bobberSurfaceMoveSpeed = 2.5f;
    [SerializeField] private float stickDeadzone = 0.2f;

    [Header("Casting")]
    [SerializeField] private float rodVelocityBoost = 0.8f;

    private bool reelReleased;
    private float previousLineLength;
    private Vector2 stickInput;
    private Vector3 lastRodTipPos;
    private Vector3 rodTipVelocity;

    private XRGrabInteractable grabInteractable;
    public XRGrabInteractable GrabInteractable => grabInteractable;

    private bool IsDisabled => !grabInteractable.isSelected;

    public Vector3 RodTipPosition => rodTip != null ? rodTip.position : transform.position;
    public Vector3 RodTipVelocity => rodTipVelocity;
    public bool ReelReleased => reelReleased;
    public float LineLength => lineLength;
    public float WaterSurfaceY => WaterPlane.position.y;
    public bool IsBobberInWater => bobberBait.IsInWater;

    private bool wasFishCaught;

    private void Awake()
    {
        reelAudio = GetComponent<ReelAudio>();
        bobberBait = bobber != null ? bobber.GetComponent<Bait>() : null;
        steeringReference = Camera.main.transform;
        grabInteractable = GetComponent<XRGrabInteractable>();
        grabInteractable.selectEntered.AddListener(EnableActions);
        grabInteractable.selectExited.AddListener(DisableActions);
        DisableActions(null);
    }

    private void Start()
    {
        if (bobber != null)
        {
            bobber.useGravity = true;
            bobber.linearDamping = 1.2f;
            bobber.angularDamping = 10f;
        }
        if (rodTip != null) { lastRodTipPos = rodTip.position; }

        previousLineLength = lineLength;
    }

    private void EnableActions(SelectEnterEventArgs args)
    {
        reelReleaseAction.action?.Enable();
        retractLineAction.action?.Enable();
        reelStickAction.action?.Enable();
    }

    private void DisableActions(SelectExitEventArgs args)
    {
        reelReleaseAction.action?.Disable();
        retractLineAction.action?.Disable();
        reelStickAction.action?.Disable();
    }

    private void Update()
    {
        bool fishCaught = bobberBait.HasCaughtFishAttached;
        if (fishCaught && !wasFishCaught)
        {
            SnapLineLengthNearCurrentDistance(0.15f);
        }
        wasFishCaught = fishCaught;

        reelReleased = (reelReleaseAction.action.IsPressed() || (reelStickAction.action.IsPressed() && IsBobberInWater)) && !fishCaught;

        float reelInput = 0f;

        if (retractLineAction.action.IsPressed() || fishCaught || IsDisabled) { reelInput -= 1f; }

        float effectiveReelSpeed = reelSpeed;
        if (reelInput < 0f && maxLength > 0f)
        {
            if (!retractLineAction.action.IsPressed())
            {
                effectiveReelSpeed *= 1f;
            } else
            {
                effectiveReelSpeed *= 1f + (lineLength * 3f / maxLength);
            }
        }
        lineLength += reelInput * effectiveReelSpeed * Time.deltaTime;
        lineLength = Mathf.Clamp(lineLength, minLength, maxLength);

        stickInput = reelStickAction.action.ReadValue<Vector2>();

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

    private float caughtLaunchGraceUntil;

    public bool InCaughtLaunchGrace =>
        Time.time < caughtLaunchGraceUntil;

    public void StartCaughtLaunchGrace(float duration = 0.35f)
    {
        caughtLaunchGraceUntil = Time.time + duration;
    }

    private void FixedUpdate()
    {
        RefreshRodTipVelocity();
        ApplyBobberSurfaceSteering();
    }

    public void SyncReleasedLineLengthToDistance()
    {
        if (!reelReleased) { return; }
        float currentDistance = Vector3.Distance(bobber.position, rodTip.position);
        float desiredLength = currentDistance + releaseLengthBuffer;
        lineLength = Mathf.Clamp(Mathf.Max(lineLength, desiredLength), minLength, maxLength);
    }

    public float GetRodVelocityBoostAlong(Vector3 ropeDirectionFromTip)
    {
        Vector3 direction = ropeDirectionFromTip.normalized;
        float along = Vector3.Dot(rodTipVelocity, direction);
        return Mathf.Max(0f, along) * rodVelocityBoost;
    }

    private void RefreshRodTipVelocity()
    {
        rodTipVelocity = (rodTip.position - lastRodTipPos) / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
        lastRodTipPos = rodTip.position;
    }

    private void ApplyBobberSurfaceSteering()
    {
        if (bobberBait.HasCaughtFishAttached) { return; }
        if (!IsBobberInWater) { return; }
        if (stickInput.sqrMagnitude < stickDeadzone * stickDeadzone) { return; }

        Vector3 moveDirection;

        if (steeringReference != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(steeringReference.forward, Vector3.up);
            Vector3 right = Vector3.ProjectOnPlane(steeringReference.right, Vector3.up);

            if (forward.sqrMagnitude < 0.0001f || right.sqrMagnitude < 0.0001f)
            {
                moveDirection = new Vector3(stickInput.x, 0f, stickInput.y).normalized;
            }
            else
            {
                forward.Normalize();
                right.Normalize();
                moveDirection = (right * stickInput.x + forward * stickInput.y).normalized;
            }
        }
        else
        {
            moveDirection = new Vector3(stickInput.x, 0f, stickInput.y).normalized;
        }
        Vector3 currentVelocity = bobber.linearVelocity;
        Vector3 steeringVelocity = moveDirection * bobberSurfaceMoveSpeed;
        currentVelocity.x = steeringVelocity.x;
        currentVelocity.z = steeringVelocity.z;
        bobber.linearVelocity = currentVelocity;
    }

    public void SnapLineLengthNearCurrentDistance(float buffer = 0.2f)
    {
        if (bobber == null || rodTip == null) return;

        float currentDistance = Vector3.Distance(bobber.position, rodTip.position);
        lineLength = Mathf.Clamp(currentDistance + buffer, minLength, maxLength);
        previousLineLength = lineLength;
    }
}