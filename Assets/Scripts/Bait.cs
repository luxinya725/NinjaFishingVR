using UnityEngine;
using System.Collections.Generic;

public class Bait : MonoBehaviour
{
    [Header("Attraction Settings")]
    public float attractionRadius = 8f;
    public int maxFishToAttract = 3; // Only attract this many fish at once
    public float attractionCheckInterval = 0.25f;
    
    private FishRaceManager raceManager;
    private bool raceOver = false;
    private List<FishCompetitor> activeCompetitors = new List<FishCompetitor>();
    private FishCompetitor hookedFish;
    private float nextAttractionCheckTime;

    void Start()
    {
        TryFindRaceManager();
        nextAttractionCheckTime = Time.time;
    }

    void Update()
    {
        if (raceOver || hookedFish != null)
        {
            return;
        }

        if (Time.time < nextAttractionCheckTime)
        {
            return;
        }

        nextAttractionCheckTime = Time.time + attractionCheckInterval;
        AttractNearbyFish();
    }

    public void AttractNearbyFish()
    {
        if (raceOver || hookedFish != null)
        {
            return;
        }

        if (!TryFindRaceManager())
        {
            return;
        }

        activeCompetitors.RemoveAll(fish => fish == null || !fish.IsTargeting(this));

        // Check every fish in the lake
        foreach (FishCompetitor fish in raceManager.allActiveFish)
        {
            if (fish == null || activeCompetitors.Count >= maxFishToAttract)
            {
                continue;
            }

            if (activeCompetitors.Contains(fish))
            {
                continue;
            }

            // Make sure the fish isn't already racing for another bait
            if (fish.currentState == FishCompetitor.FishState.Idle) 
            {
                // Calculate how far away the fish is
                float distanceToBait = Vector3.Distance(transform.position, fish.transform.position);

                // If it's inside our radius, add it to the race!
                if (distanceToBait <= attractionRadius)
                {
                    activeCompetitors.Add(fish);
                    fish.StartRace(this);
                }
            }
        }
    }

    public void DeclareWinner(FishCompetitor winner)
    {
        if (raceOver || winner == null) return;

        raceOver = true;
        hookedFish = winner;
        Debug.Log($"Hooked! {winner.myData.fishName} won!");

        // Tell the losers to go back to wandering
        foreach (FishCompetitor fish in activeCompetitors)
        {
            if (fish != winner && fish != null)
            {
                fish.OnLoseRace();
            }
        }
        
        activeCompetitors.Clear();
        winner.transform.SetParent(this.transform, true);
        
        // Optional: Remove the winner from the lake's master list so it doesn't get counted anymore
        if (raceManager != null)
        {
            raceManager.allActiveFish.Remove(winner);
        }
    }

    void OnDisable()
    {
        ReleaseActiveCompetitors();
    }

    void OnDestroy()
    {
        ReleaseActiveCompetitors();
    }

    private bool TryFindRaceManager()
    {
        if (raceManager == null)
        {
            raceManager = FindObjectOfType<FishRaceManager>();
        }

        return raceManager != null;
    }

    private void ReleaseActiveCompetitors()
    {
        if (raceOver || hookedFish != null)
        {
            return;
        }

        foreach (FishCompetitor fish in activeCompetitors)
        {
            if (fish != null && fish.IsTargeting(this))
            {
                fish.OnLoseRace();
            }
        }

        activeCompetitors.Clear();
    }
}