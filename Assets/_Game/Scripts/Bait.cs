using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using XRCommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;
using XRInputDeviceCharacteristics = UnityEngine.XR.InputDeviceCharacteristics;
using XRInputDevices = UnityEngine.XR.InputDevices;


[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BaitRaceController))]
[RequireComponent(typeof(BaitHookMinigameController))]
[RequireComponent(typeof(BaitWaterStateController))]
[DisallowMultipleComponent]
public partial class Bait : MonoBehaviour, IBaitRaceTarget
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
    // [Tooltip("Deprecated: caught fish now stays attached while pulling and is released explicitly.")]
    // [SerializeField] private bool autoReleaseOnWaterExit = false;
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
    // [Tooltip("Deprecated toggle kept for compatibility. Successful catches now always stick to the bobber until release.")]
    // [SerializeField] private bool keepCaughtFishAttachedToBobber = true;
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

    [SerializeField]
    private XRInteractionManager interactionManager;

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
        return found ?? gameObject.AddComponent<T>();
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
}