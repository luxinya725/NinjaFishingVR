using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

internal sealed class WatchCarouselView
{
    private const float CardLeft = 313.6f;
    private const float CardTop = 46.08f;

    private static readonly string[] PositionClasses =
    {
        "app-card-focus",
        "app-card-left-one",
        "app-card-right-one",
        "app-card-left-two",
        "app-card-right-two",
        "app-card-hidden",
    };

    private readonly IReadOnlyList<WatchHomeCarousel.WatchAppDefinition> apps;
    private readonly VisualElement appCarousel;
    private readonly VisualElement dotContainer;
    private readonly Label focusedAppLabel;
    private readonly Label actionLabel;
    private readonly bool wrapNavigation;
    private readonly List<Button> appCards = new();
    private readonly List<VisualElement> dots = new();
    private int focusedIndex;

    public WatchCarouselView(
        IReadOnlyList<WatchHomeCarousel.WatchAppDefinition> apps,
        VisualElement appCarousel,
        VisualElement dotContainer,
        Label focusedAppLabel,
        Label actionLabel,
        bool wrapNavigation
    )
    {
        this.apps = apps;
        this.appCarousel = appCarousel;
        this.dotContainer = dotContainer;
        this.focusedAppLabel = focusedAppLabel;
        this.actionLabel = actionLabel;
        this.wrapNavigation = wrapNavigation;

        Build();
    }

    public event Action<int> CardClicked;

    public WatchHomeCarousel.WatchAppDefinition FocusedApp =>
        Count == 0 ? null : apps[Mathf.Clamp(focusedIndex, 0, Count - 1)];

    private int Count => apps?.Count ?? 0;

    public void SetFocusedIndex(int index)
    {
        focusedIndex = Count == 0 ? 0 : Mathf.Clamp(index, 0, Count - 1);
        ApplyFocus();
    }

    public bool SelectCard(int cardIndex)
    {
        if (cardIndex < 0 || cardIndex >= Count)
        {
            return false;
        }

        if (cardIndex != focusedIndex)
        {
            focusedIndex = cardIndex;
            ApplyFocus();
            return false;
        }

        return true;
    }

    public void FocusPrevious()
    {
        focusedIndex = GetWrappedIndex(focusedIndex - 1);
        ApplyFocus();
    }

    public void FocusNext()
    {
        focusedIndex = GetWrappedIndex(focusedIndex + 1);
        ApplyFocus();
    }

    public void ApplyFocus()
    {
        if (Count == 0 || appCards.Count == 0)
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
            ApplyCardPlacement(appCards[i], GetFocusedOffset(i));
        }

        UpdateRenderOrder();

        for (int i = 0; i < dots.Count; i++)
        {
            dots[i].EnableInClassList("carousel-dot-active", i == focusedIndex);
        }

        WatchHomeCarousel.WatchAppDefinition focusedApp = FocusedApp;
        if (focusedAppLabel != null && focusedApp != null)
        {
            focusedAppLabel.text = focusedApp.Title;
        }

        if (actionLabel != null && focusedApp != null)
        {
            actionLabel.text = focusedApp.ActionText;
        }
    }

    public void Dispose()
    {
        foreach (Button card in appCards)
        {
            card.UnregisterCallback<ClickEvent>(HandleCardClick);
        }

        appCards.Clear();
        dots.Clear();
        appCarousel?.Clear();
        dotContainer?.Clear();
    }

    private void Build()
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
            WatchHomeCarousel.WatchAppDefinition app = apps[i];
            Button card = BuildAppCard(app, i);
            card.RegisterCallback<ClickEvent>(HandleCardClick);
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

    private Button BuildAppCard(WatchHomeCarousel.WatchAppDefinition app, int appIndex)
    {
        Button card = new()
        {
            name = $"app-card-{WatchUiUtility.MakeIdFromTitle(app.Id)}",
            text = string.Empty,
            tooltip = app.Title,
            userData = appIndex
        };
        card.AddToClassList("app-card");

        card.Add(BuildAppIcon(app));

        Label title = new(app.Title);
        title.AddToClassList("app-card-title");
        card.Add(title);

        Label subtitle = new(app.Subtitle);
        subtitle.AddToClassList("app-card-subtitle");
        card.Add(subtitle);

        return card;
    }

    private VisualElement BuildAppIcon(WatchHomeCarousel.WatchAppDefinition app)
    {
        bool hasImageIcon = app.IconTexture != null || app.IconSprite != null;
        if (hasImageIcon)
        {
            VisualElement frame = new();
            frame.AddToClassList("app-card-icon");
            WatchUiUtility.AddOptionalClass(frame, app.IconClass);

            Image image = new()
            {
                scaleMode = ScaleMode.ScaleToFit
            };
            WatchUiUtility.ApplyGraphic(image, app.IconTexture, app.IconSprite);
            image.AddToClassList("app-card-icon-image");
            frame.Add(image);
            return frame;
        }

        Label icon = new(string.IsNullOrWhiteSpace(app.IconText)
            ? WatchUiUtility.MakeInitials(app.Title)
            : app.IconText);
        icon.AddToClassList("app-card-icon");
        WatchUiUtility.AddOptionalClass(icon, app.IconClass);
        return icon;
    }

    private void HandleCardClick(ClickEvent evt)
    {
        if (evt.currentTarget is VisualElement element && element.userData is int cardIndex)
        {
            CardClicked?.Invoke(cardIndex);
        }
    }

    private int GetWrappedIndex(int index)
    {
        if (Count == 0)
        {
            return 0;
        }

        if (wrapNavigation)
        {
            return (index % Count + Count) % Count;
        }

        return Mathf.Clamp(index, 0, Count - 1);
    }

    private string GetPositionClass(int cardIndex)
    {
        int offset = GetFocusedOffset(cardIndex);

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

    private int GetFocusedOffset(int cardIndex)
    {
        int offset = cardIndex - focusedIndex;

        if (wrapNavigation && Count > 0)
        {
            int half = Count / 2;
            if (offset > half)
            {
                offset -= Count;
            }
            else if (offset < -half)
            {
                offset += Count;
            }
        }

        return offset;
    }

    private static void ApplyCardPlacement(VisualElement card, int offset)
    {
        if (card == null)
        {
            return;
        }

        CardPlacement placement = GetCardPlacement(offset);
        card.style.left = CardLeft;
        card.style.top = CardTop;
        card.style.translate = new Translate(placement.X, placement.Y);
        card.style.rotate = new Rotate(new Angle(placement.RotationDegrees, AngleUnit.Degree));
        card.style.scale = new Scale(new Vector3(placement.Scale, placement.Scale, 1f));
        card.style.opacity = placement.Opacity;
    }

    private static CardPlacement GetCardPlacement(int offset)
    {
        return offset switch
        {
            0 => new CardPlacement(0f, 0f, 0f, 1.12f, 1f),
            -1 => new CardPlacement(-243.2f, 23.04f, -8f, 0.82f, 0.68f),
            1 => new CardPlacement(243.2f, 23.04f, 8f, 0.82f, 0.68f),
            -2 => new CardPlacement(-409.6f, 46.08f, -14f, 0.58f, 0.34f),
            2 => new CardPlacement(409.6f, 46.08f, 14f, 0.58f, 0.34f),
            _ => new CardPlacement(0f, 92.16f, 0f, 0.42f, 0f),
        };
    }

    private void UpdateRenderOrder()
    {
        for (int distance = Count; distance >= 0; distance--)
        {
            for (int i = 0; i < appCards.Count; i++)
            {
                if (Mathf.Abs(GetFocusedOffset(i)) == distance)
                {
                    appCards[i].BringToFront();
                }
            }
        }
    }

    private readonly struct CardPlacement
    {
        public CardPlacement(float x, float y, float rotationDegrees, float scale, float opacity)
        {
            X = x;
            Y = y;
            RotationDegrees = rotationDegrees;
            Scale = scale;
            Opacity = opacity;
        }

        public float X { get; }
        public float Y { get; }
        public float RotationDegrees { get; }
        public float Scale { get; }
        public float Opacity { get; }
    }
}
