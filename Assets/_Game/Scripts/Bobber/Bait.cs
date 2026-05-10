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
    [Header("Caught Fish Carry & Release")]
    [SerializeField] private InputActionReference releaseCaughtFishAction;
    [SerializeField] private Transform fishReleaseParent;
    [SerializeField] private Transform hookPoint;
    [SerializeField] private AudioVariation plopVariations;
    [SerializeField] private RodLogic fishingRod;
    [SerializeField] private float launchForce = 8f;

    // [Header("Attraction")]
    // [Tooltip("How often to refresh nearby fish attraction while the bait is in water and no fish is hooked.")]
    private readonly float attractionRefreshInterval = 1f;

    // [Header("Runtime State")]
    // [Tooltip("True while a fish is currently attached to this bait or while the hook minigame is active.")]

    // Commented out because we don't need this feedback anymore
    // [Header("Hook Result Indicator")]
    // [Tooltip("How long to show the catch/escape status overlay after hook minigame completes.")]
    // [SerializeField] private float hookResultIndicatorDuration = 1.75f;

    // private InputActionProperty releaseCaughtFishAction; // Maybe keep / maybe not

    private Rigidbody body;
    private BaitRaceController raceController;
    private BaitHookMinigameController hookMinigameController;
    private FishCompetitor caughtFish;
    private float nextAttractionRefreshTime;
    private int lastHookResultState;
    // private float hookResultIndicatorUntilTime;
    private bool caughtFishAttachedToBobber;
    private bool isInWater;
    private bool hooked;

    public bool Hooked => hooked;
    public float biteRadius => raceController != null ? raceController.BiteRadius : 0f;
    public bool HookMinigameActive => hookMinigameController != null && hookMinigameController.IsActive;
    public bool FishWasCaughtInMinigame => hookMinigameController != null && hookMinigameController.FishWasCaught;
    public bool LastBobberInsideCircle => hookMinigameController != null && hookMinigameController.LastBobberInsideCircle;
    public float HookProgress => hookMinigameController != null ? hookMinigameController.HookProgress : 0f;
    public float LastFishDifficulty => hookMinigameController != null ? hookMinigameController.LastFishDifficulty : 0f;
    public float HookTargetRadius => hookMinigameController != null ? hookMinigameController.HookTargetRadius : 0f;
    public Vector3 HookCirclePosition => hookMinigameController != null ? hookMinigameController.HookCirclePosition : transform.position;
    // public bool HasRecentHookResult => lastHookResultState != 0 && Time.time <= hookResultIndicatorUntilTime;
    public bool LastHookResultWasCatch => lastHookResultState > 0;
    public bool IsInWater => isInWater;
    public bool HasCaughtFishAttached => caughtFishAttachedToBobber;

    internal FishCompetitor CurrentCaughtFish => caughtFish;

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
        InputAction action = releaseCaughtFishAction.action;
        if (action == null) { return; }
        action.performed += HandleReleaseCaughtFishInput;
        action.Enable();
    }

    private void OnDisable()
    {
        InputAction action = releaseCaughtFishAction.action;
        if (action == null) { return; }
        action.performed -= HandleReleaseCaughtFishInput;
        action.Disable();
    }

    private void Update()
    {
        raceController?.TickRace();
        RefreshAttractionIfReady();
    }

    public void UpdateFishingRod(GameObject newRod)
    {
        if (fishingRod != null)
        {
            fishingRod = newRod.GetComponent<RodLogic>();
        }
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
        // hookResultIndicatorUntilTime = Time.time + Mathf.Max(0.1f, hookResultIndicatorDuration);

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

        Vector3 toRodDir = (fishingRod.RodTipPosition - transform.position).normalized;
        Vector3 launchDirection = (Vector3.up * 0.6f + toRodDir * 0.4f).normalized;

        fishingRod.StartCaughtLaunchGrace();
        body.AddForce(launchDirection * launchForce, ForceMode.Impulse);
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
        if (!fishingRod.GrabInteractable.isSelected) return;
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
            ResetFishingState(destroyCaughtFish: true);
            return;
        }

        fishCatch.AttachToBobberPhysics(hookPoint.transform, this);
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
        OneShotAudioManager.instance.PlayVariation(plopVariations, transform.position, body.linearVelocity.magnitude);
    }

    private void OnCollisionExit(Collision other)
    {
        if (!other.collider.CompareTag("Water")) { return; }
        isInWater = false;
        HandleWaterExited();
    }
}
