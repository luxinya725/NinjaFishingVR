using UnityEngine;
using System.Collections.Generic;

public class FishRaceManager : MonoBehaviour
{
    [Header("Lake Settings")]
    public List<FishData> allAvailableFish;
    public int totalFishInLake = 30;
    public float lakeRadius = 25f; // How big the spawn area is

    // The master list of every fish in the scene
    [HideInInspector] 
    public List<FishCompetitor> allActiveFish = new List<FishCompetitor>();

    void Start()
    {
        PopulateLake();
    }

    private void PopulateLake()
    {
        for (int i = 0; i < totalFishInLake; i++)
        {
            FishData chosenData = allAvailableFish[Random.Range(0, allAvailableFish.Count)];
            
            // Pick a random spot in the lake
            Vector2 randomSpot = Random.insideUnitCircle * lakeRadius;
            Vector3 spawnPos = transform.position + new Vector3(randomSpot.x, 0, randomSpot.y);

            GameObject newFish = Instantiate(chosenData.fishPrefab, spawnPos, Quaternion.identity);
            FishCompetitor fishScript = newFish.GetComponent<FishCompetitor>();
            
            // Initialize the fish but don't start a race!
            fishScript.InitializeIdle(chosenData, this);
            allActiveFish.Add(fishScript);
        }
    }
}