using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BaitRaceController))]
[RequireComponent(typeof(BaitHookMinigameController))]
[DisallowMultipleComponent]

// [RequireComponent(typeof(AudioVariation))]
public class Bait : MonoBehaviour
{
    [Header("Runtime State")]
    [Tooltip("True while a fish is currently attached to this bait or while the hook minigame is active.")]
    [SerializeField] private bool hooked;

    [Header("Attraction")]
    [Tooltip("How often to refresh nearby fish attraction while the bait is in water and no fish is hooked.")]
    [SerializeField] private float attractionRefreshInterval = 0.75f;

    [Header("Hook Result Indicator")]
    [Tooltip("How long to show the catch/escape status overlay after hook minigame completes.")]
    [SerializeField] private float hookResultIndicatorDuration = 1.75f;

    [Header("Caught Fish Carry & Release")]
    [Tooltip("Optional explicit action for releasing a caught fish from the bobber.")]
    [SerializeField] private InputActionProperty releaseCaughtFishAction;
    [SerializeField] private Transform fishReleaseParent;
    [SerializeField] private XRInteractionManager interactionManager;
    [SerializeField] private Transform hookPoint;
    [SerializeField] private AudioVariation plopVariations;
    private Rigidbody body;

    private BaitRaceController raceController;
    private BaitHookMinigameController hookMinigameController;
    private FishCompetitor caughtFish;
    private float nextAttractionRefreshTime;
    private int lastHookResultState;
    private float hookResultIndicatorUntilTime;
    private bool caughtFishAttachedToBobber;

    public bool Hooked => hooked;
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
    public bool IsInWater => isInWater;
    public bool HasCaughtFishAttached => caughtFishAttachedToBobber;

    internal FishCompetitor CurrentCaughtFish => caughtFish;

    // Kept public because BaitHookMinigameController currently reads owner.isInWater directly.
    private bool isInWater;

    private InputAction ReleaseCaughtFishAction => releaseCaughtFishAction.action;

    private void Awake()
    {
        raceController = GetComponent<BaitRaceController>();
        hookMinigameController = GetComponent<BaitHookMinigameController>();
        body = GetComponent<Rigidbody>();

        raceController.Initialize(this);
        hookMinigameController.Initialize(this, raceController);
        ScheduleNextAttractionRefresh();
    }

    private void OnEnable()
    {
        InputAction action = ReleaseCaughtFishAction;
        if (action == null)
        {
            return;
        }

        action.performed += HandleReleaseCaughtFishInput;
        action.Enable();
    }

    private void OnDisable()
    {
        InputAction action = ReleaseCaughtFishAction;
        if (action == null)
        {
            return;
        }

        action.performed -= HandleReleaseCaughtFishInput;
        action.Disable();
    }

    private void Update()
    {
        raceController?.TickRace();
        RefreshAttractionIfReady();
    }

    public void AttractNearbyFish() { raceController?.AttractNearbyFish(); }

    public void DeclareWinner(FishCompetitor winner) { raceController?.DeclareWinner(winner); }

    internal void OnFishWonRace(FishCompetitor winner)
    {
        if (winner == null) { return; }
        if (hooked || caughtFishAttachedToBobber || caughtFish != null || HookMinigameActive)
        { return; }
        hooked = true;
        caughtFish = winner;
        caughtFishAttachedToBobber = false;
        hookMinigameController?.Begin(winner);
    }

    internal void HandleWaterEntered()
    {
        if (!hooked && !caughtFishAttachedToBobber && caughtFish == null)
        {
            AttractNearbyFish();
            ScheduleNextAttractionRefresh();
        }
        OneShotAudioManager.instance.PlayVariation(plopVariations, transform.position, body.linearVelocity.magnitude);
    }

    internal void HandleWaterExited()
    {
        if (caughtFishAttachedToBobber)
        {
            raceController?.ResetCurrentRace();
            hooked = true;
            return;
        }
        ResetFishingState(destroyCaughtFish: true);
    }

    internal void HandleHookMinigameFinished(bool fishCaught)
    {
        lastHookResultState = fishCaught ? 1 : -1;
        hookResultIndicatorUntilTime = Time.time + Mathf.Max(0.1f, hookResultIndicatorDuration);

        if (!fishCaught)
        {
            if (caughtFish != null)
            {
                caughtFish.OnEnterWater();
                raceController?.ReturnFishToActivePopulation(caughtFish);
            }

            ResetFishingState(destroyCaughtFish: false);
            return;
        }

        AttachCaughtFishToBobber();
    }

    public void ReleaseCaughtFish()
    {
        if (!caughtFishAttachedToBobber || caughtFish == null) { return; }

        FishCompetitor fishToRelease = caughtFish;
        DetachCaughtFishFromBobber();
        ResetFishingState(destroyCaughtFish: false);
        fishToRelease.OnReleased();
    }

    public void ResetFishingState(bool destroyCaughtFish = true)
    {
        raceController?.ResetCurrentRace();

        if (hookMinigameController != null && hookMinigameController.IsActive)
        {
            hookMinigameController.Cancel();
        }

        if (destroyCaughtFish)
        {
            DetachCaughtFishFromBobber();
        }

        caughtFishAttachedToBobber = false;
        caughtFish = null;
        hooked = false;
        ScheduleNextAttractionRefresh();
    }

    private void HandleReleaseCaughtFishInput(InputAction.CallbackContext context)
    {
        ReleaseCaughtFish();
    }

    private void RefreshAttractionIfReady()
    {
        if (!IsInWater || hooked || attractionRefreshInterval <= 0f) { return; }
        if (raceController == null || raceController.HasActiveRace || Time.time < nextAttractionRefreshTime) { return; }
        AttractNearbyFish();
        ScheduleNextAttractionRefresh();
    }

    private void AttachCaughtFishToBobber()
    {
        if (caughtFish == null)
        {
            ResetFishingState(destroyCaughtFish: false);
            return;
        }

        FishCatch fishCatch = caughtFish.GetComponent<FishCatch>();
        if (fishCatch == null)
        {
            Debug.LogWarning($"Caught fish '{caughtFish.name}' has no FishCatch component, so it cannot be attached to the bait.");
            ResetFishingState(destroyCaughtFish: true);
            return;
        }

        fishCatch.AttachToBobberPhysics(hookPoint.transform, interactionManager, this);
        caughtFishAttachedToBobber = true;
        hooked = true;
        raceController?.ResetCurrentRace();
    }

    private void DetachCaughtFishFromBobber()
    {
        if (caughtFish == null) { return; }

        FishCatch fishCatch = caughtFish.GetComponent<FishCatch>();
        fishCatch?.Deattach(fishReleaseParent);
    }

    private void ScheduleNextAttractionRefresh()
    {
        nextAttractionRefreshTime = Time.time + Mathf.Max(0f, attractionRefreshInterval);
    }

    private void OnCollisionEnter(Collision other)
    {
        if (!other.collider.CompareTag("Water")) { return; }
        isInWater = true;
        HandleWaterEntered();
    }

    private void OnCollisionExit(Collision other)
    {
        if (!other.collider.CompareTag("Water")) { return; }
        isInWater = false;
        HandleWaterExited();
    }
}
