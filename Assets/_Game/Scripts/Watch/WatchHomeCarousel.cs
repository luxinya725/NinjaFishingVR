using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(UIDocument))]
public class WatchHomeCarousel : MonoBehaviour
{
    private const string CollectionBookAppId = "collection-book";
    private const string EquipmentId = "equipment";
    private const string DynamicScreenInstanceClass = "watch-dynamic-screen-instance";

    private enum WatchAppKind
    {
        Generic,
        CollectionBook,
        Equipment
    }

    [Serializable]
    private class WatchAppDefinition
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string title = string.Empty;
        [SerializeField] private string subtitle = string.Empty;
        [SerializeField] private string actionText = string.Empty;
        [SerializeField] private string iconText = string.Empty;
        [SerializeField] private string iconClass = string.Empty;
        [SerializeField] private Texture2D iconTexture = null;
        [SerializeField] private Sprite iconSprite = null;
        [SerializeField] private VisualTreeAsset screenAsset = null;
        [SerializeField] private string screenRootName = string.Empty;
        [SerializeField] private WatchAppKind kind = WatchAppKind.Generic;

        public WatchAppDefinition()
        {
        }

        public WatchAppDefinition(
            string id,
            string title,
            string subtitle,
            string actionText,
            string iconText,
            string iconClass,
            VisualTreeAsset screenAsset,
            string screenRootName,
            WatchAppKind kind
        )
        {
            this.id = id;
            this.title = title;
            this.subtitle = subtitle;
            this.actionText = actionText;
            this.iconText = iconText;
            this.iconClass = iconClass;
            this.screenAsset = screenAsset;
            this.screenRootName = screenRootName;
            this.kind = kind;
        }

        public string Id => string.IsNullOrWhiteSpace(id) ? MakeIdFromTitle(Title) : id;
        public string Title => string.IsNullOrWhiteSpace(title) ? "Unnamed App" : title;
        public string Subtitle => subtitle;
        public string ActionText => string.IsNullOrWhiteSpace(actionText) ? $"Open {Title}" : actionText;
        public string IconText => iconText;
        public string IconClass => iconClass;
        public Texture2D IconTexture => iconTexture;
        public Sprite IconSprite => iconSprite;
        public VisualTreeAsset ScreenAsset => screenAsset;
        public string ScreenRootName => screenRootName;
        public WatchAppKind Kind => kind;
    }

    [Serializable]
    private class FishIconSet
    {
        [SerializeField] private string fishName = string.Empty;
        [SerializeField] private Texture2D caughtIcon = null;
        [SerializeField] private Sprite caughtSprite = null;
        [SerializeField] private Texture2D lockedIcon = null;
        [SerializeField] private Sprite lockedSprite = null;

        public string FishName => fishName;
        public Texture2D GetTexture(bool discovered) => discovered ? caughtIcon : lockedIcon;
        public Sprite GetSprite(bool discovered) => discovered ? caughtSprite : lockedSprite;
    }

    private readonly struct IconGraphic
    {
        public IconGraphic(Texture2D texture, Sprite sprite)
        {
            Texture = texture;
            Sprite = sprite;
        }

        public Texture2D Texture { get; }
        public Sprite Sprite { get; }
        public bool HasValue => Texture != null || Sprite != null;
    }

#if UNITY_EDITOR
    private static readonly Dictionary<string, (string caught, string locked)> DefaultFishIconPaths = new()
    {
        { "Bass", ("Assets/_Game/UI/UIElements/FishIcons/IconFish2 1.png", "Assets/_Game/UI/UIElements/FishIcons/BlackBass2 1.png") },
        { "Neon Tetra", ("Assets/_Game/UI/UIElements/FishIcons/iconNeonTetra 1.png", "Assets/_Game/UI/UIElements/FishIcons/BlackNeonTetra2 1.png") },
        { "Pufferfish", ("Assets/_Game/UI/UIElements/FishIcons/Iconpufferfishlastlastlastlast3 1.png", "Assets/_Game/UI/UIElements/FishIcons/Blackpufferfishlastlastlast3.png") },
        { "Shark", ("Assets/_Game/UI/UIElements/FishIcons/Iconshark2 1.png", "Assets/_Game/UI/UIElements/FishIcons/blackshark2 1.png") },
        { "Whale", ("Assets/_Game/UI/UIElements/FishIcons/IconWhale2 1.png", "Assets/_Game/UI/UIElements/FishIcons/BlackIconWhale2 1.png") },
    };
#endif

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
    private Button priceButton;
    private Equipment currentSelectedItem;

    [Header("Audio")]
    [SerializeField] private SoundDefinition watchStart;
    [SerializeField] private SoundDefinition watchClick;
    [SerializeField] private SoundDefinition watchScroll;
    [SerializeField] private SoundDefinition watchBack;
    [SerializeField] private SoundDefinition watchEnd;

    private readonly Dictionary<string, VisualElement> appScreenRoots = new();
    private readonly List<Button> appCards = new();
    private readonly List<VisualElement> dots = new();
    private Label focusedAppLabel;
    private Label actionLabel;
    private Label timeLabel;
    private Label collectionProgressLabel;
    private Label codexTitleLabel;
    private Label codexNumberLabel;
    private Label codexSubtitleLabel;
    private Label codexAverageSizeLabel;
    private Label codexBiggestSizeLabel;
    private Label codexDescriptionLabel;
    private VisualElement root;
    private VisualElement screenStack;
    private VisualElement homeScreen;
    private VisualElement appCarousel;
    private VisualElement dotContainer;
    private VisualElement collectionBookScreen;
    private VisualElement equipmentScreen;
    private VisualElement fishCodexScreen;
    private VisualElement fishGrid;
    private VisualElement codexImageSlot;
    private int focusedIndex;

    private static readonly string[] PositionClasses =
    {
        "app-card-focus",
        "app-card-left-one",
        "app-card-right-one",
        "app-card-left-two",
        "app-card-right-two",
        "app-card-hidden",
    };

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

        Unbind();
        EnsureDefaultApps();
        CacheShellReferences();
        BuildHomeCarousel();
        BuildAppScreens();
        CacheAppReferences();
        Bind();
        ResolveDataSources();

        focusedIndex = Mathf.Clamp(startFocusedIndex, 0, Mathf.Max(0, appCards.Count - 1));
        ApplyFocus();
        ShowHomeScreen();
        UpdateClock();

        OneShotAudioManager.instance.PlayClip(watchStart, transform.position);
    }

    private void OnDisable()
    {
        OneShotAudioManager.instance.PlayClip(watchEnd, transform.position);
        Unbind();
    }

    private void Update()
    {
        UpdateClock();
    }

    private void CacheShellReferences()
    {
        VisualElement documentRoot = uiDocument.rootVisualElement;
        root = documentRoot.Q<VisualElement>("watch-home-root");
        screenStack = documentRoot.Q<VisualElement>("watch-screen-stack");
        homeScreen = documentRoot.Q<VisualElement>("home-screen");
        appCarousel = documentRoot.Q<VisualElement>("app-carousel");
        dotContainer = documentRoot.Q<VisualElement>("carousel-dots");
        focusedAppLabel = documentRoot.Q<Label>("watch-focused-app-label");
        actionLabel = documentRoot.Q<Label>("watch-action-label");
        timeLabel = documentRoot.Q<Label>("watch-time-label");

        if (root != null)
        {
            root.focusable = true;
        }
    }

    private void BuildHomeCarousel()
    {
        appCards.Clear();
        dots.Clear();
        appCarousel?.Clear();
        dotContainer?.Clear();

        if (apps == null)
        {
            return;
        }

        for (int i = 0; i < apps.Count; i++)
        {
            WatchAppDefinition app = apps[i];
            Button card = BuildAppCard(app, i);
            appCards.Add(card);
            appCarousel?.Add(card);

            VisualElement dot = new()
            {
                name = $"carousel-dot-{i}"
            };
            dot.AddToClassList("carousel-dot");
            dots.Add(dot);
            dotContainer?.Add(dot);
        }
    }

    private Button BuildAppCard(WatchAppDefinition app, int appIndex)
    {
        Button card = new()
        {
            name = $"app-card-{MakeIdFromTitle(app.Id)}",
            text = string.Empty,
            tooltip = app.Title,
            userData = appIndex
        };
        card.AddToClassList("app-card");

        VisualElement icon = BuildAppIcon(app);
        card.Add(icon);

        Label title = new(app.Title);
        title.AddToClassList("app-card-title");
        card.Add(title);

        Label subtitle = new(app.Subtitle);
        subtitle.AddToClassList("app-card-subtitle");
        card.Add(subtitle);

        return card;
    }

    private VisualElement BuildAppIcon(WatchAppDefinition app)
    {
        bool hasImageIcon = app.IconTexture != null || app.IconSprite != null;
        if (hasImageIcon)
        {
            VisualElement frame = new();
            frame.AddToClassList("app-card-icon");
            AddOptionalClass(frame, app.IconClass);

            Image image = new()
            {
                scaleMode = ScaleMode.ScaleToFit
            };
            ApplyGraphic(image, app.IconTexture, app.IconSprite);
            image.AddToClassList("app-card-icon-image");
            frame.Add(image);
            return frame;
        }

        Label icon = new(string.IsNullOrWhiteSpace(app.IconText) ? MakeInitials(app.Title) : app.IconText);
        icon.AddToClassList("app-card-icon");
        AddOptionalClass(icon, app.IconClass);
        return icon;
    }

    private void BuildAppScreens()
    {
        appScreenRoots.Clear();
        collectionBookScreen = null;
        fishCodexScreen = null;
        fishGrid = null;
        RemoveDynamicScreenInstances();

        if (screenStack == null || apps == null)
        {
            return;
        }

        foreach (WatchAppDefinition app in apps)
        {
            if (app.ScreenAsset == null)
            {
                continue;
            }

            TemplateContainer instance = app.ScreenAsset.Instantiate();
            instance.AddToClassList(DynamicScreenInstanceClass);
            screenStack.Add(instance);

            VisualElement screenRoot = ResolveScreenRoot(instance, app.ScreenRootName);
            if (screenRoot == null)
            {
                continue;
            }

            screenRoot.AddToClassList("watch-screen");
            SetVisible(instance, false);
            appScreenRoots[app.Id] = instance;

            if (app.Kind == WatchAppKind.CollectionBook)
            {
                collectionBookScreen = instance;
            }

            ApplyGenericAppCopy(instance, app);
        }

        BuildCollectionDetailScreen();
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

        VisualElement screenRoot = ResolveScreenRoot(instance, collectionFishCodexScreenRootName);
        if (screenRoot == null)
        {
            return;
        }

        screenRoot.AddToClassList("watch-screen");
        fishCodexScreen = instance;
        SetVisible(fishCodexScreen, false);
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

    private void ApplyGenericAppCopy(VisualElement instance, WatchAppDefinition app)
    {
        Label title = instance.Q<Label>("watch-generic-app-title");
        if (title != null)
        {
            title.text = app.Title;
        }

        Label subtitle = instance.Q<Label>("watch-generic-app-subtitle");
        if (subtitle != null)
        {
            subtitle.text = app.Subtitle;
        }

        Label action = instance.Q<Label>("watch-generic-app-action");
        if (action != null)
        {
            action.text = app.ActionText;
        }
    }

    private void CacheAppReferences()
    {
        VisualElement documentRoot = uiDocument.rootVisualElement;
        collectionProgressLabel = documentRoot.Q<Label>("collection-book-progress-label");
        codexTitleLabel = documentRoot.Q<Label>("fish-codex-title");
        codexNumberLabel = documentRoot.Q<Label>("fish-codex-number");
        codexSubtitleLabel = documentRoot.Q<Label>("fish-codex-subtitle");
        codexAverageSizeLabel = documentRoot.Q<Label>("fish-codex-average-size");
        codexBiggestSizeLabel = documentRoot.Q<Label>("fish-codex-biggest-size");
        codexDescriptionLabel = documentRoot.Q<Label>("fish-codex-description");
        codexImageSlot = documentRoot.Q<VisualElement>("fish-codex-image-slot");

        ScrollView fishScroll = documentRoot.Q<ScrollView>("fish-icon-scroll");
        fishGrid = fishScroll?.contentContainer;
        fishGrid?.AddToClassList("fish-icon-grid");
    }

    private void Bind()
    {
        if (screenStack != null)
        {
            screenStack.RegisterCallback<ClickEvent>(HandleScreenStackClick);
        }

        for (int i = 0; i < appCards.Count; i++)
        {
            appCards[i].RegisterCallback<ClickEvent>(HandleAppCardClick);
        }

        if (root != null)
        {
            root.RegisterCallback<KeyDownEvent>(HandleKeyDown);
        }
    }

    private void Unbind()
    {
        if (screenStack != null)
        {
            screenStack.UnregisterCallback<ClickEvent>(HandleScreenStackClick);
        }

        if (root != null)
        {
            root.UnregisterCallback<KeyDownEvent>(HandleKeyDown);
        }

        for (int i = 0; i < appCards.Count; i++)
        {
            appCards[i].UnregisterCallback<ClickEvent>(HandleAppCardClick);
        }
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

        if (clickedButton.name == "fish-codex-back-button")
        {
            OneShotAudioManager.instance.PlayClip(watchBack, transform.position);
            ShowCollectionBookScreen();
            evt.StopPropagation();
            return;
        }

        if (clickedButton.name == "collection-book-back-button" ||
            clickedButton.name == "watch-app-back-button")
        {
            OneShotAudioManager.instance.PlayClip(watchBack, transform.position);
            ShowModel(null); // Delete the spinning rod if instantiated
            ShowHomeScreen();
            evt.StopPropagation();
        }
    }

    private void ResolveDataSources()
    {
        if (collectionBook == null)
        {
            collectionBook = CollectionBook.book != null
                ? CollectionBook.book
                : FindAnyObjectByType<CollectionBook>();
        }

        if (inventory == null)
        {
            inventory = Inventory.storage != null
                ? Inventory.storage
                : FindAnyObjectByType<Inventory>();
        }
    }

    private void HandleAppCardClick(ClickEvent evt)
    {
        if (evt.currentTarget is VisualElement element && element.userData is int cardIndex)
        {
            HandleCardClicked(cardIndex);
        }
    }

    private void HandleCardClicked(int cardIndex)
    {
        if (cardIndex < 0 || apps == null || cardIndex >= apps.Count)
        {
            return;
        }

        if (cardIndex != focusedIndex)
        {
            focusedIndex = cardIndex;
            ApplyFocus();
            OneShotAudioManager.instance.PlayClip(watchScroll, transform.position);
            return;
        }

        OneShotAudioManager.instance.PlayClip(watchClick, transform.position);

        WatchAppDefinition app = apps[focusedIndex];
        if (app.Kind == WatchAppKind.CollectionBook || app.Id == CollectionBookAppId)
        {
            ShowCollectionBookScreen();
            return;
        }
        if (app.Kind == WatchAppKind.Equipment || app.Id == EquipmentId)
        {
            Debug.Log("[Carousel] Showing equipment app...");
            // codexImageSlot.style.backgroundImage = new StyleBackground(renderTexture);
            ShowRotatingModelScreen();
        }

        ShowConfiguredApp(app);
    }

    private void ShowConfiguredApp(WatchAppDefinition app)
    {
        if (appScreenRoots.TryGetValue(app.Id, out VisualElement appScreen))
        {
            SetVisible(homeScreen, false);
            HideAppScreens();
            SetVisible(appScreen, true);
            return;
        }

        if (actionLabel != null)
        {
            actionLabel.text = $"{app.Title} has no screen UXML assigned.";
        }

        Debug.Log($"Watch app selected without screen UXML: {app.Id}");
    }

    private void HandleKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode == KeyCode.Escape || evt.keyCode == KeyCode.Backspace)
        {
            if (IsVisible(fishCodexScreen))
            {
                ShowCollectionBookScreen();
            }
            else if (AnyAppScreenVisible())
            {
                ShowHomeScreen();
            }

            evt.StopPropagation();
            return;
        }

        if (evt.keyCode == KeyCode.LeftArrow || evt.keyCode == KeyCode.A)
        {
            FocusPrevious();
            evt.StopPropagation();
        }
        else if (evt.keyCode == KeyCode.RightArrow || evt.keyCode == KeyCode.D)
        {
            FocusNext();
            evt.StopPropagation();
        }
        else if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.Space)
        {
            HandleCardClicked(focusedIndex);
            evt.StopPropagation();
        }
    }

    private void FocusPrevious()
    {
        focusedIndex = GetWrappedIndex(focusedIndex - 1);
        ApplyFocus();
    }

    private void FocusNext()
    {
        focusedIndex = GetWrappedIndex(focusedIndex + 1);
        ApplyFocus();
    }

    private int GetWrappedIndex(int index)
    {
        if (appCards.Count == 0)
        {
            return 0;
        }

        if (wrapNavigation)
        {
            return (index % appCards.Count + appCards.Count) % appCards.Count;
        }

        return Mathf.Clamp(index, 0, appCards.Count - 1);
    }

    private void ApplyFocus()
    {
        if (appCards.Count == 0 || apps == null || apps.Count == 0)
        {
            return;
        }

        for (int i = 0; i < appCards.Count; i++)
        {
            foreach (string className in PositionClasses)
            {
                appCards[i].RemoveFromClassList(className);
            }

            appCards[i].AddToClassList(GetPositionClass(i));
        }

        for (int i = 0; i < dots.Count; i++)
        {
            dots[i].EnableInClassList("carousel-dot-active", i == focusedIndex);
        }

        WatchAppDefinition focusedApp = apps[Mathf.Clamp(focusedIndex, 0, apps.Count - 1)];
        if (focusedAppLabel != null)
        {
            focusedAppLabel.text = focusedApp.Title;
        }

        if (actionLabel != null)
        {
            actionLabel.text = focusedApp.ActionText;
        }
    }

    private string GetPositionClass(int cardIndex)
    {
        int offset = cardIndex - focusedIndex;

        if (wrapNavigation && appCards.Count > 0)
        {
            int half = appCards.Count / 2;
            if (offset > half)
            {
                offset -= appCards.Count;
            }
            else if (offset < -half)
            {
                offset += appCards.Count;
            }
        }

        return offset switch
        {
            0 => "app-card-focus",
            -1 => "app-card-left-one",
            1 => "app-card-right-one",
            -2 => "app-card-left-two",
            2 => "app-card-right-two",
            _ => "app-card-hidden",
        };
    }

    private void ShowHomeScreen()
    {
        SetVisible(homeScreen, true);
        HideAppScreens();
        ApplyFocus();
    }

    private void ShowCollectionBookScreen()
    {
        ResolveDataSources();
        RefreshCollectionBook();
        SetVisible(homeScreen, false);
        HideAppScreens();
        SetVisible(collectionBookScreen, true);
    }

    private void ShowRotatingModelScreen()
    {
        var stackElement = root.Q<VisualElement>("button-stack");
        priceButton = root.Q<Button>("price-button");
        priceButton.style.display = DisplayStyle.None;

        priceButton.RegisterCallback<ClickEvent>(evt =>
            {
                if (Inventory.storage.CheckBalance() >= currentSelectedItem.price)
                {
                    Inventory.storage.UpdateBalance(-currentSelectedItem.price);

                    priceButton.text = "Bought!";
                    priceButton.SetEnabled(false);
                    currentSelectedItem.purchasedBefore = true;

                    if (currentSelectedItem.type == "rod")
                    {
                        Inventory.storage.fishingRod = currentSelectedItem.inGameModel;
                        EquipmentSpawner.instance.SwapRod();
                    } else if (currentSelectedItem.type == "katana")
                    {
                        Inventory.storage.katana = currentSelectedItem.inGameModel;
                        EquipmentSpawner.instance.SwapKatana();
                    } else
                    {
                        Debug.LogWarning($"[Carousel] Unknown equipment type: {currentSelectedItem.type}");
                    }
                } else
                {
                    Debug.LogWarning("[Carousel] Not enough money to purchase the item");
                }
            });
        if (stackElement != null)
        {
            // Create the buttons
            new EquipmentButtons(
                    stackElement,
                    buyableEquipment,
                    OnEquipmentSelected
                );
        }
    }

    private void OnEquipmentSelected(Equipment equipment){
        Debug.Log($"[Carousel] Selected equipment {equipment.name}");
        currentSelectedItem = equipment;

        // Find the UI element for the preview
        var previewSlot = root.Q<VisualElement>("model-preview-slot");

        // Set the background to the Render Texture
        if (previewSlot != null && renderTexture != null)
        {
            previewSlot.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(renderTexture));
        }
        // 2. Tell preview system which model to show
        ShowModel(equipment);

        // Update price display
        ShowPrice(equipment);
    }

    public void ShowModel(Equipment equipment)
    {
        if (equipment is null)
        {
            spawner.ShowModel(null, "Destroy object");
            return;
        }
        spawner.ShowModel(equipment.uiModel, equipment.type);
    }

    private void ShowPrice(Equipment equipment)
    {
        priceButton.style.display = DisplayStyle.Flex;
        priceButton.SetEnabled(false);

        if (!equipment.purchasedBefore && (Inventory.storage.CheckBalance() >= equipment.price))
        {
            priceButton.SetEnabled(true);
        }

        if (priceButton != null)
        {
            priceButton.text = !equipment.purchasedBefore ? $"Buy - ${equipment.price}" : "Bought!";
        }
    }

    private void ShowFishCodex(CollectionBook.EntrySnapshot entry)
    {
        if (collectionBook != null)
        {
            collectionBook.MarkEntryViewedInCollectionBook(entry.Name);
        }

        int entryNumber = GetEntryNumber(entry.Name);
        IconGraphic icon = GetFishIcon(entry.Name, true);

        if (codexNumberLabel != null)
        {
            codexNumberLabel.text = entryNumber > 0 ? entryNumber.ToString("000") : "---";
        }

        if (codexTitleLabel != null)
        {
            codexTitleLabel.text = entry.Name;
        }

        if (codexSubtitleLabel != null)
        {
            codexSubtitleLabel.text = "CollectionBook record";
        }

        if (codexAverageSizeLabel != null)
        {
            codexAverageSizeLabel.text = FormatFishSize(entry.SizeAverage);
        }

        if (codexBiggestSizeLabel != null)
        {
            codexBiggestSizeLabel.text = FormatFishSize(entry.BiggestCaught);
        }

        if (codexDescriptionLabel != null)
        {
            codexDescriptionLabel.text = string.IsNullOrWhiteSpace(entry.Lore)
                ? "No collection notes recorded yet."
                : entry.Lore;
        }

        if (codexImageSlot != null)
        {
            codexImageSlot.Clear();
            if (icon.HasValue)
            {
                Image image = new()
                {
                    scaleMode = ScaleMode.ScaleToFit
                };
                ApplyGraphic(image, icon.Texture, icon.Sprite);
                image.AddToClassList("dex-art-image");
                codexImageSlot.Add(image);
            }
        }

        SetVisible(homeScreen, false);
        HideAppScreens();
        SetVisible(fishCodexScreen, true);
    }

    private void HideAppScreens()
    {
        foreach (VisualElement screenRoot in appScreenRoots.Values)
        {
            SetVisible(screenRoot, false);
        }

        SetVisible(fishCodexScreen, false);
    }

    private bool AnyAppScreenVisible()
    {
        if (IsVisible(fishCodexScreen))
        {
            return true;
        }

        foreach (VisualElement screenRoot in appScreenRoots.Values)
        {
            if (IsVisible(screenRoot))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsVisible(VisualElement element)
    {
        return element != null && element.resolvedStyle.display != DisplayStyle.None;
    }

    private void SetVisible(VisualElement element, bool visible)
    {
        if (element != null)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    private void RefreshCollectionBook()
    {
        if (fishGrid == null)
        {
            return;
        }

        fishGrid.Clear();

        if (collectionBook == null)
        {
            if (collectionProgressLabel != null)
            {
                collectionProgressLabel.text = "CollectionBook missing";
            }

            return;
        }

        IReadOnlyList<CollectionBook.EntrySnapshot> entries = collectionBook.GetEntries();
        int discoveredCount = 0;

        foreach (CollectionBook.EntrySnapshot entry in entries)
        {
            bool discovered = IsFishDiscovered(entry);
            if (discovered)
            {
                discoveredCount++;
            }

            fishGrid.Add(BuildFishButton(entry, discovered));
        }

        if (collectionProgressLabel != null)
        {
            collectionProgressLabel.text = $"{discoveredCount} / {entries.Count} discovered";
        }
    }

    private Button BuildFishButton(CollectionBook.EntrySnapshot entry, bool discovered)
    {
        Button button = new()
        {
            text = string.Empty,
            tooltip = discovered ? entry.Name : "Unknown fish"
        };
        button.AddToClassList("fish-entry-button");
        button.EnableInClassList("fish-entry-locked", !discovered);
        button.EnableInClassList("fish-entry-new", discovered && entry.ShouldHighlightInCollectionBook);

        IconGraphic icon = GetFishIcon(entry.Name, discovered);
        if (icon.HasValue)
        {
            Image iconImage = new()
            {
                scaleMode = ScaleMode.ScaleToFit
            };
            ApplyGraphic(iconImage, icon.Texture, icon.Sprite);
            iconImage.AddToClassList("fish-entry-image");
            button.Add(iconImage);
        }

        Label nameLabel = new(discovered ? entry.Name : "????");
        nameLabel.AddToClassList("fish-entry-name");
        button.Add(nameLabel);

        if (discovered)
        {
            CollectionBook.EntrySnapshot selectedEntry = entry;
            button.clicked += () =>
            {
                ShowFishCodex(selectedEntry);
                RefreshCollectionBook();
            };
        }

        return button;
    }

    private bool IsFishDiscovered(CollectionBook.EntrySnapshot entry)
    {
        bool hasInventoryCount = GetRawCount(entry.Name) > 0 || GetIngredientCount(entry.Name) > 0;
        return hasInventoryCount || (allowCollectionBookFallbackToCatchLog && entry.IsCaught);
    }

    private int GetRawCount(string fishName)
    {
        return inventory != null ? inventory.GetAmountRaw(fishName) : 0;
    }

    private int GetIngredientCount(string fishName)
    {
        return inventory != null ? inventory.GetAmountSushiIngredient(fishName) : 0;
    }

    private int GetEntryNumber(string fishName)
    {
        if (collectionBook == null)
        {
            return 0;
        }

        IReadOnlyList<CollectionBook.EntrySnapshot> entries = collectionBook.GetEntries();
        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].Name, fishName, StringComparison.OrdinalIgnoreCase))
            {
                return i + 1;
            }
        }

        return 0;
    }

    private string FormatFishSize(float size)
    {
        return size > 0f ? $"{size:0.00} m" : "--";
    }

    private IconGraphic GetFishIcon(string fishName, bool discovered)
    {
        foreach (FishIconSet iconSet in fishIcons)
        {
            if (iconSet == null || !string.Equals(iconSet.FishName, fishName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Texture2D texture = iconSet.GetTexture(discovered);
            Sprite sprite = iconSet.GetSprite(discovered);
            if (texture != null || sprite != null)
            {
                return new IconGraphic(texture, sprite);
            }
        }

#if UNITY_EDITOR
        if (DefaultFishIconPaths.TryGetValue(fishName, out var paths))
        {
            string assetPath = discovered ? paths.caught : paths.locked;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            return new IconGraphic(texture, sprite);
        }
#endif

        return default;
    }

    private void ApplyGraphic(Image image, Texture2D texture, Sprite sprite)
    {
        if (image == null)
        {
            return;
        }

        if (sprite != null)
        {
            image.sprite = sprite;
            return;
        }

        image.image = texture;
    }

    private void UpdateClock()
    {
        if (timeLabel != null)
        {
            timeLabel.text = DateTime.Now.ToString("HH:mm");
        }
    }

    private void AddOptionalClass(VisualElement element, string className)
    {
        if (element != null && !string.IsNullOrWhiteSpace(className))
        {
            element.AddToClassList(className);
        }
    }

    private static string MakeInitials(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "??";
        }

        string[] words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 1)
        {
            return words[0].Length <= 2 ? words[0].ToUpperInvariant() : words[0][..2].ToUpperInvariant();
        }

        return $"{words[0][0]}{words[1][0]}".ToUpperInvariant();
    }

    private static string MakeIdFromTitle(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "app";
        }

        StringBuilder builder = new();
        foreach (char character in value.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        return builder.ToString().Trim('-');
    }

    private void EnsureDefaultApps()
    {
        if (apps == null)
        {
            apps = new List<WatchAppDefinition>();
        }

#if UNITY_EDITOR
        if (collectionFishCodexScreenAsset == null)
        {
            collectionFishCodexScreenAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/_Game/UI/UIElements/FishCodexScreen.uxml"
            );
        }

        if (apps.Count == 0)
        {
            VisualTreeAsset collectionScreen = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/_Game/UI/UIElements/CollectionBookScreen.uxml"
            );
            VisualTreeAsset genericScreen = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/_Game/UI/UIElements/WatchGenericAppScreen.uxml"
            );

            apps.Add(new WatchAppDefinition(
                CollectionBookAppId,
                "Collection Book",
                "Fish codex",
                "Open the fish codex",
                "CB",
                "app-card-icon-book",
                collectionScreen,
                "collection-book-screen",
                WatchAppKind.CollectionBook
            ));
            apps.Add(new WatchAppDefinition(
                "sushi-recipes",
                "Sushi Recipes",
                "Kitchen log",
                "Open the kitchen log",
                "SR",
                "app-card-icon-sushi",
                genericScreen,
                "watch-generic-app-screen",
                WatchAppKind.Generic
            ));
            apps.Add(new WatchAppDefinition(
                "equipment",
                "Equipment",
                "Loadout",
                "Open loadout",
                "EQ",
                "app-card-icon-equipment",
                genericScreen,
                "watch-generic-app-screen",
                WatchAppKind.Generic
            ));
            apps.Add(new WatchAppDefinition(
                "settings",
                "Settings",
                "System",
                "Open system settings",
                "ST",
                "app-card-icon-settings",
                genericScreen,
                "watch-generic-app-screen",
                WatchAppKind.Generic
            ));
            apps.Add(new WatchAppDefinition(
                "map",
                "Map",
                "Waters",
                "Open fishing waters",
                "MP",
                "app-card-icon-map",
                genericScreen,
                "watch-generic-app-screen",
                WatchAppKind.Generic
            ));
        }
#endif
    }
}
