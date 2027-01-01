using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class MainMenuUI : MonoBehaviour
{
    private const string LogoResourcePath = "Textures/LoxLogo";
    private const string SettingsResourcePath = "Icons/Settings";
    private const string LevelSelectResourcePath = "Icons/Resume";
    private const string ExitResourcePath = "Icons/Exit";
    private const string LevelSceneName = "Level01";
    private const string CopyrightText = "© 2026, Hoshi-Inori";
    private const string MiSansAttributionText = "Uses MiSans Fonts by Xiaomi Inc.";

    private static readonly Color DialogTitleColor = new Color(0.93f, 0.93f, 0.93f, 1f);
    private static readonly Color DialogTextColor = new Color(0.70f, 0.70f, 0.70f, 1f);
    private static readonly Color FooterColor = new Color(0.47f, 0.47f, 0.47f, 0.95f);

    [SerializeField] private Texture2D backgroundTexture;
    [SerializeField] private float backgroundScrollCycleSeconds = 90f;
    [SerializeField] private float backgroundVignetteStart = 0.35f;
    [SerializeField] private float backgroundVignetteStrength = 0.75f;

    private Texture2D loxLogo;
    private Texture2D settingsIcon;
    private Texture2D levelSelectIcon;
    private Texture2D exitIcon;

    private Texture2D buttonNormal;
    private Texture2D buttonHover;
    private Texture2D buttonActive;
    private Texture2D modalBackground;
    private Texture2D overlay;

    private GUIStyle buttonStyle;
    private GUIStyle dialogTitleStyle;
    private GUIStyle dialogMessageStyle;
    private GUIStyle dialogButtonStyle;
    private GUIStyle footerStyle;

    private bool exitDialogOpen;
    private bool quitPending;
    private bool settingsOpen;

    private void Awake()
    {
        loxLogo = Resources.Load<Texture2D>(LogoResourcePath);
        settingsIcon = Resources.Load<Texture2D>(SettingsResourcePath);
        levelSelectIcon = Resources.Load<Texture2D>(LevelSelectResourcePath);
        exitIcon = Resources.Load<Texture2D>(ExitResourcePath);

        if (loxLogo == null)
        {
            Debug.LogWarning($"[MainMenuUI] Logo not found: Resources/{LogoResourcePath}");
        }

        buttonNormal = CreateSolidTexture(new Color(0.13f, 0.13f, 0.13f, 0.88f));
        buttonHover = CreateSolidTexture(new Color(0.22f, 0.22f, 0.22f, 0.95f));
        buttonActive = CreateSolidTexture(new Color(0.30f, 0.30f, 0.30f, 1f));
        modalBackground = CreateSolidTexture(new Color(0.08f, 0.08f, 0.08f, 0.96f));
        overlay = CreateSolidTexture(new Color(0f, 0f, 0f, 0.55f));

        Font font = UiFont.Get();

        buttonStyle = new GUIStyle();
        buttonStyle.normal.background = null;
        buttonStyle.hover.background = null;
        buttonStyle.active.background = null;
        buttonStyle.focused.background = null;
        dialogTitleStyle = CreateLabelStyle(font, TextAnchor.MiddleCenter, DialogTitleColor);
        dialogMessageStyle = CreateLabelStyle(font, TextAnchor.MiddleCenter, DialogTextColor);
        dialogButtonStyle = CreateLabelStyle(font, TextAnchor.MiddleCenter, DialogTitleColor);
        dialogButtonStyle.normal.background = buttonNormal;
        dialogButtonStyle.hover.background = buttonHover;
        dialogButtonStyle.active.background = buttonActive;
        dialogButtonStyle.padding = new RectOffset(8, 8, 4, 4);
        footerStyle = CreateLabelStyle(font, TextAnchor.MiddleRight, FooterColor);
    }

    private void Start()
    {
        LevelBackgroundScroller.ConfigureLevelBackground(
            backgroundTexture,
            backgroundScrollCycleSeconds,
            backgroundVignetteStart,
            backgroundVignetteStrength);
    }

    private void Update()
    {
        if (!quitPending)
        {
            return;
        }

        quitPending = false;
        QuitGame();
    }

    private void OnGUI()
    {
        GUI.depth = -110;

        float scale = Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);

        if (settingsOpen)
        {
            settingsOpen = SettingsPanel.Draw(scale, settingsOpen);
            return;
        }

        DrawLogo(scale);
        DrawMenuButtons(scale);
        DrawFooter(scale);

        if (exitDialogOpen)
        {
            DrawExitDialog(scale);
        }
    }

    private void DrawFooter(float scale)
    {
        float margin = 24f * scale;
        float bottomMargin = 14f * scale;
        float lineHeight = 17f * scale;
        float width = Mathf.Min(420f * scale, Screen.width - margin * 2f);
        footerStyle.fontSize = Mathf.RoundToInt(13f * scale);

        var attributionRect = new Rect(
            Screen.width - margin - width,
            Screen.height - bottomMargin - lineHeight,
            width,
            lineHeight);
        var copyrightRect = new Rect(
            attributionRect.x,
            attributionRect.y - lineHeight,
            width,
            lineHeight);

        GUI.Label(copyrightRect, CopyrightText, footerStyle);
        GUI.Label(attributionRect, MiSansAttributionText, footerStyle);
    }

    private void DrawLogo(float scale)
    {
        if (loxLogo == null)
        {
            return;
        }

        float width = 340f * scale;
        float height = width * loxLogo.height / Mathf.Max(1, loxLogo.width);
        Vector2 center = NormalizedPosition(0.5f, 7f / 24f);
        var rect = new Rect(
            center.x - width * 0.5f,
            center.y - height * 0.5f,
            width,
            height);

        GUI.DrawTexture(rect, loxLogo, ScaleMode.ScaleToFit, true);
    }

    private void DrawMenuButtons(float scale)
    {
        float buttonSize = 140f * scale;
        const float buttonY = 4f / 5f;

        Rect settingsRect = ButtonRect(5f / 12f, buttonY, buttonSize);

        if (Button.Draw(settingsRect, settingsIcon, buttonStyle))
        {
            settingsOpen = true;
        }

        Rect levelSelectRect = ButtonRect(0.5f, buttonY, buttonSize);

        if (Button.Draw(levelSelectRect, levelSelectIcon, buttonStyle))
        {
            SceneManager.LoadScene(LevelSceneName);
        }

        Rect exitRect = ButtonRect(7f / 12f, buttonY, buttonSize);

        if (Button.Draw(exitRect, exitIcon, buttonStyle))
        {
            exitDialogOpen = true;
        }
    }

    private void DrawExitDialog(float scale)
    {
        GUI.DrawTexture(
            new Rect(0f, 0f, Screen.width, Screen.height),
            overlay);

        float width = Mathf.Min(560f * scale, Screen.width - 80f * scale);
        float height = Mathf.Min(320f * scale, Screen.height - 80f * scale);
        var panel = new Rect(
            (Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f,
            width,
            height);

        GUI.DrawTexture(panel, modalBackground);

        dialogTitleStyle.fontSize = Mathf.RoundToInt(42f * scale);
        GUI.Label(
            new Rect(panel.x + 20f * scale, panel.y + 42f * scale, panel.width - 40f * scale, 64f * scale),
            "退出游戏？",
            dialogTitleStyle);

        dialogMessageStyle.fontSize = Mathf.RoundToInt(28f * scale);
        GUI.Label(
            new Rect(panel.x + 20f * scale, panel.y + 130f * scale, panel.width - 40f * scale, 48f * scale),
            "确定要退出游戏吗？",
            dialogMessageStyle);

        dialogButtonStyle.fontSize = Mathf.RoundToInt(22f * scale);

        float buttonWidth = 180f * scale;
        float buttonHeight = 48f * scale;
        float buttonGap = 24f * scale;
        float buttonsWidth = buttonWidth * 2f + buttonGap;
        float buttonsX = panel.x + (panel.width - buttonsWidth) * 0.5f;
        float buttonsY = panel.yMax - 78f * scale;

        var quitRect = new Rect(buttonsX, buttonsY, buttonWidth, buttonHeight);

        if (GUI.Button(quitRect, "退出", dialogButtonStyle))
        {
            quitPending = true;
        }

        var cancelRect = new Rect(
            quitRect.xMax + buttonGap,
            buttonsY,
            buttonWidth,
            buttonHeight);

        if (GUI.Button(cancelRect, "取消", dialogButtonStyle))
        {
            exitDialogOpen = false;
        }
    }

    private static Rect ButtonRect(float normalizedX, float normalizedY, float size)
    {
        Vector2 center = NormalizedPosition(normalizedX, normalizedY);
        return new Rect(
            center.x - size * 0.5f,
            center.y - size * 0.5f,
            size,
            size);
    }

    private static Vector2 NormalizedPosition(float normalizedX, float normalizedY)
    {
        return new Vector2(normalizedX * Screen.width, normalizedY * Screen.height);
    }

    private static GUIStyle CreateLabelStyle(Font font, TextAnchor alignment, Color color)
    {
        var style = new GUIStyle
        {
            font = font,
            fontStyle = FontStyle.Normal,
            alignment = alignment,
            wordWrap = false,
            richText = false
        };
        style.normal.textColor = color;
        return style;
    }

    private static Texture2D CreateSolidTexture(Color color)
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
