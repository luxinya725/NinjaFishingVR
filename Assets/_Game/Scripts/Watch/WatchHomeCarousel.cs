using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public partial class WatchHomeCarousel : MonoBehaviour
{
    internal const string CollectionBookAppId = "collection-book";
    internal const string EquipmentId = "equipment";
    internal const string CreditsAppId = "credits";
    internal const string BrowserAppId = "browser";

    [Header("References")]
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private CollectionBook collectionBook;
    [SerializeField] private Inventory inventory;

    [Header("Home")]
    [SerializeField] private int startFocusedIndex;
    [SerializeField] private bool wrapNavigation = true;

    [Header("Apps")]
    [SerializeField] private List<WatchAppDefinition> apps = new();
    [SerializeField] private VisualTreeAsset collectionFishCodexScreenAsset;
    [SerializeField] private string collectionFishCodexScreenRootName = "fish-codex-screen";

    [Header("Collection Book")]
    [SerializeField] private List<FishIconSet> fishIcons = new();
    [SerializeField] private bool allowCollectionBookFallbackToCatchLog = true;

    [Header("Equipment")]
    [SerializeField] private RenderTexture renderTexture;
    [SerializeField] private ModelPreviewSpawner spawner;
    [SerializeField] private List<Equipment> buyableEquipment;

    [Header("Audio")]
    [SerializeField] private SoundDefinition watchStart;
    [SerializeField] private SoundDefinition watchClick;
    [SerializeField] private SoundDefinition watchSelect;
    [SerializeField] private SoundDefinition watchScroll;
    [SerializeField] private SoundDefinition watchBack;
    [SerializeField] private SoundDefinition watchEnd;
    [SerializeField] private SoundDefinition watchMoney;

    private readonly Dictionary<string, IWatchAppController> appControllers = new();
    private Label focusedAppLabel;
    private Label actionLabel;
    private Label moneyLabel;
    private Label timeLabel;
    private VisualElement root;
    private VisualElement screenStack;
    private VisualElement homeScreen;
    private VisualElement appCarousel;
    private VisualElement dotContainer;
    private WatchCarouselView carouselView;
    private WatchScreenRouter screenRouter;
    private EquipmentWatchAppController equipmentAppController;
    private IWatchAppController activeApp;

    private void Reset()
    {
        uiDocument = GetComponent<UIDocument>();
        collectionBook = FindAnyObjectByType<CollectionBook>();
        inventory = FindAnyObjectByType<Inventory>();
        EnsureDefaultApps();
    }

    private void OnValidate()
    {
        if (uiDocument == null)
        {
            uiDocument = GetComponent<UIDocument>();
        }

        startFocusedIndex = Mathf.Max(0, startFocusedIndex);
        EnsureDefaultApps();
    }

    private void OnEnable()
    {
        if (uiDocument == null)
        {
            uiDocument = GetComponent<UIDocument>();
        }

        DisposeRuntimeControllers();
        EnsureDefaultApps();
        CacheShellReferences();
        BuildRuntimeControllers();
        BindShellCallbacks();
        ResolveDataSources();

        carouselView?.SetFocusedIndex(startFocusedIndex);
        ShowHomeScreen();
        UpdateStatusBar();
        PlayClip(watchStart);
    }

    private void OnDisable()
    {
        PlayClip(watchEnd);
        DisposeRuntimeControllers();
    }

    private void Update()
    {
        UpdateStatusBar();
    }

    private void CacheShellReferences()
    {
        VisualElement documentRoot = uiDocument.rootVisualElement;
        root = documentRoot.Q<VisualElement>("watch-home-root");
        screenStack = documentRoot.Q<VisualElement>("watch-screen-stack");
        homeScreen = documentRoot.Q<VisualElement>("home-screen");
        appCarousel = documentRoot.Q<VisualElement>("app-carousel");
        dotContainer = documentRoot.Q<VisualElement>("carousel-dots")
            ?? documentRoot.Q<VisualElement>(className: "carousel-dots");
        focusedAppLabel = documentRoot.Q<Label>("watch-focused-app-label");
        actionLabel = documentRoot.Q<Label>("watch-action-label");
        moneyLabel = documentRoot.Q<Label>("watch-money-label");
        timeLabel = documentRoot.Q<Label>("watch-time-label");

        if (root != null)
        {
            root.focusable = true;
        }
    }

    private void BuildRuntimeControllers()
    {
        carouselView = new WatchCarouselView(
            apps,
            appCarousel,
            dotContainer,
            focusedAppLabel,
            actionLabel,
            wrapNavigation
        );
        carouselView.CardClicked += HandleAppCardClicked;

        screenRouter = new WatchScreenRouter(
            screenStack,
            homeScreen,
            collectionFishCodexScreenAsset,
            collectionFishCodexScreenRootName
        );
        screenRouter.BuildScreens(apps);

        BuildAppControllers();
    }

    private void BuildAppControllers()
    {
        appControllers.Clear();
        equipmentAppController = null;

        if (apps == null || screenRouter == null)
        {
            return;
        }

        foreach (WatchAppDefinition app in apps)
        {
            VisualElement appScreen = screenRouter.GetAppScreen(app.Id);
            if (appScreen == null)
            {
                continue;
            }

            IWatchAppController controller = CreateAppController(app, appScreen);
            controller.Bind();
            appControllers[app.Id] = controller;
        }
    }

    private IWatchAppController CreateAppController(WatchAppDefinition app, VisualElement appScreen)
    {
        if (app.Kind == WatchAppKind.CollectionBook || app.Id == CollectionBookAppId)
        {
            return new CollectionBookWatchAppController(
                app.Id,
                screenRouter,
                appScreen,
                screenRouter.CollectionDetailScreen,
                ResolveCollectionBook,
                ResolveInventory,
                fishIcons,
                allowCollectionBookFallbackToCatchLog,
                PlaySelectSound
            );
        }

        if (app.Kind == WatchAppKind.Equipment || app.Id == EquipmentId)
        {
            equipmentAppController = new EquipmentWatchAppController(
                app.Id,
                screenRouter,
                appScreen,
                ResolveInventory,
                renderTexture,
                spawner,
                buyableEquipment,
                PlayMoneySound,
                PlaySelectSound
            );
            return equipmentAppController;
        }

        if (app.Kind == WatchAppKind.Credits || app.Id == CreditsAppId)
        {
            return new CreditsWatchAppController(app.Id, screenRouter, appScreen);
        }

        if (app.Kind == WatchAppKind.Browser || app.Id == BrowserAppId)
        {
            return new BrowserWatchAppController(app.Id, screenRouter, appScreen, PlaySelectSound);
        }

        return new GenericWatchAppController(app, screenRouter, appScreen);
    }

    private void BindShellCallbacks()
    {
        if (screenStack != null)
        {
            screenStack.RegisterCallback<ClickEvent>(HandleScreenStackClick);
        }

        if (root != null)
        {
            root.RegisterCallback<KeyDownEvent>(HandleKeyDown);
        }
    }

    private void UnbindShellCallbacks()
    {
        if (screenStack != null)
        {
            screenStack.UnregisterCallback<ClickEvent>(HandleScreenStackClick);
        }

        if (root != null)
        {
            root.UnregisterCallback<KeyDownEvent>(HandleKeyDown);
        }

        if (carouselView != null)
        {
            carouselView.CardClicked -= HandleAppCardClicked;
        }
    }

    private void DisposeRuntimeControllers()
    {
        activeApp?.Close();
        activeApp = null;

        UnbindShellCallbacks();

        foreach (IWatchAppController controller in appControllers.Values)
        {
            controller.Dispose();
        }

        appControllers.Clear();
        equipmentAppController = null;

        carouselView?.Dispose();
        carouselView = null;

        screenRouter?.Dispose();
        screenRouter = null;
    }

    private void HandleScreenStackClick(ClickEvent evt)
    {
        Button clickedButton = evt.target as Button;
        if (clickedButton == null && evt.target is VisualElement targetElement)
        {
            clickedButton = targetElement.GetFirstAncestorOfType<Button>();
        }

        if (clickedButton == null)
        {
            return;
        }

        if (clickedButton.name == "fish-codex-back-button" ||
            clickedButton.name == "collection-book-back-button" ||
            clickedButton.name == "watch-app-back-button")
        {
            HandleBack();
            evt.StopPropagation();
        }
    }

    private void HandleAppCardClicked(int cardIndex)
    {
        if (carouselView == null)
        {
            return;
        }

        if (!carouselView.SelectCard(cardIndex))
        {
            PlayClip(watchScroll);
            return;
        }

        OpenFocusedApp();
    }

    private void HandleKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode == KeyCode.Escape || evt.keyCode == KeyCode.Backspace)
        {
            HandleBack();
            evt.StopPropagation();
            return;
        }

        if (evt.keyCode == KeyCode.LeftArrow || evt.keyCode == KeyCode.A)
        {
            carouselView?.FocusPrevious();
            evt.StopPropagation();
        }
        else if (evt.keyCode == KeyCode.RightArrow || evt.keyCode == KeyCode.D)
        {
            carouselView?.FocusNext();
            evt.StopPropagation();
        }
        else if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.Space)
        {
            OpenFocusedApp();
            evt.StopPropagation();
        }
    }

    private void OpenFocusedApp()
    {
        WatchAppDefinition app = carouselView?.FocusedApp;
        if (app == null)
        {
            return;
        }

        PlayClip(watchClick);

        if (!appControllers.TryGetValue(app.Id, out IWatchAppController controller))
        {
            if (actionLabel != null)
            {
                actionLabel.text = $"{app.Title} has no screen UXML assigned.";
            }

            Debug.Log($"Watch app selected without screen UXML: {app.Id}");
            return;
        }

        activeApp?.Close();
        activeApp = controller;
        activeApp.Open();
    }

    private void HandleBack()
    {
        if (activeApp == null && screenRouter?.AnyAppScreenVisible() != true)
        {
            return;
        }

        if (activeApp != null && activeApp.HandleBack())
        {
            PlayClip(watchBack);
            return;
        }

        PlayClip(watchBack);
        ShowHomeScreen();
    }

    private void ShowHomeScreen()
    {
        activeApp?.Close();
        activeApp = null;
        screenRouter?.ShowHome();
        carouselView?.ApplyFocus();
    }

    public void ShowModel(Equipment equipment)
    {
        if (equipmentAppController != null)
        {
            equipmentAppController.ShowModel(equipment);
            return;
        }

        if (spawner != null)
        {
            spawner.ShowModel(equipment?.uiModel, equipment?.type ?? string.Empty);
        }
    }

    private CollectionBook ResolveCollectionBook()
    {
        if (collectionBook == null)
        {
            collectionBook = CollectionBook.book != null
                ? CollectionBook.book
                : FindAnyObjectByType<CollectionBook>();
        }

        return collectionBook;
    }

    private Inventory ResolveInventory()
    {
        if (inventory == null)
        {
            inventory = Inventory.storage != null
                ? Inventory.storage
                : FindAnyObjectByType<Inventory>();
        }

        return inventory;
    }

    private void ResolveDataSources()
    {
        ResolveCollectionBook();
        ResolveInventory();
    }

    private void UpdateStatusBar()
    {
        UpdateMoney();
        UpdateClock();
    }

    private void UpdateMoney()
    {
        if (moneyLabel == null)
        {
            return;
        }

        Inventory currentInventory = ResolveInventory();
        moneyLabel.text = currentInventory != null ? FormatMoney(currentInventory.CheckBalance()) : "$0";
    }

    private void UpdateClock()
    {
        if (timeLabel != null)
        {
            timeLabel.text = DateTime.Now.ToString("HH:mm");
        }
    }

    private static string FormatMoney(int amount)
    {
        return $"${amount:N0}";
    }

    private void PlayClip(SoundDefinition sound)
    {
        if (sound?.clip != null && OneShotAudioManager.instance != null)
        {
            OneShotAudioManager.instance.PlayClip(sound, transform.position);
        }
    }

    private void PlayMoneySound()
    {
        PlayClip(watchMoney);
    }

    private void PlaySelectSound()
    {
        PlayClip(watchSelect);
    }

}
