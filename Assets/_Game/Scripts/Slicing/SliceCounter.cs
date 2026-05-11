using System.Collections.Generic;
using UnityEngine;

public class SliceCounter : MonoBehaviour
{
    // Singleton instance
    public static SliceCounter counter;

    private static readonly Dictionary<HologramProjector.FishType, int> fishCounts =
        new Dictionary<HologramProjector.FishType, int>();

    [SerializeField] private bool isCounting = false;

    private void Awake()
    {
        // Ensure only one instance exists
        if (counter == null)
        {
            counter = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void StartCount()
    {
        fishCounts.Clear();
        isCounting = true;
    }

    public void StopCount()
    {
        isCounting = false;
    }

    public void ResetCount()
    {
        fishCounts.Clear();
    }

    public void UpdateCount(HologramProjector.FishType fishType)
    {
        if (!isCounting) return;

        if (fishCounts.ContainsKey(fishType))
        {
            fishCounts[fishType]++;
        }
        else
        {
            fishCounts[fishType] = 1;
        }
    }

    public int GetCount(HologramProjector.FishType fishType)
    {
        return fishCounts.TryGetValue(fishType, out int count) ? count : 0;
    }

    public IReadOnlyDictionary<HologramProjector.FishType, int> GetAllCounts()
    {
        return fishCounts;
    }
}