using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class FishRaceManager : MonoBehaviour
{
    [Header("Lake Settings")]
    public List<FishData> allAvailableFish;
    [Tooltip("Optional safety cap. Set to 0 or lower for no cap.")]
    public int maxFishInLake = 100;
    public float lakeRadius = 25f; // How big the spawn area is
    [Tooltip("How often to run Bernoulli sampling for each fish type.")]
    public float spawnSampleInterval = 2f;
    [Tooltip("If true, fish can despawn using their per-type despawn probability each interval.")]
    public bool enableDespawnSampling = true;

    // The master list of every fish in the scene
    [HideInInspector] 
    public List<FishCompetitor> allActiveFish = new List<FishCompetitor>();

    void Start()
    {
        StartCoroutine(SpawnSamplingLoop());
    }

    private IEnumerator SpawnSamplingLoop()
    {
        float waitDuration = Mathf.Max(0.05f, spawnSampleInterval);

        while (true)
        {
            CleanupActiveFish();

            if (enableDespawnSampling)
            {
                RunDespawnSampling();
            }

            if (allAvailableFish != null && allAvailableFish.Count > 0)
            {
                for (int i = 0; i < allAvailableFish.Count; i++)
                {
                    if (maxFishInLake > 0 && allActiveFish.Count >= maxFishInLake)
                    {
                        break;
                    }

                    FishData fishData = allAvailableFish[i];
                    if (fishData == null || fishData.fishPrefab == null)
                    {
                        continue;
                    }

                    // spawnWeight is treated as a percentage chance (0..100) per sampling interval.
                    float spawnChance = Mathf.Clamp01(fishData.spawnWeight / 100f);
                    bool shouldSpawn = Random.value < spawnChance;

                    if (shouldSpawn)
                    {
                        SpawnFish(fishData);
                    }
                }
            }

            yield return new WaitForSeconds(waitDuration);
        }
    }

    private void RunDespawnSampling()
    {
        for (int i = allActiveFish.Count - 1; i >= 0; i--)
        {
            FishCompetitor fish = allActiveFish[i];
            if (fish == null)
            {
                allActiveFish.RemoveAt(i);
                continue;
            }

            // Keep race interactions stable by only despawning fish that are currently idle.
            if (fish.currentState != FishCompetitor.FishState.Idle || fish.myData == null)
            {
                continue;
            }

            float despawnChance = Mathf.Clamp01(fish.myData.despawnProbability / 100f);
            bool shouldDespawn = Random.value < despawnChance;

            if (shouldDespawn)
            {
                allActiveFish.RemoveAt(i);
                Destroy(fish.gameObject);
            }
        }
    }

    private void CleanupActiveFish()
    {
        allActiveFish.RemoveAll(fish => fish == null);
    }

    private void SpawnFish(FishData fishData)
    {
        Vector2 randomSpot = Random.insideUnitCircle * lakeRadius;
        Vector3 spawnPos = transform.position + new Vector3(randomSpot.x, 0, randomSpot.y);

        GameObject newFish = Instantiate(fishData.fishPrefab, spawnPos, Quaternion.identity);
        FishCompetitor fishScript = newFish.GetComponent<FishCompetitor>();

        if (fishScript == null)
        {
            Destroy(newFish);
            return;
        }

        fishScript.InitializeIdle(fishData, this);
        allActiveFish.Add(fishScript);
    }
}