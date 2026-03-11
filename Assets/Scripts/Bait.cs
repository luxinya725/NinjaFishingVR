using UnityEngine;
using System.Collections.Generic;

public class Bait : MonoBehaviour
{
    [Header("Attraction Settings")]
    public float attractionRadius = 8f;
    public int maxFishToAttract = 3; // Only attract this many fish at once
    
    private FishRaceManager raceManager;
    private bool raceOver = false;
    private List<FishCompetitor> activeCompetitors = new List<FishCompetitor>();

    void Start()
    {
        raceManager = FindObjectOfType<FishRaceManager>();
        AttractNearbyFish();
    }

    public void AttractNearbyFish()
    {
        raceOver = false;
        activeCompetitors.Clear();

        if (raceManager == null) return;

        // Check every fish in the lake
        foreach (FishCompetitor fish in raceManager.allActiveFish)
        {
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

                    // Stop checking if we've reached our maximum allowed competitors
                    if (activeCompetitors.Count >= maxFishToAttract)
                    {
                        break; 
                    }
                }
            }
        }
    }

    public void DeclareWinner(FishCompetitor winner)
    {
        if (raceOver) return;

        raceOver = true;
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
        winner.transform.SetParent(this.transform);
        
        // Optional: Remove the winner from the lake's master list so it doesn't get counted anymore
        raceManager.allActiveFish.Remove(winner);
    }
}