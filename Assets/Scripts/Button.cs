using System.Collections.Generic;
using UnityEngine;

public static class Button
{
    private const float HoverMultiplier = 1.25f;
    private const float PressedMultiplier = 0.72f;

    private static readonly Dictionary<Texture2D, Texture2D> HoverTextures =
        new Dictionary<Texture2D, Texture2D>();
    private static readonly Dictionary<Texture2D, Texture2D> PressedTextures =
        new Dictionary<Texture2D, Texture2D>();

    public static bool Draw(Rect rect, Texture2D icon, GUIStyle style)
    {
        return Draw(rect, rect, icon, style);
    }

    public static bool Draw(Rect buttonRect, Rect iconRect, Texture2D icon, GUIStyle style)
    {
        bool clicked = GUI.Button(buttonRect, GUIContent.none, style);
        bool hovered = buttonRect.Contains(Event.current.mousePosition);
        bool pressed = hovered && Input.GetMouseButton(0);
        DrawIcon(iconRect, icon, hovered, pressed);
        return clicked;
    }

    private static void DrawIcon(Rect rect, Texture2D icon, bool hovered, bool pressed)
    {
        if (icon == null)
        {
            return;
        }

        Texture2D texture = icon;

        if (pressed)
        {
            texture = GetVariant(icon, PressedMultiplier, PressedTextures, "_Pressed");
        }
        else if (hovered)
        {
            texture = GetVariant(icon, HoverMultiplier, HoverTextures, "_Hover");
        }

        GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
    }

    private static Texture2D GetVariant(
        Texture2D source,
        float multiplier,
        Dictionary<Texture2D, Texture2D> cache,
        string suffix)
    {
        if (cache.TryGetValue(source, out Texture2D cached) && cached != null)
        {
            return cached;
        }

        if (!source.isReadable)
        {
            return source;
        }

        Texture2D result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
        {
            name = source.name + suffix,
            wrapMode = source.wrapMode,
            filterMode = source.filterMode
        };

        Color[] pixels = source.GetPixels();

        for (int i = 0; i < pixels.Length; i++)
        {
            Color color = pixels[i];
            color.r = Mathf.Clamp01(color.r * multiplier);
            color.g = Mathf.Clamp01(color.g * multiplier);
            color.b = Mathf.Clamp01(color.b * multiplier);
            pixels[i] = color;
        }

        result.SetPixels(pixels);
        result.Apply(false, false);
        cache[source] = result;
        return result;
    }
}
