using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using XRInputDevice = UnityEngine.XR.InputDevice;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BaitRaceController))]
[RequireComponent(typeof(BaitHookMinigameController))]
[DisallowMultipleComponent]
public class Bait : MonoBehaviour
{
    [Header("Runtime State")]
    [Tooltip("True while a fish is currently attached to this bait.")]
    [SerializeField] private bool hooked;

    [Header("Attraction")]
    [Tooltip("How often to refresh nearby fish attraction while bobber is floating and no fish is hooked.")]
    [SerializeField] private float attractionRefreshInterval = 0.75f;

    [Header("Hook Result Indicator")]
    [Tooltip("How long to show the catch/escape status overlay after hook minigame completes.")]
    [SerializeField] private float hookResultIndicatorDuration = 1.75f;

    [Header("Caught Fish Carry & Release")]
    [Tooltip("Optional explicit action for releasing a caught fish from the bobber.")]
    [SerializeField] private InputActionProperty releaseCaughtFishAction;
    [Tooltip("Use right controller A button (primaryButton) as fallback detach input.")]
    [SerializeField] private bool useRightControllerAButtonFallback = true;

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

    internal FishCompetitor CurrentCaughtFish => caughtFish;

    [SerializeField] private XRInteractionManager interactionManager;

    public bool isInWater;

    private void Awake()
    {
        raceController = GetComponent<BaitRaceController>();
        hookMinigameController = GetComponent<BaitHookMinigameController>();

        raceController.Initialize(this);
        hookMinigameController.Initialize(this, raceController);

        nextAttractionRefreshTime = Time.time;
    }

    private void OnEnable() { EnableAction(releaseCaughtFishAction); }
    private void OnDisable() { DisableAction(releaseCaughtFishAction); }

    private void Update()
    {
        if (raceController != null) { raceController.TickRace(); }

        if (hooked || attractionRefreshInterval <= 0f) { return; }
        if (raceController != null && raceController.HasActiveRace) { return; }
        if (Time.time < nextAttractionRefreshTime) { return; }

        AttractNearbyFish();
        nextAttractionRefreshTime = Time.time + attractionRefreshInterval;
    }

    public void AttractNearbyFish()
    {
        if (raceController == null) { return; }
        raceController.AttractNearbyFish();
    }

    public void DeclareWinner(FishCompetitor winner)
    {
        if (raceController == null) { return; }
        raceController.DeclareWinner(winner);
    }

    internal void OnFishWonRace(FishCompetitor winner)
    {
        if (winner == null) { return; }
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

            FishCatch fishCatch = caughtFish.GetComponent<FishCatch>();
            fishCatch.AttachTo(transform, interactionManager);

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
            FishCatch fishCatch = caughtFish.GetComponent<FishCatch>();
            fishCatch.AttachTo(transform, interactionManager);
            
            if (raceController != null) { raceController.ResetCurrentRace(); }
            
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
            FishCatch fishCatch = caughtFish.GetComponent<FishCatch>();
            fishCatch.Deattach(null);
        }
        else
        {
            caughtFish = null;
            hooked = false;
        }

        nextAttractionRefreshTime = Time.time + Mathf.Max(0f, attractionRefreshInterval);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Water")) { isInWater = true; }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Water")) { isInWater = false; }
    }

    private bool ReadReleasePressed()
    {
        return releaseCaughtFishAction.action.WasPressedThisFrame();
    }

    private void EnableAction(InputActionProperty actionProperty)
    {
        actionProperty.action?.Enable();
    }

    private void DisableAction(InputActionProperty actionProperty)
    {
        actionProperty.action?.Disable();
    }
}