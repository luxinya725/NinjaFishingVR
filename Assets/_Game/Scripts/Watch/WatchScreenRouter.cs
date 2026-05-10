using System.Collections.Generic;
using UnityEngine.UIElements;

internal sealed class WatchScreenRouter
{
    private const string DynamicScreenInstanceClass = "watch-dynamic-screen-instance";

    private readonly VisualElement screenStack;
    private readonly VisualElement homeScreen;
    private readonly VisualTreeAsset collectionFishCodexScreenAsset;
    private readonly string collectionFishCodexScreenRootName;
    private readonly Dictionary<string, VisualElement> appScreenRoots = new();

    public WatchScreenRouter(
        VisualElement screenStack,
        VisualElement homeScreen,
        VisualTreeAsset collectionFishCodexScreenAsset,
        string collectionFishCodexScreenRootName
    )
    {
        this.screenStack = screenStack;
        this.homeScreen = homeScreen;
        this.collectionFishCodexScreenAsset = collectionFishCodexScreenAsset;
        this.collectionFishCodexScreenRootName = collectionFishCodexScreenRootName;
    }

    public VisualElement CollectionDetailScreen { get; private set; }

    public void BuildScreens(IReadOnlyList<WatchHomeCarousel.WatchAppDefinition> apps)
    {
        appScreenRoots.Clear();
        CollectionDetailScreen = null;
        RemoveDynamicScreenInstances();

        if (screenStack == null || apps == null)
        {
            return;
        }

        foreach (WatchHomeCarousel.WatchAppDefinition app in apps)
        {
            if (app.ScreenAsset == null)
            {
                continue;
            }

            TemplateContainer instance = app.ScreenAsset.Instantiate();
            instance.AddToClassList(DynamicScreenInstanceClass);
            screenStack.Add(instance);
            WatchUiUtility.SetVisible(instance, false);

            VisualElement screenRoot = ResolveScreenRoot(instance, app.ScreenRootName);
            if (screenRoot == null)
            {
                continue;
            }

            screenRoot.AddToClassList("watch-screen");
            appScreenRoots[app.Id] = instance;
        }

        BuildCollectionDetailScreen();
    }

    public VisualElement GetAppScreen(string appId)
    {
        return appScreenRoots.TryGetValue(appId, out VisualElement appScreen) ? appScreen : null;
    }

    public bool ShowApp(string appId)
    {
        VisualElement appScreen = GetAppScreen(appId);
        if (appScreen == null)
        {
            return false;
        }

        ShowAppScreen(appScreen);
        return true;
    }

    public void ShowAppScreen(VisualElement appScreen)
    {
        WatchUiUtility.SetVisible(homeScreen, false);
        HideAppScreens();
        WatchUiUtility.SetVisible(appScreen, true);
    }

    public void ShowDetail(VisualElement detailScreen)
    {
        WatchUiUtility.SetVisible(homeScreen, false);
        HideAppScreens();
        WatchUiUtility.SetVisible(detailScreen, true);
    }

    public void ShowHome()
    {
        WatchUiUtility.SetVisible(homeScreen, true);
        HideAppScreens();
    }

    public void HideAppScreens()
    {
        foreach (VisualElement screenRoot in appScreenRoots.Values)
        {
            WatchUiUtility.SetVisible(screenRoot, false);
        }

        WatchUiUtility.SetVisible(CollectionDetailScreen, false);
    }

    public bool AnyAppScreenVisible()
    {
        if (WatchUiUtility.IsVisible(CollectionDetailScreen))
        {
            return true;
        }

        foreach (VisualElement screenRoot in appScreenRoots.Values)
        {
            if (WatchUiUtility.IsVisible(screenRoot))
            {
                return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        appScreenRoots.Clear();
        CollectionDetailScreen = null;
        RemoveDynamicScreenInstances();
    }

    private void BuildCollectionDetailScreen()
    {
        if (screenStack == null || collectionFishCodexScreenAsset == null)
        {
            return;
        }

        TemplateContainer instance = collectionFishCodexScreenAsset.Instantiate();
        instance.AddToClassList(DynamicScreenInstanceClass);
        screenStack.Add(instance);
        WatchUiUtility.SetVisible(instance, false);

        VisualElement screenRoot = ResolveScreenRoot(instance, collectionFishCodexScreenRootName);
        if (screenRoot == null)
        {
            return;
        }

        screenRoot.AddToClassList("watch-screen");
        CollectionDetailScreen = instance;
    }

    private void RemoveDynamicScreenInstances()
    {
        if (screenStack == null)
        {
            return;
        }

        List<VisualElement> dynamicInstances = new();
        screenStack.Query<VisualElement>(className: DynamicScreenInstanceClass).ForEach(dynamicInstances.Add);
        foreach (VisualElement dynamicInstance in dynamicInstances)
        {
            dynamicInstance.RemoveFromHierarchy();
        }
    }

    private VisualElement ResolveScreenRoot(VisualElement instance, string screenRootName)
    {
        if (!string.IsNullOrWhiteSpace(screenRootName))
        {
            VisualElement namedRoot = instance.Q<VisualElement>(screenRootName);
            if (namedRoot != null)
            {
                return namedRoot;
            }
        }

        return instance.Q<VisualElement>(className: "watch-screen");
    }
}
