using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

internal sealed class BrowserWatchAppController : IWatchAppController
{
    private static readonly Bookmark[] Bookmarks =
    {
        new(
            "FishHub",
            "fishhub://definitely-fishing",
            "FishHub",
            "Why did you click on this? This is a family-friendly fishing watch. Reel your thoughts back in."
        ),
        new(
            "Lake Weather",
            "https://demo.lake-weather.local",
            "Lake Weather",
            "Current forecast: clear skies, calm water, and a suspiciously confident chance of bites."
        ),
        new(
            "SushiDex",
            "https://demo.sushidex.local",
            "SushiDex",
            "Recipe demo loaded. The fish are pretending they cannot read this page."
        ),
    };

    private readonly string appId;
    private readonly WatchScreenRouter router;
    private readonly VisualElement screen;
    private readonly List<Button> bookmarkButtons = new();
    private VisualElement bookmarkList;
    private Label addressLabel;
    private Label siteTitle;
    private Label pageBody;

    private readonly Action playSelectSound;

    public BrowserWatchAppController(string appId, WatchScreenRouter router, VisualElement screen, Action playSelectSound)
    {
        this.appId = appId;
        this.router = router;
        this.screen = screen;
        this.playSelectSound = playSelectSound;
    }

    public string AppId => appId;

    public void Bind()
    {
        bookmarkList = screen?.Q<VisualElement>("browser-bookmark-list");
        addressLabel = screen?.Q<Label>("browser-address-label");
        siteTitle = screen?.Q<Label>("browser-site-title");
        pageBody = screen?.Q<Label>("browser-page-body");

        BuildBookmarkButtons();
        ShowStartPage();
    }

    public void Open()
    {
        ShowStartPage();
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
        foreach (Button button in bookmarkButtons)
        {
            button.UnregisterCallback<ClickEvent>(HandleBookmarkClicked);
        }

        bookmarkButtons.Clear();
        bookmarkList?.Clear();
    }

    private void BuildBookmarkButtons()
    {
        if (bookmarkList == null)
        {
            return;
        }

        foreach (Button button in bookmarkButtons)
        {
            button.UnregisterCallback<ClickEvent>(HandleBookmarkClicked);
        }

        bookmarkButtons.Clear();
        bookmarkList.Clear();

        for (int i = 0; i < Bookmarks.Length; i++)
        {
            Bookmark bookmark = Bookmarks[i];
            Button button = new()
            {
                text = bookmark.Title,
                tooltip = bookmark.Address,
                userData = i
            };
            button.AddToClassList("browser-bookmark-button");
            button.RegisterCallback<ClickEvent>(HandleBookmarkClicked);

            bookmarkButtons.Add(button);
            bookmarkList.Add(button);
        }
    }

    private void HandleBookmarkClicked(ClickEvent evt)
    {
        if (evt.currentTarget is VisualElement element && element.userData is int bookmarkIndex)
        {
            playSelectSound?.Invoke();
            ShowBookmark(bookmarkIndex);
            evt.StopPropagation();
        }
    }

    private void ShowStartPage()
    {
        foreach (Button button in bookmarkButtons)
        {
            button.RemoveFromClassList("browser-bookmark-selected");
        }

        SetPreviewText(
            "watch://bookmarks",
            "Bookmarks",
            "Select a saved demo site."
        );
    }

    private void ShowBookmark(int bookmarkIndex)
    {
        if (bookmarkIndex < 0 || bookmarkIndex >= Bookmarks.Length)
        {
            return;
        }

        for (int i = 0; i < bookmarkButtons.Count; i++)
        {
            bookmarkButtons[i].EnableInClassList("browser-bookmark-selected", i == bookmarkIndex);
        }

        Bookmark bookmark = Bookmarks[bookmarkIndex];
        SetPreviewText(bookmark.Address, bookmark.Heading, bookmark.Body);
    }

    private void SetPreviewText(string address, string heading, string body)
    {
        if (addressLabel != null)
        {
            addressLabel.text = address;
        }

        if (siteTitle != null)
        {
            siteTitle.text = heading;
        }

        if (pageBody != null)
        {
            pageBody.text = body;
        }
    }

    private readonly struct Bookmark
    {
        public Bookmark(string title, string address, string heading, string body)
        {
            Title = title;
            Address = address;
            Heading = heading;
            Body = body;
        }

        public string Title { get; }
        public string Address { get; }
        public string Heading { get; }
        public string Body { get; }
    }
}
