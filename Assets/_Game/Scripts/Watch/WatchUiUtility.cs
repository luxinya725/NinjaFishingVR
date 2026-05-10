using System;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

internal static class WatchUiUtility
{
    public static void SetVisible(VisualElement element, bool visible)
    {
        if (element != null)
        {
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    public static bool IsVisible(VisualElement element)
    {
        return element != null && element.resolvedStyle.display != DisplayStyle.None;
    }

    public static void ApplyGraphic(Image image, Texture2D texture, Sprite sprite)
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

    public static void AddOptionalClass(VisualElement element, string className)
    {
        if (element != null && !string.IsNullOrWhiteSpace(className))
        {
            element.AddToClassList(className);
        }
    }

    public static string MakeInitials(string value)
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

    public static string MakeIdFromTitle(string value)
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
}
