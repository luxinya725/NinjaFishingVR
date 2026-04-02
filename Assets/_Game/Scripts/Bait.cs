using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRCommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRInputDeviceCharacteristics = UnityEngine.XR.InputDeviceCharacteristics;
using XRInputDevices = UnityEngine.XR.InputDevices;


[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BaitRaceController))]
[RequireComponent(typeof(BaitHookMinigameController))]
[RequireComponent(typeof(BaitWaterStateController))]
[DisallowMultipleComponent]
public class Bait : MonoBehaviour, IBaitRaceTarget
{
    [Header("Runtime State")]
    [Tooltip("True while a fish is currently attached to this bait.")]
    [SerializeField] private bool hooked;

    [Header("Attraction")]
    [Tooltip("How often to refresh nearby fish attraction while bobber is floating and no fish is hooked.")]
    [SerializeField] private float attractionRefreshInterval = 0.75f;

    [Header("Catch Landing")]
    [Tooltip("Optional boat landing point used when releasing a caught fish from the bobber.")]
    [SerializeField] private Transform caughtFishBoatLandingPoint;

    [Header("Boat Release Physics")]
    [Tooltip("Layers considered solid boat surfaces when dropping fish on release.")]
    [SerializeField] private LayerMask boatCollisionMask = ~0;
    [Tooltip("Deprecated: caught fish now stays attached while pulling and is released explicitly.")]
    [SerializeField] private bool autoReleaseOnWaterExit = false;
    [Tooltip("Height above landing point used as the ray start when resolving a release spot on boat.")]
    [SerializeField] private float boatReleaseRayStartHeight = 2.5f;
    [Tooltip("Maximum downward ray distance used to find the boat surface.")]
    [SerializeField] private float boatReleaseRayDistance = 6f;
    [Tooltip("Small upward offset from the detected surface to avoid starting inside colliders.")]
    [SerializeField] private float boatReleaseSurfaceOffset = 0.04f;
    [Tooltip("Fallback height above landing point when no collider surface is detected.")]
    [SerializeField] private float boatReleaseFallbackHeight = 0.35f;
    [Tooltip("Initial downward speed when releasing fish onto the boat.")]
    [SerializeField] private float boatReleaseDownwardSpeed = 0f;

    [Header("Hook Result Indicator")]
    [Tooltip("How long to show the catch/escape status overlay after hook minigame completes.")]
    [SerializeField] private float hookResultIndicatorDuration = 1.75f;

    [Header("Caught Fish Carry & Release")]
    [Tooltip("Deprecated toggle kept for compatibility. Successful catches now always stick to the bobber until release.")]
    [SerializeField] private bool keepCaughtFishAttachedToBobber = true;
    [Tooltip("Optional explicit action for releasing a caught fish from the bobber.")]
    [SerializeField] private InputActionProperty releaseCaughtFishAction;
    [Tooltip("Use right controller A button (primaryButton) as fallback detach input.")]
    [SerializeField] private bool useRightControllerAButtonFallback = true;

    private BaitRaceController raceController;
    private BaitHookMinigameController hookMinigameController;
    private BaitWaterStateController waterStateController;
    private FishRaceManager fishRaceManager;
    private FishCompetitor caughtFish;
    private float nextAttractionRefreshTime;
    private int lastHookResultState;
    private float hookResultIndicatorUntilTime;
    private bool caughtFishAttachedToBobber;
    private XRInputDevice cachedRightController;

    public bool Hooked => hooked;
    public bool IsInWater => waterStateController != null && waterStateController.IsInWater;
    public float biteRadius => raceController != null ? raceController.BiteRadius : 0f;

    public bool HookMinigameActive => hookMinigameController != null && hookMinigameController.IsActive;
    public bool FishWasCaughtInMinigame => hookMinigameController != null && hookMinigameController.FishWasCaught;
    public bool LastBobberInsideCircle => hookMinigameController != null && hookMinigameController.LastBobberInsideCircle;
    public float HookProgress => hookMinigameController != null ? hookMinigameController.HookProgress : 0f;
    public float LastFishDifficulty => hookMinigameController != null ? hookMinigameController.LastFishDifficulty : 0f;
    public float HookTargetRadius => hookMinigameController != null ? hookMinigameController.HookTargetRadius : 0f;
    public Vector3 HookCirclePosition => hookMinigameController != null ? hookMinigameController.HookCirclePosition : transform.position;
    public bool HasRecentHookResult => lastHookResultState != 0 && Time.time <= hookResultIndicatorUntilTime;
    public bool LastHookResultWasCatch => lastHookResultState > 0;

    Transform IBaitRaceTarget.BaitTransform => transform;
    float IBaitRaceTarget.BiteRadius => biteRadius;

    internal FishCompetitor CurrentCaughtFish => caughtFish;

    private void Awake()
    {
        raceController = GetOrCreateComponent<BaitRaceController>();
        hookMinigameController = GetOrCreateComponent<BaitHookMinigameController>();
        waterStateController = GetOrCreateComponent<BaitWaterStateController>();
        GetOrCreateComponent<BaitResultIndicatorUI>();
        GetOrCreateComponent<BaitDebugView>();

        raceController.Initialize(this);
        hookMinigameController.Initialize(this, raceController);
        waterStateController.Initialize(this);
        TryAutoAssignBoatLandingPoint();

        nextAttractionRefreshTime = Time.time;
    }

    private void OnEnable()
    {
        EnableAction(releaseCaughtFishAction);
    }

    private void OnDisable()
    {
        DisableAction(releaseCaughtFishAction);
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            return;
        }

        // Keep controller components present in edit mode so their serialized fields
        // (like hook target ring references) are visible and assignable in Inspector.
        raceController = GetOrCreateComponent<BaitRaceController>();
        hookMinigameController = GetOrCreateComponent<BaitHookMinigameController>();
        waterStateController = GetOrCreateComponent<BaitWaterStateController>();
        GetOrCreateComponent<BaitResultIndicatorUI>();
        GetOrCreateComponent<BaitDebugView>();
    }

    private void Update()
    {
        if (raceController != null)
        {
            raceController.TickRace();
        }

        HandleCaughtFishReleaseInput();

        if (hooked || !IsInWater || attractionRefreshInterval <= 0f)
        {
            return;
        }

        if (raceController != null && raceController.HasActiveRace)
        {
            return;
        }

        if (Time.time < nextAttractionRefreshTime)
        {
            return;
        }

        AttractNearbyFish();
        nextAttractionRefreshTime = Time.time + attractionRefreshInterval;
    }

    private T GetOrCreateComponent<T>() where T : Component
    {
        T found = GetComponent<T>();
        return found != null ? found : gameObject.AddComponent<T>();
    }

    public void AttractNearbyFish()
    {
        if (raceController == null)
        {
            return;
        }

        raceController.AttractNearbyFish();
    }

    public void DeclareWinner(FishCompetitor winner)
    {
        if (raceController == null)
        {
            return;
        }

        raceController.DeclareWinner(winner);
    }

    internal void OnFishWonRace(FishCompetitor winner)
    {
        if (winner == null)
        {
            return;
        }

        hooked = true;
        caughtFish = winner;
        hookMinigameController.Begin(winner);
    }

    internal void HandleWaterEntered(AudioClip splashSoundClip)
    {
        AttractNearbyFish();
        nextAttractionRefreshTime = Time.time + attractionRefreshInterval;

        if (splashSoundClip != null && SoundFXManager.instance != null)
        {
            SoundFXManager.instance.PlaySoundFXClip(splashSoundClip, transform, 1f);
        }
    }

    internal void HandleWaterExited()
    {
        // If a catch already succeeded, keep that fish instead of wiping it when reeling out of water.
        if (caughtFish != null && lastHookResultState > 0)
        {
            if (raceController != null)
            {
                raceController.ResetCurrentRace();
            }

            if (caughtFishAttachedToBobber)
            {
                hooked = true;
                return;
            }

            // Recover to attached carry state if outcome succeeded but flag drifted.
            AttachCaughtFishToBobber();
            hooked = caughtFishAttachedToBobber;
            return;
        }

        ResetFishingState(destroyCaughtFish: true);
    }

    internal void HandleHookMinigameFinished(bool fishCaught)
    {
        lastHookResultState = fishCaught ? 1 : -1;
        hookResultIndicatorUntilTime = Time.time + Mathf.Max(0.1f, hookResultIndicatorDuration);

        if (fishCaught)
        {
            // Keep catch flow deterministic: successful fish always stays on bobber
            // until the player releases it.
            AttachCaughtFishToBobber();
            if (raceController != null)
            {
                raceController.ResetCurrentRace();
            }

            hooked = caughtFish != null;
            return;
        }

        ResetFishingState(destroyCaughtFish: true);
    }

    public void ResetFishingState(bool destroyCaughtFish = true)
    {
        if (raceController != null)
        {
            raceController.ResetCurrentRace();
        }

        if (hookMinigameController != null && hookMinigameController.IsActive)
        {
            hookMinigameController.Cancel();
        }

        if (destroyCaughtFish)
        {
            ReleaseCaughtFish();
        }
        else
        {
            caughtFish = null;
            hooked = false;
        }

        nextAttractionRefreshTime = Time.time + Mathf.Max(0f, attractionRefreshInterval);
    }

    internal void TryPlaceCaughtFishOnBoat()
    {
        if (caughtFish == null)
        {
            return;
        }

        if (!TryGetBoatReleasePosition(out Vector3 releasePosition))
        {
            return;
        }

        Transform fishTransform = caughtFish.transform;
        fishTransform.SetParent(null, worldPositionStays: true);
        fishTransform.position = releasePosition;
        if (caughtFishBoatLandingPoint != null)
        {
            fishTransform.rotation = caughtFishBoatLandingPoint.rotation;
        }

        Rigidbody fishBody = caughtFish.GetComponent<Rigidbody>();
        if (fishBody != null)
        {
            ConfigureFishBodyForBoatCollisionDrop(fishBody);
            fishBody.linearVelocity = Vector3.down * Mathf.Max(0f, boatReleaseDownwardSpeed);
        }

        caughtFish = null;
        caughtFishAttachedToBobber = false;
        hooked = false;
    }

    internal void ReleaseCaughtFish()
    {
        if (caughtFish != null)
        {
            Destroy(caughtFish.gameObject);
            caughtFish = null;
        }

        caughtFishAttachedToBobber = false;
        hooked = false;
    }

    private void AttachCaughtFishToBobber()
    {
        if (caughtFish == null)
        {
            caughtFishAttachedToBobber = false;
            hooked = false;
            return;
        }

        Transform fishTransform = caughtFish.transform;
        fishTransform.SetParent(transform, worldPositionStays: false);
        fishTransform.localPosition = Vector3.zero;
        fishTransform.localRotation = Quaternion.identity;

        Rigidbody fishBody = caughtFish.GetComponent<Rigidbody>();
        if (fishBody != null)
        {
            fishBody.isKinematic = true;
            fishBody.useGravity = false;
            fishBody.linearVelocity = Vector3.zero;
            fishBody.angularVelocity = Vector3.zero;
        }

        caughtFish.OnCaught();
        caughtFishAttachedToBobber = true;
    }

    private void HandleCaughtFishReleaseInput()
    {
        if (!caughtFishAttachedToBobber || caughtFish == null)
        {
            return;
        }

        if (!ReadReleasePressed())
        {
            return;
        }

        // Manual release should always release the fish, even if a boat raycast misses.
        ReleaseCaughtFishFromBobber(requireBoatLandingPoint: false);
    }

    private void ReleaseCaughtFishFromBobber(bool requireBoatLandingPoint)
    {
        if (caughtFish == null)
        {
            caughtFishAttachedToBobber = false;
            hooked = false;
            return;
        }

        EnsureFishHasSolidColliderForBoatCollision();
        bool hasBoatReleasePosition = TryGetBoatReleasePosition(out Vector3 releasePosition);
        if (requireBoatLandingPoint && !hasBoatReleasePosition)
        {
            // For auto-release flows, keep the fish attached if no landing point exists.
            hooked = true;
            caughtFishAttachedToBobber = true;
            return;
        }

        Transform fishTransform = caughtFish.transform;
        fishTransform.SetParent(null, worldPositionStays: true);

        if (hasBoatReleasePosition)
        {
            fishTransform.position = releasePosition;
            if (caughtFishBoatLandingPoint != null)
            {
                fishTransform.rotation = caughtFishBoatLandingPoint.rotation;
            }
        }

        Rigidbody fishBody = caughtFish.GetComponent<Rigidbody>();
        if (fishBody != null)
        {
            ConfigureFishBodyForBoatCollisionDrop(fishBody);

            if (hasBoatReleasePosition)
            {
                fishBody.linearVelocity = Vector3.down * Mathf.Max(0f, boatReleaseDownwardSpeed);
            }
            else
            {
                fishBody.linearVelocity = Vector3.zero;
            }
        }

        caughtFishAttachedToBobber = false;
        hooked = false;
        caughtFish = null;

        nextAttractionRefreshTime = Time.time + Mathf.Max(0f, attractionRefreshInterval);
    }

    private void ConfigureFishBodyForBoatCollisionDrop(Rigidbody fishBody)
    {
        if (fishBody == null)
        {
            return;
        }

        fishBody.isKinematic = false;
        fishBody.useGravity = true;
        fishBody.detectCollisions = true;
        fishBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        fishBody.interpolation = RigidbodyInterpolation.Interpolate;
        fishBody.constraints &= ~(RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ);
        fishBody.linearVelocity = Vector3.zero;
        fishBody.angularVelocity = Vector3.zero;
        fishBody.WakeUp();
    }

    private bool TryGetBoatReleasePosition(out Vector3 releasePosition)
    {
        releasePosition = default;

        Transform landingPoint = ResolveBoatLandingPoint();
        if (landingPoint == null)
        {
            return false;
        }

        float fishBottomOffset = GetFishBottomOffsetFromPivot();
        Vector3 rayOrigin = landingPoint.position + Vector3.up * Mathf.Max(0f, boatReleaseRayStartHeight);
        float rayDistance = Mathf.Max(0.1f, boatReleaseRayDistance);
        float surfaceOffset = Mathf.Max(0f, boatReleaseSurfaceOffset) + fishBottomOffset;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayDistance, boatCollisionMask, QueryTriggerInteraction.Ignore))
        {
            releasePosition = hit.point + Vector3.up * surfaceOffset;
            return true;
        }

        releasePosition = landingPoint.position + Vector3.up * (Mathf.Max(0f, boatReleaseFallbackHeight) + fishBottomOffset);
        return true;
    }

    private Transform ResolveBoatLandingPoint()
    {
        if (caughtFishBoatLandingPoint != null)
        {
            return caughtFishBoatLandingPoint;
        }

        TryAutoAssignBoatLandingPoint();
        return caughtFishBoatLandingPoint;
    }

    private void TryAutoAssignBoatLandingPoint()
    {
        if (caughtFishBoatLandingPoint != null)
        {
            return;
        }

        if (fishRaceManager == null)
        {
            fishRaceManager = FindAnyObjectByType<FishRaceManager>();
        }

        if (fishRaceManager != null && fishRaceManager.spawnCenter != null)
        {
            caughtFishBoatLandingPoint = fishRaceManager.spawnCenter;
        }
    }

    private void EnsureFishHasSolidColliderForBoatCollision()
    {
        if (caughtFish == null)
        {
            return;
        }

        Collider[] existing = caughtFish.GetComponentsInChildren<Collider>(includeInactive: false);
        for (int i = 0; i < existing.Length; i++)
        {
            Collider col = existing[i];
            if (col != null && col.enabled && !col.isTrigger)
            {
                return;
            }
        }

        Renderer[] renderers = caughtFish.GetComponentsInChildren<Renderer>(includeInactive: false);
        if (renderers == null || renderers.Length == 0)
        {
            return;
        }

        bool hasBounds = false;
        Bounds combined = new Bounds(caughtFish.transform.position, Vector3.zero);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer rendererComp = renderers[i];
            if (rendererComp == null || !rendererComp.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                combined = rendererComp.bounds;
                hasBounds = true;
            }
            else
            {
                combined.Encapsulate(rendererComp.bounds);
            }
        }

        if (!hasBounds)
        {
            return;
        }

        CapsuleCollider capsule = caughtFish.GetComponent<CapsuleCollider>();
        if (capsule == null)
        {
            capsule = caughtFish.gameObject.AddComponent<CapsuleCollider>();
        }

        Vector3 localCenter = caughtFish.transform.InverseTransformPoint(combined.center);
        Vector3 localSize = caughtFish.transform.InverseTransformVector(combined.size);
        localSize = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));

        float radius = Mathf.Max(0.02f, Mathf.Max(localSize.x, localSize.z) * 0.5f);
        float height = Mathf.Max(radius * 2f + 0.01f, localSize.y);

        capsule.direction = 1;
        capsule.center = localCenter;
        capsule.radius = radius;
        capsule.height = height;
        capsule.isTrigger = false;
        capsule.enabled = true;
    }

    private float GetFishBottomOffsetFromPivot()
    {
        if (caughtFish == null)
        {
            return 0f;
        }

        Transform fishTransform = caughtFish.transform;
        float minWorldY = float.PositiveInfinity;
        bool found = false;

        Collider[] colliders = caughtFish.GetComponentsInChildren<Collider>(includeInactive: false);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider col = colliders[i];
            if (col == null || !col.enabled)
            {
                continue;
            }

            minWorldY = Mathf.Min(minWorldY, col.bounds.min.y);
            found = true;
        }

        if (!found)
        {
            Renderer[] renderers = caughtFish.GetComponentsInChildren<Renderer>(includeInactive: false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer rendererComp = renderers[i];
                if (rendererComp == null || !rendererComp.enabled)
                {
                    continue;
                }

                minWorldY = Mathf.Min(minWorldY, rendererComp.bounds.min.y);
                found = true;
            }
        }

        if (!found)
        {
            return 0f;
        }

        return Mathf.Max(0f, fishTransform.position.y - minWorldY);
    }

    private bool ReadReleasePressed()
    {
        if (releaseCaughtFishAction.action != null && releaseCaughtFishAction.action.WasPressedThisFrame())
        {
            return true;
        }

        if (!useRightControllerAButtonFallback)
        {
            return false;
        }

        if (TryGetRightController(out XRInputDevice rightController)
            && rightController.TryGetFeatureValue(XRCommonUsages.primaryButton, out bool aPressed))
        {
            return aPressed;
        }

        return false;
    }

    private void EnableAction(InputActionProperty actionProperty)
    {
        if (actionProperty.action != null)
        {
            actionProperty.action.Enable();
        }
    }

    private void DisableAction(InputActionProperty actionProperty)
    {
        if (actionProperty.action != null)
        {
            actionProperty.action.Disable();
        }
    }

    private bool TryGetRightController(out XRInputDevice rightController)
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