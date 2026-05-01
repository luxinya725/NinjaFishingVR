using System;
using System.Collections.Generic;
using UnityEngine;

public class CollectionBook : MonoBehaviour {

    // Container for each fish data
    [Serializable]
    private class Entry {
        public string name;
        public int rarity;
        public string lore;

        public int count = 0;
        public float size = 0;

        public Entry() {} 

        public Entry(string name, int rarity, string lore) {
            this.name = name;
            this.rarity = rarity;
            this.lore = lore;
        }

    }

    // Wrapper class to read the JSON file
    [Serializable]
    private class FishDataWrapper {
        public List<Entry> fishList;
    }
    
    public static CollectionBook book;
    private Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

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

        FishDataWrapper wrapper = JsonUtility.FromJson<FishDataWrapper>(textAsset.text);
        
        // Populate a dictionary for the data for easy lookup
        foreach (var entry in wrapper.fishList)
        {
            entries[entry.name] = entry;
        }
    }

    private bool EntryRegistered(string name) {
        return entries[name].count != 0;
    }

    // The following method should be called by the fish class when caught
    public void UpdateEntry(string name) { // IMPLEMENT LATER FOR THE FISH, int size) {
        if (!entries.ContainsKey(name))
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
        entries[name].count++;

        // IMPLEMENT LATER for the fish
        // if (size > entries[name].size) {
        //     entries[name].size = size;
        // }
    }

    public string GetEntry(string name)
    {
        if (!entries.ContainsKey(name))
        {
            Debug.LogWarning($"The fish {name} could not be found in the database. \n Check Resources/fishdata for info on registered fishes");
            return "No entry";
        }

        return $"{entries[name].name}: {entries[name].count}";
    }
}