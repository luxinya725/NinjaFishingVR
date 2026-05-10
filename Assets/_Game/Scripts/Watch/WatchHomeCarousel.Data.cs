using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

#if UNITY_EDITOR
using UnityEditor;
#endif

public partial class WatchHomeCarousel
{
    private const string CollectionBookScreenAssetPath = "Assets/_Game/UI/UIElements/CollectionBookScreen.uxml";
    private const string EquipmentScreenAssetPath = "Assets/_Game/UI/UIElements/EquipmentScreen.uxml";
    private const string FishCodexScreenAssetPath = "Assets/_Game/UI/UIElements/FishCodexScreen.uxml";
    private const string GenericScreenAssetPath = "Assets/_Game/UI/UIElements/WatchGenericAppScreen.uxml";
    private const string CreditsScreenAssetPath = "Assets/_Game/UI/UIElements/WatchCreditsScreen.uxml";
    private const string BrowserScreenAssetPath = "Assets/_Game/UI/UIElements/WatchBrowserScreen.uxml";

    internal enum WatchAppKind
    {
        Generic,
        CollectionBook,
        Equipment,
        Credits,
        Browser
    }

    [Serializable]
    internal class WatchAppDefinition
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

        public string Id => string.IsNullOrWhiteSpace(id) ? WatchUiUtility.MakeIdFromTitle(Title) : id;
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
    internal class FishIconSet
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

    internal readonly struct IconGraphic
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
    internal static readonly Dictionary<string, (string caught, string locked)> DefaultFishIconPaths = new()
    {
        { "Angel Peelfish", ("Assets/_Game/UI/UIElements/FishIcons/IconFish2 1.png", "Assets/_Game/UI/UIElements/FishIcons/BlackFish2 1.png") },
        { "Bass", ("Assets/_Game/UI/UIElements/FishIcons/IconFish2 1.png", "Assets/_Game/UI/UIElements/FishIcons/BlackBass2 1.png") },
        { "GoldFish", ("Assets/_Game/UI/UIElements/FishIcons/IconGoldFish2 1.png", "Assets/_Game/UI/UIElements/FishIcons/BlackGoldFish2 1.png") },
        { "Mermaid", ("Assets/_Game/UI/UIElements/FishIcons/iconmeramaidlast3 1.png", "Assets/_Game/UI/UIElements/FishIcons/BlackMermaid3 1.png") },
        { "Neon Tetra", ("Assets/_Game/UI/UIElements/FishIcons/iconNeonTetra 1.png", "Assets/_Game/UI/UIElements/FishIcons/BlackNeonTetra2 1.png") },
        { "Pufferfish", ("Assets/_Game/UI/UIElements/FishIcons/Iconpufferfishlastlastlastlast3 1.png", "Assets/_Game/UI/UIElements/FishIcons/Blackpufferfishlastlastlast3.png") },
        { "Shark", ("Assets/_Game/UI/UIElements/FishIcons/Iconshark2 1.png", "Assets/_Game/UI/UIElements/FishIcons/blackshark2 1.png") },
        { "Whale", ("Assets/_Game/UI/UIElements/FishIcons/IconWhale2 1.png", "Assets/_Game/UI/UIElements/FishIcons/BlackIconWhale2 1.png") },
    };
#endif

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
                FishCodexScreenAssetPath
            );
        }

        VisualTreeAsset collectionScreen = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
            CollectionBookScreenAssetPath
        );
        VisualTreeAsset equipmentScreen = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
            EquipmentScreenAssetPath
        );
        VisualTreeAsset genericScreen = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
            GenericScreenAssetPath
        );
        VisualTreeAsset creditsScreen = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
            CreditsScreenAssetPath
        );
        VisualTreeAsset browserScreen = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
            BrowserScreenAssetPath
        );

        if (apps.Count == 0)
        {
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
                EquipmentId,
                "Equipment",
                "Loadout",
                "Open loadout",
                "EQ",
                "app-card-icon-equipment",
                equipmentScreen,
                "equipment-screen",
                WatchAppKind.Equipment
            ));
            apps.Add(new WatchAppDefinition(
                CreditsAppId,
                "Credits",
                "Crew",
                "Open credits",
                "CR",
                "app-card-icon-credits",
                creditsScreen,
                "watch-credits-screen",
                WatchAppKind.Credits
            ));
            apps.Add(new WatchAppDefinition(
                BrowserAppId,
                "Browser",
                "Bookmarks",
                "Open bookmarks",
                "WB",
                "app-card-icon-browser",
                browserScreen,
                "watch-browser-screen",
                WatchAppKind.Browser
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

        if (!HasApp(CreditsAppId))
        {
            apps.Add(new WatchAppDefinition(
                CreditsAppId,
                "Credits",
                "Crew",
                "Open credits",
                "CR",
                "app-card-icon-credits",
                creditsScreen,
                "watch-credits-screen",
                WatchAppKind.Credits
            ));
        }

        if (!HasApp(BrowserAppId))
        {
            apps.Add(new WatchAppDefinition(
                BrowserAppId,
                "Browser",
                "Bookmarks",
                "Open bookmarks",
                "WB",
                "app-card-icon-browser",
                browserScreen,
                "watch-browser-screen",
                WatchAppKind.Browser
            ));
        }

        EnsureCoreAppOrder();
#endif
    }

    private void EnsureCoreAppOrder()
    {
        string[] coreOrder =
        {
            CollectionBookAppId,
            "sushi-recipes",
            EquipmentId,
            CreditsAppId,
            BrowserAppId,
            "settings",
            "map",
        };

        List<WatchAppDefinition> orderedApps = new();
        foreach (string appId in coreOrder)
        {
            WatchAppDefinition app = FindApp(appId);
            if (app != null)
            {
                orderedApps.Add(app);
            }
        }

        foreach (WatchAppDefinition app in apps)
        {
            if (app != null && !ContainsApp(orderedApps, app.Id))
            {
                orderedApps.Add(app);
            }
        }

        apps.Clear();
        apps.AddRange(orderedApps);
    }

    private bool HasApp(string appId)
    {
        return FindApp(appId) != null;
    }

    private WatchAppDefinition FindApp(string appId)
    {
        if (apps == null)
        {
            return null;
        }

        foreach (WatchAppDefinition app in apps)
        {
            if (app != null && app.Id == appId)
            {
                return app;
            }
        }

        return null;
    }

    private static bool ContainsApp(List<WatchAppDefinition> appList, string appId)
    {
        foreach (WatchAppDefinition app in appList)
        {
            if (app != null && app.Id == appId)
            {
                return true;
            }
        }

        return false;
    }
}
