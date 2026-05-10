using System;
using System.Collections.Generic;
using UnityEngine;

public class CollectionBook : MonoBehaviour {

    // Container for each fish data
    [Serializable]
    private class SingleEntry {
        public string name;
        public int totalNumberReeledIn = 0;
        public int rarity;
        public float sizeAverage;
        public float biggestCaught = 0;
        public string lore;
        public bool hasBeenViewedInCollectionBook = false;

        public SingleEntry() {} 

        public SingleEntry(string name, int rarity, float sizeAverage, string lore) {
            this.name = name;
            this.rarity = rarity;
            this.sizeAverage = sizeAverage;
            this.lore = lore;
        }

    }

    public readonly struct EntrySnapshot {
        public EntrySnapshot(
            string name,
            int totalNumberReeledIn,
            int rarity,
            float sizeAverage,
            float biggestCaught,
            string lore,
            bool hasBeenViewedInCollectionBook
        ) {
            Name = name;
            TotalNumberReeledIn = totalNumberReeledIn;
            Rarity = rarity;
            SizeAverage = sizeAverage;
            BiggestCaught = biggestCaught;
            Lore = lore;
            HasBeenViewedInCollectionBook = hasBeenViewedInCollectionBook;
        }

        public string Name { get; }
        public int TotalNumberReeledIn { get; }
        public int Rarity { get; }
        public float SizeAverage { get; }
        public float BiggestCaught { get; }
        public string Lore { get; }
        public bool HasBeenViewedInCollectionBook { get; }
        public bool IsCaught => TotalNumberReeledIn > 0;
        public bool ShouldHighlightInCollectionBook => IsCaught && !HasBeenViewedInCollectionBook;
    }

    // Wrapper class to read the JSON file
    [Serializable]
    private class Entries {
        public List<SingleEntry> fishList = new();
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
            entry.hasBeenViewedInCollectionBook = false;
            lookup[entry.name] = entry;
        }
    }

    private bool EntryRegistered(string name) {
        return lookup[name].totalNumberReeledIn != 0;
    }

    // The following method should be called by the fish class when caught
    public void UpdateEntry(string name, Vector3 size) { // IMPLEMENT LATER FOR THE FISH, int size) {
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

        float caughtLength = GetCaughtLength(lookup[name], size);
        if (caughtLength > lookup[name].biggestCaught) {
            lookup[name].biggestCaught = caughtLength;
        }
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

    public IReadOnlyList<EntrySnapshot> GetEntries()
    {
        List<EntrySnapshot> snapshots = new();

        if (entries?.fishList == null)
        {
            return snapshots;
        }

        foreach (var entry in entries.fishList)
        {
            snapshots.Add(CreateSnapshot(entry));
        }

        return snapshots;
    }

    public bool TryGetEntry(string name, out EntrySnapshot entry)
    {
        if (!lookup.TryGetValue(name, out var storedEntry))
        {
            entry = default;
            return false;
        }

        entry = CreateSnapshot(storedEntry);
        return true;
    }

    public bool MarkEntryViewedInCollectionBook(string name)
    {
        if (!lookup.TryGetValue(name, out var storedEntry))
        {
            Debug.LogWarning($"The fish {name} could not be found in the database. \n Check Resources/fishdata for info on registered fishes");
            return false;
        }

        if (storedEntry.hasBeenViewedInCollectionBook)
        {
            return false;
        }

        storedEntry.hasBeenViewedInCollectionBook = true;
        return true;
    }

    private EntrySnapshot CreateSnapshot(SingleEntry entry)
    {
        return new EntrySnapshot(
            entry?.name ?? string.Empty,
            entry?.totalNumberReeledIn ?? 0,
            entry?.rarity ?? 0,
            entry?.sizeAverage ?? 0f,
            entry?.biggestCaught ?? 0f,
            entry?.lore ?? string.Empty,
            entry?.hasBeenViewedInCollectionBook ?? false
        );
    }

    private static float GetCaughtLength(SingleEntry entry, Vector3 scale)
    {
        if (entry == null)
        {
            return 0f;
        }

        if (entry.sizeAverage <= 0f)
        {
            return Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
        }

        float lengthScale = scale.z > 0f ? scale.z : 1f;
        return entry.sizeAverage * lengthScale;
    }
}
