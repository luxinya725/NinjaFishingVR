using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class WatchHomeCarousel : MonoBehaviour
{
    private readonly struct HomeApp
    {
        public HomeApp(string id, string title, string actionText)
        {
            Id = id;
            Title = title;
            ActionText = actionText;
        }

        public string Id { get; }
        public string Title { get; }
        public string ActionText { get; }
    }

    private static readonly HomeApp[] Apps =
    {
        new("collection-book", "Collection Book", "Open the fish codex"),
        new("sushi-recipes", "Sushi Recipes", "Open the kitchen log"),
        new("equipment", "Equipment", "Open loadout"),
        new("settings", "Settings", "Open system settings"),
        new("map", "Map", "Open fishing waters"),
    };

    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private int startFocusedIndex;
    [SerializeField] private bool wrapNavigation = true;

    private readonly List<Button> appCards = new();
    private readonly List<VisualElement> dots = new();
    private Button leftButton;
    private Button rightButton;
    private Label focusedAppLabel;
    private Label actionLabel;
    private Label timeLabel;
    private VisualElement root;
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
    }

    private void OnValidate()
    {
        if (uiDocument == null)
        {
            uiDocument = GetComponent<UIDocument>();
        }

        startFocusedIndex = Mathf.Max(0, startFocusedIndex);
    }

    private void OnEnable()
    {
        if (uiDocument == null)
        {
            uiDocument = GetComponent<UIDocument>();
        }

        CacheReferences();
        Bind();

        focusedIndex = Mathf.Clamp(startFocusedIndex, 0, Mathf.Max(0, appCards.Count - 1));
        ApplyFocus();
        UpdateClock();
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void Update()
    {
        UpdateClock();
    }

    private void CacheReferences()
    {
        root = uiDocument.rootVisualElement.Q<VisualElement>("watch-home-root");
        leftButton = uiDocument.rootVisualElement.Q<Button>("carousel-left-button");
        rightButton = uiDocument.rootVisualElement.Q<Button>("carousel-right-button");
        focusedAppLabel = uiDocument.rootVisualElement.Q<Label>("watch-focused-app-label");
        actionLabel = uiDocument.rootVisualElement.Q<Label>("watch-action-label");
        timeLabel = uiDocument.rootVisualElement.Q<Label>("watch-time-label");

        appCards.Clear();
        AddCard("app-card-collection-book");
        AddCard("app-card-sushi-recipes");
        AddCard("app-card-equipment");
        AddCard("app-card-settings");
        AddCard("app-card-map");

        dots.Clear();
        for (int i = 0; i < Apps.Length; i++)
        {
            VisualElement dot = uiDocument.rootVisualElement.Q<VisualElement>($"carousel-dot-{i}");
            if (dot != null)
            {
                dots.Add(dot);
            }
        }

        if (root != null)
        {
            root.focusable = true;
        }
    }

    private void AddCard(string name)
    {
        Button card = uiDocument.rootVisualElement.Q<Button>(name);
        if (card != null)
        {
            appCards.Add(card);
        }
    }

    private void Bind()
    {
        Unbind();

        if (leftButton != null)
        {
            leftButton.clicked += FocusPrevious;
        }

        if (rightButton != null)
        {
            rightButton.clicked += FocusNext;
        }

        for (int i = 0; i < appCards.Count; i++)
        {
            appCards[i].userData = i;
            appCards[i].RegisterCallback<ClickEvent>(HandleAppCardClick);
        }

        if (root != null)
        {
            root.RegisterCallback<KeyDownEvent>(HandleKeyDown);
        }
    }

    private void Unbind()
    {
        if (leftButton != null)
        {
            leftButton.clicked -= FocusPrevious;
        }

        if (rightButton != null)
        {
            rightButton.clicked -= FocusNext;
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

    private void HandleAppCardClick(ClickEvent evt)
    {
        if (evt.currentTarget is VisualElement element && element.userData is int cardIndex)
        {
            HandleCardClicked(cardIndex);
        }
    }

    private void HandleCardClicked(int cardIndex)
    {
        if (cardIndex != focusedIndex)
        {
            focusedIndex = cardIndex;
            ApplyFocus();
            return;
        }

        HomeApp app = Apps[focusedIndex];
        if (actionLabel != null)
        {
            actionLabel.text = $"{app.ActionText}...";
        }

        Debug.Log($"Watch app selected: {app.Id}");
    }

    private void HandleKeyDown(KeyDownEvent evt)
    {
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
        if (appCards.Count == 0)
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

        HomeApp focusedApp = Apps[Mathf.Clamp(focusedIndex, 0, Apps.Length - 1)];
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

    private void UpdateClock()
    {
        if (timeLabel != null)
        {
            timeLabel.text = DateTime.Now.ToString("HH:mm");
        }
    }
}
