using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FishRaceManager : MonoBehaviour
{
    [Header("Lake Settings")]
    public List<FishData> allAvailableFish;
    public int totalFishInLake = 30;
    public float lakeRadius = 25f;
    [Tooltip("Optional center point for fish spawning (assign your boat transform). If left empty, this object's transform is used.")]
    public Transform spawnCenter;

    [Header("Environment Settings")]
    [Tooltip("How often (in seconds) the lake checks for despawns")]
    public float environmentRefreshRate = 10f;
    [Tooltip("How long to wait between spawning each fish at startup")]
    public float initialSpawnDelay = 0.2f;
    [Tooltip("Max fish allowed to respawn during a single environment tick")]
    public int maxSpawnsPerTick = 2;

    [Header("Depth Constraints")]

    [SerializeField] private Transform WaterPlane;
    public float WaterSurfaceY => WaterPlane.position.y;

    [Tooltip("Set this to your Terrain layer")]
    public LayerMask terrainLayer;
    [Tooltip("How far above the mud the fish should stay")]
    public float bottomClearance = 0.5f;
    [Tooltip("Maximum depth below water surface where fish can spawn. Fish are spawned between (surface - 0.25) and (surface - maxSpawnDepthFromSurface).")]
    public float maxSpawnDepthFromSurface = 2f; 

    [HideInInspector] public List<FishCompetitor> allActiveFish = new List<FishCompetitor>();

    private bool environmentSuspended = false;

    void Start()
    {
        // Start the gradual spawning process
        StartCoroutine(PopulateLakeGradually());
        
        // Start the continuous environment clock
        if (environmentRefreshRate > 0f)
        {
            InvokeRepeating(nameof(EnvironmentTick), environmentRefreshRate, environmentRefreshRate);
        }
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

        CleanupActiveFishList();
        if (allActiveFish.Count >= totalFishInLake)
        {
            return;
        }

        // 1. Use the weighted sampling instead of pure random
        FishData chosenData = ChooseRandomFishByWeight();
        if (chosenData == null || chosenData.fishPrefab == null)
        {
            return;
        }

        // 2. Get safe position and spawn
        Vector3 spawnPos = GetRandomUnderwaterPosition();
        Quaternion spawnRotation = chosenData.fishPrefab.transform.rotation;
        GameObject newFish = Instantiate(chosenData.fishPrefab, spawnPos, spawnRotation, transform);
        
        // 3. Initialize
        FishCompetitor fishScript = newFish.GetComponent<FishCompetitor>();
        if (fishScript == null)
        {
            // Debug.LogWarning($"Spawned fish prefab '{chosenData.fishPrefab.name}' is missing FishCompetitor. Destroying invalid spawn.", this);
            Destroy(newFish);
            return;
        }

        fishScript.InitializeIdle(chosenData, this);
        allActiveFish.Add(fishScript);
    }

    // --- PROBABILITY SAMPLING ---
    private FishData ChooseRandomFishByWeight()
    {
        if (allAvailableFish == null || allAvailableFish.Count == 0)
        {
            return null;
        }

        float totalWeight = 0;
        foreach (FishData fish in allAvailableFish)
        {
            if (fish == null || fish.fishPrefab == null)
            {
                continue;
            }

            totalWeight += Mathf.Max(0f, fish.spawnWeight);
        }

        if (totalWeight <= 0f)
        {
            foreach (FishData fish in allAvailableFish)
            {
                if (fish != null && fish.fishPrefab != null)
                {
                    return fish;
                }
            }

            return null;
        }

        float randomRoll = Random.Range(0, totalWeight);

        foreach (FishData fish in allAvailableFish)
        {
            if (fish == null || fish.fishPrefab == null)
            {
                continue;
            }

            randomRoll -= Mathf.Max(0f, fish.spawnWeight);
            if (randomRoll <= 0)
            {
                return fish;
            }
        }
        
        // Fallback
        foreach (FishData fish in allAvailableFish)
        {
            if (fish != null && fish.fishPrefab != null)
            {
                return fish;
            }
        }

        return null;
    }

    // --- DESPAWN & REPLENISH ---
    private void EnvironmentTick()
    {
        if (environmentSuspended)
        {
            return;
        }

        CleanupActiveFishList();

        // Iterate backwards when removing items from a list!
        for (int i = allActiveFish.Count - 1; i >= 0; i--)
        {
            FishCompetitor fish = allActiveFish[i];

            // Only despawn fish that are just wandering around (don't despawn racing or caught fish!)
            if (fish != null && fish.currentState == FishCompetitor.FishState.Idle)
            {
                float roll = Random.Range(0f, 100f);
                float despawnChance = fish.myData != null ? fish.myData.despawnProbability : 0f;

                if (roll <= despawnChance)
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
        Vector3 centerPosition = spawnCenter != null ? spawnCenter.position : transform.position;
        const int maxAttempts = 8;
        for (int i = 0; i < maxAttempts; i++)
        {
            Vector2 randomSpot = Random.insideUnitCircle * lakeRadius;
            float targetX = centerPosition.x + randomSpot.x;
            float targetZ = centerPosition.z + randomSpot.y;

            if (TryGetTerrainHeightAt(targetX, targetZ, out float terrainY))
            {
                float topPoint = WaterPlane.position.y - 0.25f;
                float deepestAllowed = WaterPlane.position.y - Mathf.Max(0.25f, maxSpawnDepthFromSurface);
                float lowestPoint = Mathf.Max(terrainY + bottomClearance, deepestAllowed);

                if (topPoint > lowestPoint)
                {
                    return new Vector3(targetX, Random.Range(lowestPoint, topPoint), targetZ);
                }

                // If there is no valid vertical range, clamp to the safe lower point.
                float clampedY = lowestPoint;
                return new Vector3(targetX, clampedY, targetZ);
            }
        }

        float fallbackX = centerPosition.x;
        float fallbackZ = centerPosition.z;
        float fallbackY = WaterPlane.position.y - 0.5f;
        if (TryGetTerrainHeightAt(fallbackX, fallbackZ, out float fallbackTerrainY))
        {
            float lowestFallback = Mathf.Max(fallbackTerrainY + bottomClearance, WaterPlane.position.y - Mathf.Max(0.25f, maxSpawnDepthFromSurface));
            fallbackY = Mathf.Max(fallbackY, lowestFallback);
        }

        return new Vector3(fallbackX, fallbackY, fallbackZ);
    }

    private void CleanupActiveFishList()
    {
        for (int i = allActiveFish.Count - 1; i >= 0; i--)
        {
            if (allActiveFish[i] == null)
            {
                allActiveFish.RemoveAt(i);
            }
        }
    }

    private bool TryGetTerrainHeightAt(float x, float z, out float terrainY)
    {
        int raycastMask = terrainLayer.value == 0 ? Physics.DefaultRaycastLayers : terrainLayer.value;
        Vector3 rayStart = new Vector3(x, WaterPlane.position.y + 200f, z);

        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 500f, raycastMask, QueryTriggerInteraction.Ignore))
        {
            terrainY = hit.point.y;
            return true;
        }

        Terrain activeTerrain = Terrain.activeTerrain;
        if (activeTerrain != null)
        {
            terrainY = activeTerrain.SampleHeight(new Vector3(x, 0f, z)) + activeTerrain.transform.position.y;
            return true;
        }

        terrainY = WaterPlane.position.y - 2f;
        return false;
    }

    public void SetEnvironmentSuspended(bool suspended)
    {
        environmentSuspended = suspended;
    }
}