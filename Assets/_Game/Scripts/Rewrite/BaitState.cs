using UnityEngine;

[DisallowMultipleComponent]
public class BaitState : MonoBehaviour
{
    [Header("Debug")]
    [SerializeField] private BaitPhase phase = BaitPhase.Idle;
    [SerializeField] private FishCompetitor currentFish;
    [SerializeField] private BaitHookResult lastHookResult = BaitHookResult.None;
    [SerializeField] private float lastHookResultTime = -999f;
    [SerializeField] private bool isInWater;

    public BaitPhase Phase => phase;
    public FishCompetitor CurrentFish => currentFish;
    public BaitHookResult LastHookResult => lastHookResult;
    public bool IsInWater => isInWater;
    public bool HasFish => currentFish != null;
    public bool IsHookMinigameActive => phase == BaitPhase.HookMinigame;
    public bool IsCarryingCatch => phase == BaitPhase.CarryingCatch && currentFish != null;

    public void SetInWater(bool value)
    {
        isInWater = value;

        if (!value && phase == BaitPhase.InWater)
        {
            phase = BaitPhase.Idle;
        }
        else if (value && phase == BaitPhase.Idle)
        {
            phase = BaitPhase.InWater;
        }
    }

    public void BeginFishApproach()
    {
        if (!isInWater) { return; }
        phase = BaitPhase.FishApproaching;
    }

    public void BeginHookMinigame(FishCompetitor fish)
    {
        currentFish = fish;
        lastHookResult = BaitHookResult.None;
        phase = BaitPhase.HookMinigame;
    }

    public void MarkCatchSuccess()
    {
        lastHookResult = BaitHookResult.Caught;
        lastHookResultTime = Time.time;
        phase = currentFish != null ? BaitPhase.CarryingCatch : (isInWater ? BaitPhase.InWater : BaitPhase.Idle);
    }

    public void MarkCatchEscape()
    {
        currentFish = null;
        lastHookResult = BaitHookResult.Escaped;
        lastHookResultTime = Time.time;
        phase = isInWater ? BaitPhase.InWater : BaitPhase.Idle;
    }

    public void ClearFish()
    {
        currentFish = null;

        if (phase == BaitPhase.CarryingCatch || phase == BaitPhase.HookMinigame || phase == BaitPhase.FishApproaching)
        {
            phase = isInWater ? BaitPhase.InWater : BaitPhase.Idle;
        }
    }

    public void ResetCompletely()
    {
        currentFish = null;
        lastHookResult = BaitHookResult.None;
        phase = isInWater ? BaitPhase.InWater : BaitPhase.Idle;
    }

    public bool HasRecentHookResult(float duration)
    {
        if (lastHookResult == BaitHookResult.None) { return false; }
        return Time.time <= lastHookResultTime + Mathf.Max(0.01f, duration);
    }
}