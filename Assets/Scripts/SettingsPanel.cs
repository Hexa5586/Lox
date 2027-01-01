using UnityEngine;

public static class SettingsPanel
{
    private const string MusicIconPath = "Icons/EighthNotes";
    private const string SfxIconPath = "Icons/AudioLines";

    private static bool initialized;
    private static Texture2D musicIcon;
    private static Texture2D sfxIcon;
    private static Texture2D overlayTexture;
    private static Texture2D panelTexture;
    private static Texture2D buttonNormal;
    private static Texture2D buttonHover;
    private static Texture2D buttonActive;
    private static GUIStyle trackStyle;
    private static GUIStyle fillStyle;
    private static Texture2D thumbTexture;
    private static GUIStyle titleStyle;
    private static GUIStyle valueStyle;
    private static GUIStyle closeButtonStyle;
    private static int draggingControlId;

    public static bool Draw(float scale, bool open)
    {
        if (!open)
        {
            draggingControlId = 0;
            return false;
        }

        EnsureInitialized();

        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
        {
            draggingControlId = 0;
            Event.current.Use();
            return false;
        }

        GUI.DrawTexture(
            new Rect(0f, 0f, Screen.width, Screen.height),
            overlayTexture);

        float width = Mathf.Min(620f * scale, Screen.width - 80f * scale);
        float height = Mathf.Min(360f * scale, Screen.height - 80f * scale);
        var panel = new Rect(
            (Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f,
            width,
            height);

        GUI.DrawTexture(panel, panelTexture);

        titleStyle.fontSize = Mathf.RoundToInt(36f * scale);
        GUI.Label(
            new Rect(panel.x + 20f * scale, panel.y + 26f * scale, panel.width - 40f * scale, 52f * scale),
            "设置",
            titleStyle);

        float padding = 48f * scale;
        float iconSize = 44f * scale;
        float labelWidth = 76f * scale;
        float gap = 20f * scale;
        float rowHeight = 64f * scale;
        float rowGap = 22f * scale;
        float rowsTop = panel.y + 106f * scale;
        float sliderWidth = panel.width - padding * 2f - iconSize - labelWidth - gap * 2f;
        sliderWidth = Mathf.Max(sliderWidth, 80f * scale);
        float sliderX = panel.x + padding + iconSize + gap;
        float labelX = sliderX + sliderWidth + gap;

        DrawVolumeRow(
            panel,
            rowsTop,
            scale,
            rowHeight,
            iconSize,
            labelWidth,
            padding,
            sliderX,
            sliderWidth,
            labelX,
            musicIcon,
            AudioVolumeSettings.MusicVolume,
            AudioVolumeSettings.SetMusicVolume,
            7101);

        DrawVolumeRow(
            panel,
            rowsTop + rowHeight + rowGap,
            scale,
            rowHeight,
            iconSize,
            labelWidth,
            padding,
            sliderX,
            sliderWidth,
            labelX,
            sfxIcon,
            AudioVolumeSettings.SfxVolume,
            AudioVolumeSettings.SetSfxVolume,
            7102);

        closeButtonStyle.fontSize = Mathf.RoundToInt(22f * scale);
        var closeRect = new Rect(
            panel.x + (panel.width - 160f * scale) * 0.5f,
            panel.yMax - 68f * scale,
            160f * scale,
            46f * scale);

        if (GUI.Button(closeRect, "关闭", closeButtonStyle))
        {
            return false;
        }

        return true;
    }

    private static void DrawVolumeRow(
        Rect panel,
        float rowTop,
        float scale,
        float rowHeight,
        float iconSize,
        float labelWidth,
        float padding,
        float sliderX,
        float sliderWidth,
        float labelX,
        Texture2D icon,
        float value,
        System.Action<float> setter,
        int controlHint)
    {
        float centerY = rowTop + rowHeight * 0.5f;
        var iconRect = new Rect(
            panel.x + padding,
            centerY - iconSize * 0.5f,
            iconSize,
            iconSize);

        if (icon != null)
        {
            GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
        }

        var trackRect = new Rect(
            sliderX,
            centerY - 4f * scale,
            sliderWidth,
            8f * scale);
        float newValue = DrawSlider(trackRect, value, setter, scale, controlHint);

        valueStyle.fontSize = Mathf.RoundToInt(24f * scale);
        var labelRect = new Rect(
            labelX,
            centerY - 22f * scale,
            labelWidth,
            44f * scale);
        GUI.Label(labelRect, Mathf.RoundToInt(newValue * 100f) + "%", valueStyle);
    }

    private static float DrawSlider(
        Rect trackRect,
        float value,
        System.Action<float> setter,
        float scale,
        int controlHint)
    {
        int controlId = GUIUtility.GetControlID(controlHint, FocusType.Passive);
        float thumbSize = 22f * scale;
        var hitRect = new Rect(
            trackRect.x - thumbSize * 0.5f,
            trackRect.center.y - 18f * scale,
            trackRect.width + thumbSize,
            36f * scale);
        Event current = Event.current;
        bool hovered = hitRect.Contains(current.mousePosition);
        bool dragging = draggingControlId == controlId;

        if (current.type == EventType.MouseDown
            && current.button == 0
            && hovered)
        {
            draggingControlId = controlId;
            dragging = true;
            value = ValueFromMouse(trackRect, current.mousePosition.x);
            setter(value);
            current.Use();
        }
        else if (dragging && current.type == EventType.MouseDrag)
        {
            value = ValueFromMouse(trackRect, current.mousePosition.x);
            setter(value);
            current.Use();
        }
        else if (dragging && current.type == EventType.MouseUp)
        {
            value = ValueFromMouse(trackRect, current.mousePosition.x);
            setter(value);
            draggingControlId = 0;
            dragging = false;
            current.Use();
        }

        if (current.type == EventType.Repaint)
        {
            trackStyle.Draw(trackRect, false, false, false, false);

            if (value > 0.0001f)
            {
                float fillWidth = Mathf.Max(trackRect.width * value, trackRect.height);
                var fillRect = new Rect(
                    trackRect.x,
                    trackRect.y,
                    Mathf.Min(fillWidth, trackRect.width),
                    trackRect.height);
                fillStyle.Draw(fillRect, false, false, false, false);
            }

            float thumbCenterX = Mathf.Lerp(trackRect.xMin, trackRect.xMax, value);
            var thumbRect = new Rect(
                thumbCenterX - thumbSize * 0.5f,
                trackRect.center.y - thumbSize * 0.5f,
                thumbSize,
                thumbSize);
            Color previousColor = GUI.color;

            if (dragging)
            {
                GUI.color = new Color(0.78f, 0.78f, 0.78f, 1f);
            }
            else if (hovered)
            {
                GUI.color = new Color(1f, 1f, 1f, 1f);
            }
            else
            {
                GUI.color = new Color(0.86f, 0.86f, 0.86f, 1f);
            }

            GUI.DrawTexture(thumbRect, thumbTexture, ScaleMode.StretchToFill, true);
            GUI.color = previousColor;
        }

        return value;
    }

    private static float ValueFromMouse(Rect trackRect, float mouseX)
    {
        return Mathf.Clamp01(Mathf.InverseLerp(trackRect.xMin, trackRect.xMax, mouseX));
    }

    private static void EnsureInitialized()
    {
        if (initialized)
        {
            return;
        }

        initialized = true;
        musicIcon = Resources.Load<Texture2D>(MusicIconPath);
        sfxIcon = Resources.Load<Texture2D>(SfxIconPath);

        if (musicIcon == null)
        {
            Debug.LogWarning($"[SettingsPanel] Icon not found: Resources/{MusicIconPath}");
        }

        if (sfxIcon == null)
        {
            Debug.LogWarning($"[SettingsPanel] Icon not found: Resources/{SfxIconPath}");
        }

        overlayTexture = CreateSolidTexture(new Color(0f, 0f, 0f, 0.55f));
        panelTexture = CreateSolidTexture(new Color(0.08f, 0.08f, 0.08f, 0.96f));
        buttonNormal = CreateSolidTexture(new Color(0.13f, 0.13f, 0.13f, 0.88f));
        buttonHover = CreateSolidTexture(new Color(0.22f, 0.22f, 0.22f, 0.95f));
        buttonActive = CreateSolidTexture(new Color(0.30f, 0.30f, 0.30f, 1f));

        trackStyle = new GUIStyle
        {
            border = new RectOffset(6, 6, 0, 0)
        };
        trackStyle.normal.background = CreateCapsuleTexture(
            32,
            10,
            new Color(0.24f, 0.24f, 0.24f, 0.95f));
        fillStyle = new GUIStyle
        {
            border = new RectOffset(6, 6, 0, 0)
        };
        fillStyle.normal.background = CreateCapsuleTexture(
            32,
            10,
            new Color(0.76f, 0.76f, 0.76f, 1f));
        thumbTexture = CreateCircleTexture(64, Color.white);

        Font font = UiFont.Get();

        titleStyle = new GUIStyle
        {
            font = font,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            richText = false
        };
        titleStyle.normal.textColor = new Color(0.93f, 0.93f, 0.93f, 1f);

        valueStyle = new GUIStyle
        {
            font = font,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleRight,
            wordWrap = false,
            richText = false
        };
        valueStyle.normal.textColor = new Color(0.70f, 0.70f, 0.70f, 1f);

        closeButtonStyle = new GUIStyle
        {
            font = font,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            richText = false,
            padding = new RectOffset(8, 8, 4, 4)
        };
        closeButtonStyle.normal.background = buttonNormal;
        closeButtonStyle.hover.background = buttonHover;
        closeButtonStyle.active.background = buttonActive;
        closeButtonStyle.normal.textColor = new Color(0.93f, 0.93f, 0.93f, 1f);
        closeButtonStyle.hover.textColor = new Color(0.93f, 0.93f, 0.93f, 1f);
        closeButtonStyle.active.textColor = new Color(0.93f, 0.93f, 0.93f, 1f);
    }

    private static Texture2D CreateSolidTexture(Color color)
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private static Texture2D CreateCapsuleTexture(int width, int height, Color color)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float radius = height * 0.5f;
        float halfWidth = width * 0.5f;
        float halfHeight = height * 0.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - halfWidth) - (halfWidth - radius), 0f);
                float dy = y + 0.5f - halfHeight;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                var pixel = color;
                pixel.a *= alpha;
                texture.SetPixel(x, y, pixel);
            }
        }

        texture.Apply();
        return texture;
    }

    private static Texture2D CreateCircleTexture(int size, Color color)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float radius = size * 0.5f - 1f;
        float center = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                var pixel = color;
                pixel.a = alpha;
                texture.SetPixel(x, y, pixel);
            }
        }

        texture.Apply();
        return texture;
    }
}
