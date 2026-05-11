using UnityEngine;

/*
    Attach this to any GameObject in the scene.

    Assign:
    - SliceCounter
    - SliceMoneyCalculator
    - SliceSummaryUI

    Then press the context menu buttons in the inspector
    while in Play Mode to test the full pipeline.
*/

public class SliceSummaryTester : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SliceMoneyCalculator moneyCalculator;
    [SerializeField] private SliceSummaryUI summaryUI;

    // [Header("Fake Previous Balance")]
    // [SerializeField] private float previousBalance = 250f;

    // [Header("Test Cut Quality")]
    // [Range(0f, 2f)]
    // [SerializeField] private float testCutQuality = 0.85f;

    [ContextMenu("TEST/Generate Fake Summary")]
    public void GenerateFakeSummary()
    {
        if (SliceCounter.counter == null || summaryUI == null || moneyCalculator == null)
        {
            Debug.LogError("Missing references.");
            return;
        }

        // Reset existing data
        SliceCounter.counter.ResetCount();

        // Start counting
        SliceCounter.counter.StartCount();

        // Add fake fish data
        AddFish(HologramProjector.FishType.Angelfish, 5);
        AddFish(HologramProjector.FishType.Bass, 3);
        AddFish(HologramProjector.FishType.Shark, 8);
        // AddFish(HologramProjector.FishType.None, 5);
        // AddFish(HologramProjector.FishType.NeonTetra, 3);
        // AddFish(HologramProjector.FishType.Goldfish, 8);
        // AddFish(HologramProjector.FishType.Mermaid, 8);
        // AddFish(HologramProjector.FishType.Whale, 8);

        // Stop counting
        SliceCounter.counter.StopCount();

        // Set fake balance
        // summaryUI.SetPreviousBalance(previousBalance);

        // Refresh UI
        summaryUI.Refresh();

        Debug.Log("Generated fake summary.");
    }

    [ContextMenu("TEST/Clear Summary")]
    public void ClearSummary()
    {
        SliceCounter.counter.ResetCount();

        // summaryUI.SetPreviousBalance(previousBalance);
        summaryUI.Refresh();

        Debug.Log("Cleared summary.");
    }

    private void AddFish(HologramProjector.FishType fishType, int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            SliceCounter.counter.UpdateCount(fishType);
        }
    }
    private void Awake()
    {
        GenerateFakeSummary();
    }
}