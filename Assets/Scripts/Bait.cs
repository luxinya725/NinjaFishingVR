using UnityEngine;
using System.Collections.Generic;

public class Bait : MonoBehaviour
{
    [Header("Race Settings")]
    public int fishToSpawn = 4;
    public float spawnRadius = 5f;
    
    private FishRaceManager raceManager;
    private bool raceOver = false;
    private List<FishCompetitor> activeCompetitors = new List<FishCompetitor>();

    void Start()
    {
        // Find the manager in the scene
        raceManager = FindObjectOfType<FishRaceManager>();
        
        // In a real game, you'd call this when the bait hits the water. 
        // For testing, we start the race immediately when the bait spawns!
        StartFishing(); 
    }

    public void StartFishing()
    {
        raceOver = false;
        activeCompetitors.Clear();
        
        // Tell the manager to spawn fish around us
        if (raceManager != null)
        {
            activeCompetitors = raceManager.SpawnCompetitors(this, fishToSpawn, spawnRadius);
        }
    }

    public void DeclareWinner(FishCompetitor winner)
    {
        if (raceOver) return; // Prevents ties

        raceOver = true;
        Debug.Log($"<color=green>HOOKED! {winner.myData.fishName} won the race!</color>");

        // Clean up the losers
        foreach (FishCompetitor fish in activeCompetitors)
        {
            if (fish != winner && fish != null)
            {
                fish.OnLoseRace();
            }
        }
        
        activeCompetitors.Clear();
        
        // Parent the winning fish to the bait so it dangles from your line
        winner.transform.SetParent(this.transform);
    }
}