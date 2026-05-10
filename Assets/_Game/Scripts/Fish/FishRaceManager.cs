using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FishRaceManager : MonoBehaviour
{
    [Header("Lake Settings")]
    [SerializeField] private List<FishCompetitor> fishPrefabs;
    [SerializeField] private int totalFishInLake = 30;
    [SerializeField] private float lakeRadius = 25f;
    [Tooltip("Optional center point for fish spawning (assign your boat transform). If left empty, this object's transform is used.")]
    [SerializeField] private Transform spawnCenter;

    [Header("Environment Settings")]
    [Tooltip("How often (in seconds) the lake checks for despawns")]
    public float environmentRefreshRate = 10f;
    [Tooltip("How long to wait between spawning each fish at startup")]
    public float initialSpawnDelay = 0.2f;
    [Tooltip("Max fish allowed to respawn during a single environment tick")]
    public int maxSpawnsPerTick = 2;
    [SerializeField] private int minFishInLake = 15;
    [Tooltip("Maximum idle fish that can despawn during one environment tick.")]
    [SerializeField] private int maxDespawnsPerTick = 1;
    [Tooltip("If true, the lake only despawns idle fish when there are more than the minimum idle fish available.")]
    // [SerializeField] private bool protectMinimumPopulation = true;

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
        if (environmentSuspended) return;
        CleanupActiveFishList();
        if (allActiveFish.Count >= totalFishInLake) return;

        FishCompetitor chosenFish = ChooseRandomFishByWeight();
        if (chosenFish == null) return;

        FishCompetitor newFish = Instantiate
        (
            chosenFish,
            GetRandomUnderwaterPosition(),
            chosenFish.transform.rotation,
            transform
        );
        EnsureFishAnimatorsAreRunning(newFish);
        newFish.InitializeIdle(this);
        allActiveFish.Add(newFish);
    }

    private static void EnsureFishAnimatorsAreRunning(FishCompetitor fish)
    {
        if (fish == null) return;

        foreach (Animator animator in fish.GetComponentsInChildren<Animator>(true))
        {
            if (animator.runtimeAnimatorController == null) continue;

            animator.enabled = true;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);
        }
    }

    // --- PROBABILITY SAMPLING ---
    private FishCompetitor ChooseRandomFishByWeight()
    {
        if (fishPrefabs == null || fishPrefabs.Count == 0) { return null; }

        float totalWeight = 0f;
        foreach (FishCompetitor fish in fishPrefabs)
        {
            if (fish == null || fish.SpawnWeight <= 0f) continue;
            totalWeight += fish.SpawnWeight;
        }

        if (totalWeight <= 0f)
        {
            foreach (FishCompetitor fish in fishPrefabs)
            {
                if (fish != null) { return fish; }
            }

            return null;
        }

        float randomRoll = Random.Range(0f, totalWeight);

        foreach (FishCompetitor fish in fishPrefabs)
        {
            if (fish == null || fish.SpawnWeight <= 0f) continue;

            randomRoll -= fish.SpawnWeight;
            if (randomRoll <= 0) { return fish; }
        }

        return null;
    }

    // --- DESPAWN & REPLENISH ---
    private void EnvironmentTick()
    {
        if (environmentSuspended) { return; }

        CleanupActiveFishList();

        // Iterate backwards when removing items from a list!
        int availableDespawns = maxDespawnsPerTick;
        for (int i = allActiveFish.Count - 1; i >= 0; i--)
        {
            FishCompetitor fish = allActiveFish[i];

            if (allActiveFish.Count <= minFishInLake) { break; }

            // Only despawn fish that are just wandering around (don't despawn racing or caught fish!)
            if (fish != null && fish.CurrentState == FishCompetitor.FishState.Idle)
            {
                float roll = Random.Range(0f, 100f);
                float despawnChance = fish.DespawnProbability;

                if (roll <= despawnChance)
                {
                    // The fish got bored and left the lake
                    allActiveFish.RemoveAt(i);
                    Destroy(fish.gameObject);
                    if (--availableDespawns <= 0) break;
                }
            }
        }

        // Refill the lake, but limit how many spawn at exactly the same time
        int missingFishCount = totalFishInLake - allActiveFish.Count;
        
        // Pick whichever number is smaller: the missing fish, or our speed limit
        int fishToSpawnThisTick = Mathf.Min(missingFishCount, maxSpawnsPerTick); 

        for (int i = 0; i < fishToSpawnThisTick; i++) { SpawnSingleFish(); }
    }

    // --- DEPTH RAYCASTING ---
    public Vector3 GetRandomUnderwaterPosition()
    {
        Vector3 centerPosition = spawnCenter != null ? spawnCenter.position : transform.position;

        const int maxAttempts = 24;

        float surfaceY = WaterSurfaceY;
        float topPoint = surfaceY - 0.25f;
        float deepestAllowed = surfaceY - Mathf.Max(0.25f, maxSpawnDepthFromSurface);

        for (int i = 0; i < maxAttempts; i++)
        {
            Vector2 randomSpot = Random.insideUnitCircle * lakeRadius;

            float targetX = centerPosition.x + randomSpot.x;
            float targetZ = centerPosition.z + randomSpot.y;

            if (!TryGetTerrainHeightAt(targetX, targetZ, out float terrainY))
            {
                continue;
            }

            float bottomPoint = terrainY + bottomClearance;
            float lowestPoint = Mathf.Max(bottomPoint, deepestAllowed);

            // This spot has no usable water column.
            if (lowestPoint >= topPoint)
            {
                continue;
            }

            float targetY = Random.Range(lowestPoint, topPoint);
            return new Vector3(targetX, targetY, targetZ);
        }

        return GetFallbackUnderwaterPosition(centerPosition);
    }

    private Vector3 GetFallbackUnderwaterPosition(Vector3 centerPosition)
    {
        float surfaceY = WaterSurfaceY;
        float topPoint = surfaceY - 0.25f;
        float deepestAllowed = surfaceY - Mathf.Max(0.25f, maxSpawnDepthFromSurface);

        float x = centerPosition.x;
        float z = centerPosition.z;

        if (TryGetTerrainHeightAt(x, z, out float terrainY))
        {
            float bottomPoint = terrainY + bottomClearance;
            float lowestPoint = Mathf.Max(bottomPoint, deepestAllowed);

            if (lowestPoint < topPoint)
            {
                return new Vector3(x, Mathf.Lerp(lowestPoint, topPoint, 0.5f), z);
            }
        }

        return new Vector3(x, surfaceY - 0.5f, z);
    }

    private void CleanupActiveFishList()
    {
        for (int i = allActiveFish.Count - 1; i >= 0; i--)
        {
            if (allActiveFish[i] == null) { allActiveFish.RemoveAt(i); }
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

    public void TryRemoveFish(FishCompetitor fish)
    {
        if (fish != null && allActiveFish.Contains(fish))
        {
            allActiveFish.Remove(fish);
        }
    }
}
