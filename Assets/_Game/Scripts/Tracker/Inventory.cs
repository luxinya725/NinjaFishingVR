using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour {
    
    public static Inventory storage;

    // Container for each fish data
    [Serializable]
    public class InventoryEntry
    {
        public FishCompetitor fish;
        public int amountRaw;
        public int amountSushiIngredient;
    }

    [SerializeField] private int money;
    public GameObject fishingRod;
    public GameObject katana;

    [SerializeField] private List<InventoryEntry> entries = new();
    private Dictionary<string, InventoryEntry> lookup = new();

    private void Awake() {
        if (storage != null && storage != this) {
            Destroy(gameObject);
        } 
        storage = this;
        BuildLookUp();
    }

    void BuildLookUp()
    {
        lookup.Clear();

        foreach (var entry in entries)
        {
            if (entry.fish != null)
                lookup[entry.fish.fishName] = entry;
        }
    }

    public void AddFishRaw(FishCompetitor fish)
    {
        if (!lookup.ContainsKey(fish.fishName))
        {
            Debug.LogWarning("[Inventory] This fish hasn't been added to the lookup. Remember to add it in the inspector");
            var newEntry = new InventoryEntry { fish = fish, amountRaw = 0, amountSushiIngredient = 0};
            lookup[fish.fishName] = newEntry;
        }

        lookup[fish.fishName].amountRaw += 1;
    }

    public void AddFishSushiIngredient(FishCompetitor fish)
    {
        if (!lookup.ContainsKey(fish.fishName))
        {
            Debug.LogWarning("[Inventory] This fish hasn't been added to the lookup. Remember to add it in the inspector");
            var newEntry = new InventoryEntry { fish = fish, amountRaw = 0, amountSushiIngredient = 0};
            lookup[fish.fishName] = newEntry;
        }

        lookup[fish.fishName].amountSushiIngredient += 1;
    }

    public void RemoveFishRaw(FishCompetitor fish)
    {
        if (!lookup.ContainsKey(fish.fishName))
        {
            Debug.LogWarning("[Inventory] Trying to remove a fish that hasn't been registered in the lookup. How can you cut a fish you haven't caught?");
            return;
        } 
        else if (lookup[fish.fishName].amountRaw == 0)
        {
            Debug.LogWarning("[Inventory] Attempting to remove a fish you have zero left (yet registered).");
            return;
        }

        lookup[fish.fishName].amountRaw -= 1;
    }

    public void RemoveFishSushiIngredient(FishCompetitor fish)
    {
        if (!lookup.ContainsKey(fish.fishName))
        {
            Debug.LogWarning("[Inventory] Trying to remove a sushi ingredient that hasn't been registered in the lookup. How can you sell a fish you haven't caught nor sliced?");
            return;
        }
        else if (lookup[fish.fishName].amountSushiIngredient == 0)
        {
            Debug.LogWarning("[Inventory] Attempting to make sushi of an ingredient you have zero left of (yet registered).");
            return;
        }

        lookup[fish.fishName].amountSushiIngredient -= 1;
    }

    public int GetAmountRaw(FishCompetitor fish)
    {
        return lookup.ContainsKey(fish.fishName) ? lookup[fish.fishName].amountRaw : 0;
    }

    public int GetAmountRaw(string fishName)
    {
        if (string.IsNullOrEmpty(fishName))
        {
            return 0;
        }

        return lookup.ContainsKey(fishName) ? lookup[fishName].amountRaw : 0;
    }

    public int GetAmountSushiIngredient(FishCompetitor fish)
    {
        return lookup.ContainsKey(fish.fishName) ? lookup[fish.fishName].amountSushiIngredient : 0;
    }

    public int GetAmountSushiIngredient(string fishName)
    {
        if (string.IsNullOrEmpty(fishName))
        {
            return 0;
        }

        return lookup.ContainsKey(fishName) ? lookup[fishName].amountSushiIngredient : 0;
    }

    public bool HasFish(string fishName)
    {
        return GetAmountRaw(fishName) > 0 || GetAmountSushiIngredient(fishName) > 0;
    }

    public List<FishCompetitor> GetAvailableRawFish()
    {
        List<FishCompetitor> availableFish = new List<FishCompetitor>();

        foreach (InventoryEntry entry in lookup.Values)
        {
            if (entry.fish == null || entry.amountRaw <= 0)
            {
                continue;
            }

            for (int i = 0; i < entry.amountRaw; i++)
            {
                availableFish.Add(entry.fish);
            }
        }

        return availableFish;
    }

    public int CheckBalance()
    {
        return money;
    }

    public void UpdateBalance(int delta)
    {
        money += delta;
        return;
    }
}
