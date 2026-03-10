using UnityEngine;
using System.Collections.Generic;

public class FishRaceManager : MonoBehaviour
{
    [Header("Fish Database")]
    public List<FishData> allAvailableFish;

    // Called by the Bait
    public List<FishCompetitor> SpawnCompetitors(Bait bait, int amount, float radius)
    {
        List<FishCompetitor> spawnedFish = new List<FishCompetitor>();

        for (int i = 0; i < amount; i++)
        {
            FishData chosenFishData = ChooseRandomFishByWeight();
            if (chosenFishData == null || chosenFishData.fishPrefab == null) continue;

            // Calculate a random point exactly on the edge of the circle
            Vector2 randomCirclePoint = Random.insideUnitCircle.normalized * radius;
            Vector3 spawnPos = bait.transform.position + new Vector3(randomCirclePoint.x, 0, randomCirclePoint.y);

            // Spawn the fish
            GameObject newFishObj = Instantiate(chosenFishData.fishPrefab, spawnPos, Quaternion.identity);
            FishCompetitor competitorScript = newFishObj.GetComponent<FishCompetitor>();

            // Start the race for this specific fish
            competitorScript.StartRace(bait, chosenFishData);
            spawnedFish.Add(competitorScript);
        }

        return spawnedFish;
    }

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
        
        return allAvailableFish[0]; // Fallback
    }
}