using UnityEngine;

[DisallowMultipleComponent]
public class DeviceInfoUI : MonoBehaviour
{
    private static readonly Color TitleColor = new Color(0.90f, 0.90f, 0.90f, 1f);
    private static readonly Color DescriptionColor = new Color(0.70f, 0.70f, 0.70f, 1f);
    private static readonly Color RecipeColor = new Color(0.80f, 0.80f, 0.80f, 1f);

    private const float PanelWidth = 352.5f;
    private const float PanelPadding = 18f;
    private const float SectionGap = 12f;
    private const float ColorBlockGap = 7f;

    private GUIStyle titleStyle;
    private GUIStyle descriptionStyle;
    private GUIStyle recipeStyle;
    private GUIStyle colorStyle;
    private Texture2D background;
    private Texture2D colorDot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (FindObjectOfType<DeviceInfoUI>() != null)
        {
            return;
        }

        new GameObject("DeviceInfoUI").AddComponent<DeviceInfoUI>();
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);

        background = CreateSolidTexture(new Color(0f, 0f, 0f, 0.72f));
        colorDot = CreateCircleTexture(32);

        Font font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "SimHei", "Arial" },
            20);

        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        titleStyle = CreateStyle(font, TitleColor, TextAnchor.UpperLeft, FontStyle.Bold);
        descriptionStyle = CreateStyle(font, DescriptionColor, TextAnchor.UpperLeft, FontStyle.Normal);
        descriptionStyle.wordWrap = true;
        recipeStyle = CreateStyle(font, RecipeColor, TextAnchor.MiddleLeft, FontStyle.Normal);
        colorStyle = CreateStyle(font, DescriptionColor, TextAnchor.MiddleLeft, FontStyle.Normal);
    }

    private void OnGUI()
    {
        Inspectable info = DeviceSelector.Instance != null
            ? DeviceSelector.Instance.SelectedInfo
            : null;

        if (info == null || string.IsNullOrEmpty(info.Title))
        {
            return;
        }

        GUI.depth = -100;

        float scale = Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);
        float margin = 24f * scale;
        float panelWidth = Mathf.Min(PanelWidth * scale, Screen.width - margin * 2f);
        float padding = PanelPadding * scale;
        float contentWidth = panelWidth - padding * 2f;
        float titleHeight = 38f * scale;
        float descriptionHeight = string.IsNullOrEmpty(info.Description)
            ? 0f
            : CalcWrappedHeight(descriptionStyle, info.Description, contentWidth, 21f * scale);
        float colorHeight = MeasureColorSection(info.ColorIds, 27f * scale, ColorBlockGap * scale);
        float panelHeight = padding * 2f + titleHeight;

        if (descriptionHeight > 0f)
        {
            panelHeight += SectionGap * scale + descriptionHeight;
        }

        if (colorHeight > 0f)
        {
            panelHeight += SectionGap * scale + colorHeight;
        }

        var panel = new Rect(
            Screen.width - margin - panelWidth,
            Screen.height - margin - panelHeight,
            panelWidth,
            panelHeight);

        GUI.DrawTexture(panel, background);

        titleStyle.fontSize = Mathf.RoundToInt(30f * scale);
        descriptionStyle.fontSize = Mathf.RoundToInt(21f * scale);
        recipeStyle.fontSize = Mathf.RoundToInt(19f * scale);
        colorStyle.fontSize = Mathf.RoundToInt(19f * scale);

        float x = panel.x + padding;
        float y = panel.y + padding;
        GUI.Label(new Rect(x, y, contentWidth, titleHeight), info.Title, titleStyle);
        y += titleHeight;

        if (descriptionHeight > 0f)
        {
            y += SectionGap * scale;
            GUI.Label(new Rect(x, y, contentWidth, descriptionHeight), info.Description, descriptionStyle);
            y += descriptionHeight;
        }

        if (colorHeight > 0f)
        {
            y += SectionGap * scale;
            DrawColorSection(info.ColorIds, x, y, 27f * scale, ColorBlockGap * scale);
        }
    }

    private void DrawColorSection(
        string[] colorIds,
        float x,
        float y,
        float lineHeight,
        float blockGap)
    {
        for (int i = 0; i < colorIds.Length; i++)
        {
            DrawRecipeRow(colorIds[i], x, y, lineHeight);
            y += lineHeight + blockGap;
        }
    }

    private void DrawRecipeRow(string colorId, float x, float y, float lineHeight)
    {
        string[] recipe = ColorCatalog.RecipeOf(colorId);
        float cursor = x;
        cursor += DrawColorChip(
            colorId,
            ColorCatalog.NameOf(colorId),
            cursor,
            y,
            lineHeight);

        if (recipe.Length <= 1)
        {
            return;
        }

        cursor += DrawOperator("=", cursor, y, lineHeight);

        for (int i = 0; i < recipe.Length; i++)
        {
            if (i > 0)
            {
                cursor += DrawOperator("+", cursor, y, lineHeight);
            }

            cursor += DrawColorChip(
                recipe[i],
                ColorCatalog.NameOf(recipe[i]),
                cursor,
                y,
                lineHeight);
        }
    }

    private float DrawColorChip(
        string colorId,
        string name,
        float x,
        float y,
        float lineHeight)
    {
        float unit = lineHeight / 27f;
        float dotSize = 16f * unit;
        float gap = 7f * unit;
        var dotRect = new Rect(x, y + (lineHeight - dotSize) * 0.5f, dotSize, dotSize);

        Color oldColor = GUI.color;
        GUI.color = ColorCatalog.DisplayColorOf(colorId);
        GUI.DrawTexture(dotRect, colorDot, ScaleMode.ScaleToFit, true);
        GUI.color = oldColor;

        float labelWidth = colorStyle.CalcSize(new GUIContent(name)).x;
        GUI.Label(
            new Rect(dotRect.xMax + gap, y, labelWidth, lineHeight),
            name,
            colorStyle);

        return dotRect.xMax + gap + labelWidth - x;
    }

    private float DrawOperator(string text, float x, float y, float lineHeight)
    {
        float unit = lineHeight / 27f;
        float padding = 7f * unit;
        float width = recipeStyle.CalcSize(new GUIContent(text)).x + padding * 2f;
        GUI.Label(new Rect(x + padding, y, width, lineHeight), text, recipeStyle);
        return width;
    }

    private static float MeasureColorSection(string[] colorIds, float lineHeight, float blockGap)
    {
        if (colorIds == null || colorIds.Length == 0)
        {
            return 0f;
        }

        return colorIds.Length * lineHeight + (colorIds.Length - 1) * blockGap;
    }

    private static float CalcWrappedHeight(
        GUIStyle style,
        string text,
        float width,
        float fontSize)
    {
        style.fontSize = Mathf.RoundToInt(fontSize);
        return style.CalcHeight(new GUIContent(text), width);
    }

    private static GUIStyle CreateStyle(
        Font font,
        Color color,
        TextAnchor alignment,
        FontStyle fontStyle)
    {
        var style = new GUIStyle
        {
            font = font,
            fontStyle = fontStyle,
            alignment = alignment,
            wordWrap = false,
            richText = false
        };
        style.normal.textColor = color;
        return style;
    }

    private static Texture2D CreateSolidTexture(Color color)
    {
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private static Texture2D CreateCircleTexture(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = (size - 1) * 0.5f;
        float radius = size * 0.5f - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.75f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        return texture;
    }
}
