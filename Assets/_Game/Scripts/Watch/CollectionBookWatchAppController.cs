using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

#if UNITY_EDITOR
using UnityEditor;
#endif

internal sealed class CollectionBookWatchAppController : IWatchAppController
{
    private readonly string appId;
    private readonly WatchScreenRouter router;
    private readonly VisualElement screen;
    private readonly VisualElement detailScreen;
    private readonly Func<CollectionBook> collectionBookProvider;
    private readonly Func<Inventory> inventoryProvider;
    private readonly IReadOnlyList<WatchHomeCarousel.FishIconSet> fishIcons;
    private readonly bool allowFallbackToCatchLog;

    private readonly Action playSelectSound;

    private CollectionBook collectionBook;
    private Inventory inventory;
    private Label collectionProgressLabel;
    private Label codexTitleLabel;
    private Label codexNumberLabel;
    private Label codexSubtitleLabel;
    private Label codexAverageSizeLabel;
    private Label codexBiggestSizeLabel;
    private Label codexDescriptionLabel;
    private VisualElement fishGrid;
    private VisualElement codexImageSlot;

    public CollectionBookWatchAppController(
        string appId,
        WatchScreenRouter router,
        VisualElement screen,
        VisualElement detailScreen,
        Func<CollectionBook> collectionBookProvider,
        Func<Inventory> inventoryProvider,
        IReadOnlyList<WatchHomeCarousel.FishIconSet> fishIcons,
        bool allowFallbackToCatchLog,
        Action playSelectSound
    )
    {
        this.appId = appId;
        this.router = router;
        this.screen = screen;
        this.detailScreen = detailScreen;
        this.collectionBookProvider = collectionBookProvider;
        this.inventoryProvider = inventoryProvider;
        this.fishIcons = fishIcons;
        this.allowFallbackToCatchLog = allowFallbackToCatchLog;
        this.playSelectSound = playSelectSound;
    }

    public string AppId => appId;

    public void Bind()
    {
        collectionProgressLabel = screen?.Q<Label>("collection-book-progress-label");

        ScrollView fishScroll = screen?.Q<ScrollView>("fish-icon-scroll");
        fishGrid = fishScroll?.contentContainer;
        fishGrid?.AddToClassList("fish-icon-grid");

        codexTitleLabel = detailScreen?.Q<Label>("fish-codex-title");
        codexNumberLabel = detailScreen?.Q<Label>("fish-codex-number");
        codexSubtitleLabel = detailScreen?.Q<Label>("fish-codex-subtitle");
        codexAverageSizeLabel = detailScreen?.Q<Label>("fish-codex-average-size");
        codexBiggestSizeLabel = detailScreen?.Q<Label>("fish-codex-biggest-size");
        codexDescriptionLabel = detailScreen?.Q<Label>("fish-codex-description");
        codexImageSlot = detailScreen?.Q<VisualElement>("fish-codex-image-slot");
    }

    public void Open()
    {
        ShowCollectionBookScreen();
        TutorialManager.NotifyCollectionBookOpened();
    }

    public void Close()
    {
        WatchUiUtility.SetVisible(screen, false);
        WatchUiUtility.SetVisible(detailScreen, false);
    }

    public bool HandleBack()
    {
        if (!WatchUiUtility.IsVisible(detailScreen))
        {
            return false;
        }

        ShowCollectionBookScreen();
        return true;
    }

    public void Dispose()
    {
        fishGrid?.Clear();
        codexImageSlot?.Clear();
    }

    private void ShowCollectionBookScreen()
    {
        ResolveDataSources();
        RefreshCollectionBook();
        router.ShowAppScreen(screen);
    }

    private void ResolveDataSources()
    {
        collectionBook = collectionBookProvider?.Invoke();
        inventory = inventoryProvider?.Invoke();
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

        WatchHomeCarousel.IconGraphic icon = GetFishIcon(entry.Name, discovered);
        if (icon.HasValue)
        {
            Image iconImage = new()
            {
                scaleMode = ScaleMode.ScaleToFit
            };
            WatchUiUtility.ApplyGraphic(iconImage, icon.Texture, icon.Sprite);
            iconImage.AddToClassList("fish-entry-image");
            button.Add(iconImage);
        }

        Label nameLabel = new(discovered ? entry.Name : "????");
        nameLabel.AddToClassList("fish-entry-name");
        button.Add(nameLabel);

        Label caughtLabel = new($"Caught: {entry.TotalNumberReeledIn}");
        caughtLabel.AddToClassList("fish-entry-count");
        button.Add(caughtLabel);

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

    private void ShowFishCodex(CollectionBook.EntrySnapshot entry)
    {
        playSelectSound?.Invoke();
        
        if (collectionBook != null)
        {
            collectionBook.MarkEntryViewedInCollectionBook(entry.Name);
        }

        int entryNumber = GetEntryNumber(entry.Name);
        WatchHomeCarousel.IconGraphic icon = GetFishIcon(entry.Name, true);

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
            codexSubtitleLabel.text = $"Caught: {entry.TotalNumberReeledIn}";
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
                WatchUiUtility.ApplyGraphic(image, icon.Texture, icon.Sprite);
                image.AddToClassList("dex-art-image");
                codexImageSlot.Add(image);
            }
        }

        router.ShowDetail(detailScreen);
    }

    private bool IsFishDiscovered(CollectionBook.EntrySnapshot entry)
    {
        bool hasInventoryCount = GetRawCount(entry.Name) > 0 || GetIngredientCount(entry.Name) > 0;
        return hasInventoryCount || (allowFallbackToCatchLog && entry.IsCaught);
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

    private static string FormatFishSize(float size)
    {
        return size > 0f ? $"{size:0.00} m" : "--";
    }

    private WatchHomeCarousel.IconGraphic GetFishIcon(string fishName, bool discovered)
    {
        if (fishIcons != null)
        {
            foreach (WatchHomeCarousel.FishIconSet iconSet in fishIcons)
            {
                if (iconSet == null || !string.Equals(iconSet.FishName, fishName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Texture2D texture = iconSet.GetTexture(discovered);
                Sprite sprite = iconSet.GetSprite(discovered);
                if (texture != null || sprite != null)
                {
                    return new WatchHomeCarousel.IconGraphic(texture, sprite);
                }
            }
        }

#if UNITY_EDITOR
        if (WatchHomeCarousel.DefaultFishIconPaths.TryGetValue(fishName, out var paths))
        {
            string assetPath = discovered ? paths.caught : paths.locked;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            return new WatchHomeCarousel.IconGraphic(texture, sprite);
        }
#endif

        return default;
    }
}
