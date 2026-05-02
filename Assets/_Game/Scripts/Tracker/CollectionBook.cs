using System;
using System.Collections.Generic;
using System.Drawing;
using UnityEngine;

public class CollectionBook : MonoBehaviour {

    // Container for each fish data
    [Serializable]
    private class SingleEntry {
        public string name;
        public int totalNumberReeledIn = 0;
        public int rarity;
        public float sizeAverage;
        public float? biggestCaught;
        public string lore;

        public SingleEntry() {} 

        public SingleEntry(string name, int rarity, float sizeAverage, string lore) {
            this.name = name;
            this.rarity = rarity;
            this.sizeAverage = sizeAverage;
            this.lore = lore;
        }

    }

    // Wrapper class to read the JSON file
    [Serializable]
    private class Entries {
        public List<SingleEntry> fishList;
    }
    
    public static CollectionBook book;
    [SerializeField] private Entries entries;
    private Dictionary<string, SingleEntry> lookup = new();

    private void Awake() {
        if (book != null && book != this) {
            Destroy(gameObject);
        } 
        book = this;

        // Read from a JSON file all predefined names, rarity, lore etc
        var textAsset = Resources.Load<TextAsset>("fishdata");

        if (textAsset == null) {
            Debug.LogError("Failed to load fishdata.json!");
            return;
        }

        entries = JsonUtility.FromJson<Entries>(textAsset.text);
        
        // Populate a dictionary for the data for easy lookup
        foreach (var entry in entries.fishList)
        {
            lookup[entry.name] = entry;
        }
    }

    private bool EntryRegistered(string name) {
        return lookup[name].totalNumberReeledIn != 0;
    }

    // The following method should be called by the fish class when caught
    public void UpdateEntry(string name) { // IMPLEMENT LATER FOR THE FISH, int size) {
        if (!lookup.ContainsKey(name))
        {
            Debug.LogWarning($"The fish {name} could not be found in the database. \n Check Resources/fishdata for info on registered fishes");
            return;
        }

        // Check if entry should be created for the first time
        bool registered = EntryRegistered(name);
        if (!registered) {
            Debug.Log($"First fish of type {name} caught!");
        }

        // Update the entry
        lookup[name].totalNumberReeledIn++;

        // IMPLEMENT LATER for the fish
        // if (size > entries[name].size) {
        //     entries[name].size = size;
        // }
    }

    public string GetEntry(string name)
    {
        if (!lookup.ContainsKey(name))
        {
            Debug.LogWarning($"The fish {name} could not be found in the database. \n Check Resources/fishdata for info on registered fishes");
            return "No entry";
        }

        return $"{lookup[name].name}: {lookup[name].totalNumberReeledIn}";
    }
}