using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FishRaceManager : MonoBehaviour
{
    [Header("Lake Settings")]
    public List<FishData> allAvailableFish;
    public int totalFishInLake = 30;
    public float lakeRadius = 25f; 

    [Header("Environment Settings")]
    [Tooltip("How often (in seconds) the lake checks for despawns")]
    public float environmentRefreshRate = 10f;
    [Tooltip("How long to wait between spawning each fish at startup")]
    public float initialSpawnDelay = 0.2f; 
    [Tooltip("Max fish allowed to respawn during a single environment tick")]
    public int maxSpawnsPerTick = 2; 

    [Header("Depth Constraints")]
    [Tooltip("The Y-coordinate of your water surface")]
    public float waterSurfaceY = 0f; 
    [Tooltip("Set this to your Terrain layer")]
    public LayerMask terrainLayer; 
    [Tooltip("How far above the mud the fish should stay")]
    public float bottomClearance = 0.5f; 

    [HideInInspector] public List<FishCompetitor> allActiveFish = new List<FishCompetitor>();

    private bool environmentSuspended = false;

    void Start()
    {
        // Start the gradual spawning process
        StartCoroutine(PopulateLakeGradually());
        
        // Start the continuous environment clock
        InvokeRepeating(nameof(EnvironmentTick), environmentRefreshRate, environmentRefreshRate);
    }

    private IEnumerator PopulateLakeGradually()
    {
        for (int i = 0; i < totalFishInLake; i++)
        {
            SpawnSingleFish();
            // Wait for a fraction of a second before looping again so we don't lag the game
            yield return new WaitForSeconds(initialSpawnDelay); 
        }
    }

    public void SpawnSingleFish()
    {
        if (environmentSuspended)
        {
            return;
        }

        // 1. Use the weighted sampling instead of pure random
        FishData chosenData = ChooseRandomFishByWeight();
        if (chosenData == null || chosenData.fishPrefab == null) return;

        // 2. Get safe position and spawn
        Vector3 spawnPos = GetRandomUnderwaterPosition();
        GameObject newFish = Instantiate(chosenData.fishPrefab, spawnPos, Quaternion.identity);
        
        // 3. Initialize
        FishCompetitor fishScript = newFish.GetComponent<FishCompetitor>();
        fishScript.InitializeIdle(chosenData, this);
        allActiveFish.Add(fishScript);
    }

    // --- PROBABILITY SAMPLING ---
    private FishData ChooseRandomFishByWeight()
    {
        float totalWeight = 0;
        foreach (FishData fish in allAvailableFish)
        {
            totalWeight += fish.spawnWeight;
        }

        float randomRoll = Random.Range(0, totalWeight);

        foreach (FishData fish in allAvailableFish)
        {
            randomRoll -= fish.spawnWeight;
            if (randomRoll <= 0)
            {
                return fish;
            }
        }
        
        // Fallback
        return allAvailableFish.Count > 0 ? allAvailableFish[0] : null; 
    }

    // --- DESPAWN & REPLENISH ---
    private void EnvironmentTick()
    {
        if (environmentSuspended)
        {
            return;
        }

        // Iterate backwards when removing items from a list!
        for (int i = allActiveFish.Count - 1; i >= 0; i--)
        {
            FishCompetitor fish = allActiveFish[i];

            // Only despawn fish that are just wandering around (don't despawn racing or caught fish!)
            if (fish != null && fish.currentState == FishCompetitor.FishState.Idle)
            {
                float roll = Random.Range(0f, 100f);

                if (roll <= fish.myData.despawnProbability)
                {
                    // The fish got bored and left the lake
                    allActiveFish.RemoveAt(i);
                    Destroy(fish.gameObject); 
                }
            }
        }

        // Refill the lake, but limit how many spawn at exactly the same time
        int missingFishCount = totalFishInLake - allActiveFish.Count;
        
        // Pick whichever number is smaller: the missing fish, or our speed limit
        int fishToSpawnThisTick = Mathf.Min(missingFishCount, maxSpawnsPerTick); 

        for (int i = 0; i < fishToSpawnThisTick; i++)
        {
            SpawnSingleFish();
        }
    }

    // --- DEPTH RAYCASTING ---
    public Vector3 GetRandomUnderwaterPosition()
    {
        Vector2 randomSpot = Random.insideUnitCircle * lakeRadius;
        float targetX = transform.position.x + randomSpot.x;
        float targetZ = transform.position.z + randomSpot.y;

        Vector3 rayStart = new Vector3(targetX, waterSurfaceY + 50f, targetZ);
        
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 100f, terrainLayer))
        {
            float terrainY = hit.point.y;
            float lowestPoint = terrainY + bottomClearance;
            float highestPoint = waterSurfaceY - 0.5f; 

            if (highestPoint > lowestPoint)
            {
                return new Vector3(targetX, Random.Range(lowestPoint, highestPoint), targetZ);
            }
        }

        return new Vector3(targetX, waterSurfaceY - 1f, targetZ); 
    }

    public void SetEnvironmentSuspended(bool suspended)
    {
        environmentSuspended = suspended;
    }
}