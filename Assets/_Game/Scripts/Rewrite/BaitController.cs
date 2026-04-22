using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BaitState))]
[DisallowMultipleComponent]
public class BaitController : MonoBehaviour, IBaitRaceTarget
{
    [Header("References")]
    [SerializeField] private BaitState state;
    [SerializeField] private BaitWaterSensor waterSensor;

    [Header("Attraction")]
    [SerializeField] private float attractionRefreshInterval = 0.75f;
    [SerializeField] private float biteRadius = 2f;

    private float nextAttractionRefreshTime;

    public Transform BaitTransform => transform;
    public float BiteRadius => biteRadius;

    public BaitState State => state;
    public bool IsInWater => state != null && state.IsInWater;
    public bool HasFish => state != null && state.HasFish;

    private void Reset()
    {
        state = GetComponent<BaitState>();
        waterSensor = GetComponent<BaitWaterSensor>();
    }

    private void Awake()
    {
        if (state == null)
        {
            state = GetComponent<BaitState>();
        }

        if (waterSensor == null)
        {
            waterSensor = GetComponent<BaitWaterSensor>();
        }

        if (waterSensor != null)
        {
            waterSensor.Initialize(this);
        }

        nextAttractionRefreshTime = Time.time;
    }

    private void Update()
    {
        RefreshAttractionTimer();
    }

    public void DeclareWinner(FishCompetitor winner)
    {
        if (winner == null || state == null)
        {
            return;
        }

        state.BeginHookMinigame(winner);
    }

    public void NotifyFishApproachStarted()
    {
        if (state == null)
        {
            return;
        }

        state.BeginFishApproach();
    }

    public void NotifyHookMinigameSucceeded()
    {
        if (state == null)
        {
            return;
        }

        state.MarkCatchSuccess();
    }

    public void NotifyHookMinigameFailed()
    {
        if (state == null)
        {
            return;
        }

        state.MarkCatchEscape();
    }

    public void NotifyCatchReleased()
    {
        if (state == null)
        {
            return;
        }

        state.ClearFish();
        nextAttractionRefreshTime = Time.time + Mathf.Max(0f, attractionRefreshInterval);
    }

    public void NotifyEnteredWater()
    {
        if (state == null)
        {
            return;
        }

        state.SetInWater(true);
        nextAttractionRefreshTime = Time.time + attractionRefreshInterval;
    }

    public void NotifyExitedWater()
    {
        if (state == null)
        {
            return;
        }

        state.SetInWater(false);

        if (!state.IsCarryingCatch)
        {
            state.ResetCompletely();
        }
    }

    private void RefreshAttractionTimer()
    {
        if (state == null)
        {
            return;
        }

        if (!state.IsInWater)
        {
            return;
        }

        if (state.Phase != BaitPhase.InWater)
        {
            return;
        }

        if (Time.time < nextAttractionRefreshTime)
        {
            return;
        }

        // In the next pass this will call the dedicated attraction/race subsystem.
        nextAttractionRefreshTime = Time.time + attractionRefreshInterval;
    }
}