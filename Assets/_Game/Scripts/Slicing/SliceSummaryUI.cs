using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

public class SliceSummaryUI : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private SliceMoneyCalculator moneyCalculator;
    // [SerializeField] private float previousBalance = 0f;

    private VisualElement rowsContainer;
    private Label totalEarnedLabel;
    private Label newBalanceLabel;

    private void OnEnable()
    {
        if (uiDocument == null)
        {
            Debug.LogError("no ui document found?");
        }

        var root = uiDocument.rootVisualElement;
        rowsContainer = root.Q<VisualElement>("RowsContainer");
        totalEarnedLabel = root.Q<Label>("TotalEarnedValue");
        newBalanceLabel = root.Q<Label>("NewBalanceValue");
        if (rowsContainer == null || totalEarnedLabel == null || newBalanceLabel == null)
        {
            Debug.LogError("UI null");
        }
    }

    public void Refresh()
    {
        if (rowsContainer == null || totalEarnedLabel == null || newBalanceLabel == null) return;

        float previousBalance = Inventory.storage.CheckBalance();
        FishPayoutSummary summary = moneyCalculator.Compute(previousBalance);

        rowsContainer.Clear();

        foreach (var row in summary.rows)
        {
            VisualElement rowElement = new VisualElement();
            rowElement.AddToClassList("summary-row");

            Image icon = new Image();
            icon.AddToClassList("summary-row-icon");

            icon.image = moneyCalculator.GetIcon(row.fishType);

            Label label = new Label(
                $"{row.fishType}: {row.count} × {row.unitPrice:0.00} × {row.cutQuality:0.00} = {row.lineTotal:0.00}"
            );

            label.AddToClassList("summary-row-text");

            rowElement.Add(icon);
            rowElement.Add(label);

            rowsContainer.Add(rowElement);
        }

        totalEarnedLabel.text = summary.totalEarned.ToString("0.00", CultureInfo.InvariantCulture);
        newBalanceLabel.text = summary.newBalance.ToString("0.00", CultureInfo.InvariantCulture);

        // Update balance here for some reason :))
        Inventory.storage.UpdateBalance((int)summary.totalEarned);
    }

    // public void SetPreviousBalance(float amount)
    // {
    //     previousBalance = amount;
    // }
}