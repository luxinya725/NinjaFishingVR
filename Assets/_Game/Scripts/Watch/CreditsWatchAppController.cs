using UnityEngine.UIElements;

internal sealed class CreditsWatchAppController : IWatchAppController
{
    private static readonly string[] CreditNames =
    {
        "Basta, Dimitra",
        "Keitum, Helena",
        "Li, Danina",
        "Lu, Xinya",
        "Summakieh, Mohamad Marwan",
        "Wittrup, Alexander",
        "Yu, Chen",
    };

    private readonly string appId;
    private readonly WatchScreenRouter router;
    private readonly VisualElement screen;

    public CreditsWatchAppController(string appId, WatchScreenRouter router, VisualElement screen)
    {
        this.appId = appId;
        this.router = router;
        this.screen = screen;
    }

    public string AppId => appId;

    public void Bind()
    {
        VisualElement creditsList = screen?.Q<VisualElement>("credits-list");
        if (creditsList == null)
        {
            return;
        }

        creditsList.Clear();
        foreach (string creditName in CreditNames)
        {
            VisualElement row = new();
            row.AddToClassList("credit-name-row");

            Label label = new(creditName);
            label.AddToClassList("credit-name-label");
            row.Add(label);

            creditsList.Add(row);
        }
    }

    public void Open()
    {
        router.ShowAppScreen(screen);
    }

    public void Close()
    {
        WatchUiUtility.SetVisible(screen, false);
    }

    public bool HandleBack()
    {
        return false;
    }

    public void Dispose()
    {
    }
}
