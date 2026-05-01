using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class BaitRaceController : MonoBehaviour
{
    [Header("Attraction Settings")]
    [SerializeField] private float attractionRadius = 8f;
    [SerializeField] private float biteRadius = 2f;
    [SerializeField] private int maxFishToAttract = 3;
    [SerializeField] private float raceTimeoutSeconds = 8f;

    private Bait owner;
    private FishRaceManager raceManager;
    private bool raceOver = false;
    private float raceStartTime = -1f;
    private readonly List<FishCompetitor> activeCompetitors = new List<FishCompetitor>();
    private readonly List<FishCompetitor> candidateBuffer = new List<FishCompetitor>();

    public float AttractionRadius => attractionRadius;
    public float BiteRadius => biteRadius;
    public bool HasActiveRace => !raceOver && activeCompetitors.Count > 0;

    public void Initialize(Bait baitOwner)
    {
        owner = baitOwner;
        EnsureRaceManager();
        raceOver = false;
        raceStartTime = -1f;
        activeCompetitors.Clear();
        candidateBuffer.Clear();
    }

    private void EnsureRaceManager()
    {
        if (raceManager == null)
        {
            raceManager = FindAnyObjectByType<FishRaceManager>();
        }
    }

    public void AttractNearbyFish()
    {
        if (owner == null)
        {
            return;
        }

        EnsureRaceManager();

        if (raceManager == null || raceOver || HasActiveRace)
        {
            return;
        }

        candidateBuffer.Clear();
        List<FishCompetitor> allFish = raceManager.allActiveFish;
        for (int i = 0; i < allFish.Count; i++)
        {
            FishCompetitor fish = allFish[i];
            if (fish == null || fish.CurrentState != FishCompetitor.FishState.Idle)
            {
                continue;
            }

            float distanceToBait = Vector3.Distance(transform.position, fish.transform.position);
            if (distanceToBait > attractionRadius)
            {
                continue;
            }

            candidateBuffer.Add(fish);
        }

        if (candidateBuffer.Count == 0)
        {
            return;
        }

        candidateBuffer.Sort((left, right) =>
        {
            float leftDistance = (left.transform.position - transform.position).sqrMagnitude;
            float rightDistance = (right.transform.position - transform.position).sqrMagnitude;
            return leftDistance.CompareTo(rightDistance);
        });

        int targetCount = Mathf.Max(1, maxFishToAttract);
        int selectedCount = Mathf.Min(targetCount, candidateBuffer.Count);
        for (int i = 0; i < selectedCount; i++)
        {
            FishCompetitor fish = candidateBuffer[i];
            activeCompetitors.Add(fish);
            fish.StartRace(owner);
        }

        raceOver = false;
        raceStartTime = Time.time;
    }

    public void DeclareWinner(FishCompetitor winner)
    {
        if (raceOver || winner == null || owner == null)
        {
            return;
        }

        raceOver = true;
        string winnerName = winner.FishName;
        // Debug.Log($"Hooked! {winnerName} won!");

        // Tell the losers to go back to wandering.
        foreach (FishCompetitor fish in activeCompetitors)
        {
            if (fish != winner && fish != null)
            {
                fish.OnLoseRace();
            }
        }

        activeCompetitors.Clear();
        raceStartTime = -1f;

        // Remove the winner from the lake's active population.
        if (raceManager != null)
        {
            raceManager.allActiveFish.Remove(winner);
        }

        // Officially catch the fish and snap it to the hook.
        // winner.OnCaught();
        // winner.transform.SetParent(owner.transform, worldPositionStays: false);
        // winner.transform.localPosition = Vector3.zero;
        // winner.transform.localRotation = Quaternion.identity;

        owner.OnFishWonRace(winner);
    }

    public void ResetCurrentRace()
    {
        raceOver = false;
        raceStartTime = -1f;

        foreach (FishCompetitor fish in activeCompetitors)
        {
            if (fish != null)
            {
                fish.OnLoseRace();
            }
        }

        activeCompetitors.Clear();
        candidateBuffer.Clear();
    }

    public void TickRace()
    {
        if (raceOver)
        {
            return;
        }

        for (int i = activeCompetitors.Count - 1; i >= 0; i--)
        {
            FishCompetitor fish = activeCompetitors[i];
            if (fish == null)
            {
                activeCompetitors.RemoveAt(i);
            }
        }

        if (activeCompetitors.Count == 0)
        {
            raceStartTime = -1f;
            return;
        }

        if (raceTimeoutSeconds > 0f && raceStartTime > 0f && Time.time - raceStartTime >= raceTimeoutSeconds)
        {
            ResetCurrentRace();
        }
    }

    public void SetEnvironmentSuspended(bool suspended)
    {
        EnsureRaceManager();
        if (raceManager == null)
        {
            return;
        }

        raceManager.SetEnvironmentSuspended(suspended);
    }

    public void DespawnAllNonHookedFish(FishCompetitor hookedFish)
    {
        EnsureRaceManager();
        if (raceManager == null)
        {
            return;
        }

        for (int i = raceManager.allActiveFish.Count - 1; i >= 0; i--)
        {
            FishCompetitor fish = raceManager.allActiveFish[i];
            if (fish == null || fish == hookedFish)
            {
                continue;
            }

            raceManager.allActiveFish.RemoveAt(i);
            Destroy(fish.gameObject);
        }
    }

    public void ReturnFishToActivePopulation(FishCompetitor fish)
    {
        EnsureRaceManager();
        if (fish == null || raceManager == null) { return; }
        if (!raceManager.allActiveFish.Contains(fish)) { raceManager.allActiveFish.Add(fish); }
    }
}
