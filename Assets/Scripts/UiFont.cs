using UnityEngine;

public static class UiFont
{
    private const string FontResourcePath = "Fonts/MiSans-Semibold";
    private const string TimerFontResourcePath = "Fonts/NotoSansMono-SemiBold";

    private static Font font;
    private static Font timerFont;

    public static Font Get()
    {
        if (font != null)
        {
            return font;
        }

        font = Resources.Load<Font>(FontResourcePath);

        if (font == null)
        {
            font = Font.CreateDynamicFontFromOSFont(
                new[] { "MiSans Semibold", "MiSans", "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" },
                28);
        }

        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        return font;
    }

    public static Font GetTimer()
    {
        if (timerFont != null)
        {
            return timerFont;
        }

        timerFont = Resources.Load<Font>(TimerFontResourcePath);

        if (timerFont == null)
        {
            timerFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Noto Sans Mono", "Consolas", "Courier New" },
                28);
        }

        if (timerFont == null)
        {
            timerFont = Get();
        }

        return timerFont;
    }
}
