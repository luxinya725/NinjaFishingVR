using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FishPriceEntry
{
    public HologramProjector.FishType fishType;

    public float price = 1f;

    public Texture2D icon;
}

[Serializable]
public class FishPayoutRow
{
    public HologramProjector.FishType fishType;
    public int count;
    public float unitPrice;
    public float cutQuality;
    public float lineTotal;
}

[Serializable]
public class FishPayoutSummary
{
    public List<FishPayoutRow> rows = new List<FishPayoutRow>();
    public float previousBalance;
    public float totalEarned;
    public float newBalance;
}

public class SliceMoneyCalculator : MonoBehaviour
{
    [Header("Tunable pricing")]
    [SerializeField] private List<FishPriceEntry> priceTable = new List<FishPriceEntry>();

    [Header("Multipliers")]
    [SerializeField] private float cutQuality = 1;

    public float CutQuality => cutQuality;

    public float GetPrice(HologramProjector.FishType fishType)
    {
        for (int i = 0; i < priceTable.Count; i++)
        {
            if (priceTable[i].fishType.Equals(fishType))
                return priceTable[i].price;
        }

        return 0f;
    }

    public Texture2D GetIcon(HologramProjector.FishType fishType)
    {
        for (int i = 0; i < priceTable.Count; i++)
        {
            if (priceTable[i].fishType.Equals(fishType))
                return priceTable[i].icon;
        }

        return null;
    }

    public FishPayoutSummary Compute(float previousBalance)
    {
        var summary = new FishPayoutSummary
        {
            previousBalance = previousBalance
        };
        cutQuality = Inventory.storage.katana.minigameEnhancer;
        foreach (var kvp in SliceCounter.counter.GetAllCounts())
        {
            int count = kvp.Value;
            if (count <= 0) continue;

            float unitPrice = GetPrice(kvp.Key);
            float lineTotal = count * unitPrice * cutQuality;

            summary.rows.Add(new FishPayoutRow
            {
                fishType = kvp.Key,
                count = count,
                unitPrice = unitPrice,
                cutQuality = cutQuality,
                lineTotal = lineTotal
            });

            summary.totalEarned += lineTotal;
        }

        summary.newBalance = summary.previousBalance + summary.totalEarned;
        return summary;
    }
}