using UnityEngine.UIElements;

internal sealed class GenericWatchAppController : IWatchAppController
{
    private readonly WatchHomeCarousel.WatchAppDefinition app;
    private readonly WatchScreenRouter router;
    private readonly VisualElement screen;

    public GenericWatchAppController(
        WatchHomeCarousel.WatchAppDefinition app,
        WatchScreenRouter router,
        VisualElement screen
    )
    {
        this.app = app;
        this.router = router;
        this.screen = screen;
    }

    public string AppId => app.Id;

    public void Bind()
    {
        Label title = screen?.Q<Label>("watch-generic-app-title");
        if (title != null)
        {
            title.text = app.Title;
        }

        Label subtitle = screen?.Q<Label>("watch-generic-app-subtitle");
        if (subtitle != null)
        {
            subtitle.text = app.Subtitle;
        }

        Label action = screen?.Q<Label>("watch-generic-app-action");
        if (action != null)
        {
            action.text = app.ActionText;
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
