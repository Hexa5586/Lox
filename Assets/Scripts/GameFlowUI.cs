using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class GameFlowUI : MonoBehaviour
{
    private const string MainMenuSceneName = "Main";
    private static readonly Color TimerColor = new Color(0x99 / 255f, 0x99 / 255f, 0x99 / 255f, 1f);
    private static readonly Color DialogTitleColor = new Color(0.93f, 0.93f, 0.93f, 1f);
    private static readonly KeyCode[] CheatSequence =
    {
        KeyCode.UpArrow,
        KeyCode.UpArrow,
        KeyCode.DownArrow,
        KeyCode.DownArrow,
        KeyCode.LeftArrow,
        KeyCode.RightArrow,
        KeyCode.LeftArrow,
        KeyCode.RightArrow,
        KeyCode.B,
        KeyCode.A,
        KeyCode.B,
        KeyCode.A
    };

    private Font uiFont;
    private Texture2D buttonNormal;
    private Texture2D buttonHover;
    private Texture2D buttonActive;
    private Texture2D modalBackground;
    private Texture2D overlay;
    private Texture2D restartIcon;
    private Texture2D exitIcon;
    private Texture2D pauseIcon;
    private Texture2D settingsIcon;
    private Texture2D resumeIcon;

    private GUIStyle timerStyle;
    private GUIStyle restartButtonStyle;
    private GUIStyle dialogTitleStyle;
    private GUIStyle dialogTimeStyle;
    private GUIStyle dialogButtonStyle;

    private DeviceConfigLoader loader;

    public static GameFlowUI Instance { get; private set; }

    private bool waitingForStart = true;
    private bool timerRunning;
    private bool solved;
    private bool dialogOpen;
    private bool restartPending;
    private bool pauseMenuOpen;
    private bool exitDialogOpen;
    private bool quitPending;
    private int cheatStep;
    private float elapsed;
    private float finalTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (FindObjectOfType<GameFlowUI>() != null)
        {
            return;
        }

        new GameObject("GameFlowUI").AddComponent<GameFlowUI>();
    }

    private void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);

        buttonNormal = CreateSolidTexture(new Color(0.13f, 0.13f, 0.13f, 0.88f));
        buttonHover = CreateSolidTexture(new Color(0.22f, 0.22f, 0.22f, 0.95f));
        buttonActive = CreateSolidTexture(new Color(0.30f, 0.30f, 0.30f, 1f));
        modalBackground = CreateSolidTexture(new Color(0.08f, 0.08f, 0.08f, 0.96f));
        overlay = CreateSolidTexture(new Color(0f, 0f, 0f, 0.55f));
        restartIcon = LoadIcon("Icons/Restart");
        exitIcon = LoadIcon("Icons/Exit");
        pauseIcon = LoadIcon("Icons/Pause");
        settingsIcon = LoadIcon("Icons/Settings");
        resumeIcon = LoadIcon("Icons/Resume");

        uiFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "SimHei", "Arial" },
            28);

        if (uiFont == null)
        {
            uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        timerStyle = CreateLabelStyle(TextAnchor.MiddleRight, TimerColor);
        dialogTitleStyle = CreateLabelStyle(TextAnchor.MiddleCenter, DialogTitleColor);
        dialogTimeStyle = CreateLabelStyle(TextAnchor.MiddleCenter, TimerColor);
        restartButtonStyle = CreateButtonStyle(TextAnchor.MiddleCenter, TimerColor);
        restartButtonStyle.normal.background = null;
        restartButtonStyle.hover.background = null;
        restartButtonStyle.active.background = null;
        restartButtonStyle.focused.background = null;
        dialogButtonStyle = CreateButtonStyle(TextAnchor.MiddleCenter, TimerColor);

        SceneManager.sceneLoaded += OnSceneLoaded;
        ResetRun();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResetRun();
    }

    private void ResetRun()
    {
        loader = FindObjectOfType<DeviceConfigLoader>();
        waitingForStart = true;
        timerRunning = false;
        solved = false;
        dialogOpen = false;
        restartPending = false;
        pauseMenuOpen = false;
        exitDialogOpen = false;
        quitPending = false;
        cheatStep = 0;
        elapsed = 0f;
        finalTime = 0f;
    }

    private void Update()
    {
        if (IsMenuScene())
        {
            return;
        }

        if (quitPending)
        {
            quitPending = false;
            QuitGame();
            return;
        }

        if (restartPending)
        {
            restartPending = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        CheckCheatSequence();

        if (solved)
        {
            return;
        }

        if (!timerRunning && waitingForStart && !exitDialogOpen && Input.anyKeyDown)
        {
            waitingForStart = false;
            timerRunning = true;
            elapsed = 0f;
        }

        if (timerRunning)
        {
            elapsed += Time.unscaledDeltaTime;
        }

        if (IsPuzzleSolved())
        {
            solved = true;
            timerRunning = false;
            waitingForStart = false;
            finalTime = elapsed;
        }
    }

    private void CheckCheatSequence()
    {
        if (!Input.anyKeyDown)
        {
            return;
        }

        KeyCode expected = CheatSequence[cheatStep];

        if (Input.GetKeyDown(expected))
        {
            if (AdvanceCheatSequence(expected))
            {
                ActivateCheat();
            }

            return;
        }

        if (Input.GetKeyDown(CheatSequence[0]))
        {
            if (AdvanceCheatSequence(CheatSequence[0]))
            {
                ActivateCheat();
            }

            return;
        }

        cheatStep = 0;
    }

    private bool AdvanceCheatSequence(KeyCode key)
    {
        if (key == CheatSequence[cheatStep])
        {
            cheatStep++;
        }
        else
        {
            cheatStep = key == CheatSequence[0] ? 1 : 0;
        }

        if (cheatStep < CheatSequence.Length)
        {
            return false;
        }

        cheatStep = 0;
        return true;
    }

    private void ActivateCheat()
    {
        if (loader == null)
        {
            loader = FindObjectOfType<DeviceConfigLoader>();
        }

        if (loader != null && loader.GoalLamps != null)
        {
            for (int i = 0; i < loader.GoalLamps.Length; i++)
            {
                TopLockLamp lamp = loader.GoalLamps[i];

                if (lamp != null)
                {
                    lamp.SetLit(false);
                }
            }
        }

        solved = true;
        waitingForStart = false;
        timerRunning = false;
        finalTime = elapsed;
        Debug.Log("[GameFlowUI] Cheat code accepted: goal lamps extinguished and TOUCH enabled.");
    }

    private bool IsPuzzleSolved()
    {
        if (loader == null)
        {
            loader = FindObjectOfType<DeviceConfigLoader>();
        }

        if (loader == null || !loader.IsBuilt)
        {
            return false;
        }

        TopLockLamp[] lamps = loader.GoalLamps;

        if (lamps == null || lamps.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < lamps.Length; i++)
        {
            TopLockLamp lamp = lamps[i];

            if (lamp == null || lamp.IsLit)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsMenuScene()
    {
        return SceneManager.GetActiveScene().name == MainMenuSceneName;
    }

    private void OnGUI()
    {
        if (IsMenuScene())
        {
            return;
        }

        GUI.depth = -110;

        float scale = Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);

        if (exitDialogOpen)
        {
            DrawExitDialog(scale);
            return;
        }

        if (pauseMenuOpen)
        {
            DrawPauseMenu(scale);
            return;
        }

        DrawTopBar(scale);

        if (dialogOpen)
        {
            DrawDialog(scale);
        }
    }

    private void DrawTopBar(float scale)
    {
        float margin = 24f * scale;
        float barHeight = 44f * scale;
        float timerFontSize = 28f * scale;
        float timerWidth = 320f * scale;

        timerStyle.fontSize = Mathf.RoundToInt(timerFontSize);
        var timerRect = new Rect(
            Screen.width - margin - timerWidth,
            margin,
            timerWidth,
            barHeight);
        GUI.Label(timerRect, FormatTime(CurrentTime), timerStyle);

        restartButtonStyle.fontSize = Mathf.RoundToInt(20f * scale);
        var pauseRect = new Rect(margin, margin, barHeight, barHeight);

        if (GUI.Button(pauseRect, GUIContent.none, restartButtonStyle))
        {
            pauseMenuOpen = true;
        }

        float iconSize = 34f * scale;
        DrawTexture(
            new Rect(
                pauseRect.center.x - iconSize * 0.5f,
                pauseRect.center.y - iconSize * 0.5f,
                iconSize,
                iconSize),
            pauseIcon);
    }

    private void DrawPauseMenu(float scale)
    {
        GUI.DrawTexture(
            new Rect(0f, 0f, Screen.width, Screen.height),
            overlay);

        float buttonSize = 100f * scale;
        float buttonGap = 32f * scale;
        float padding = 40f * scale;

        float maxPanelWidth = Screen.width - 40f * scale;
        if (buttonSize * 4f + buttonGap * 3f + padding * 2f > maxPanelWidth)
        {
            float fittedWidth = Mathf.Max(0f, maxPanelWidth - padding * 2f - buttonGap * 3f);
            buttonSize = fittedWidth * 0.25f;
        }

        float panelWidth = buttonSize * 4f + buttonGap * 3f + padding * 2f;
        float panelHeight = buttonSize + padding * 2f;
        var panel = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);

        GUI.DrawTexture(panel, modalBackground);

        float buttonY = panel.y + padding;
        float x = panel.x + padding;

        var exitRect = new Rect(x, buttonY, buttonSize, buttonSize);
        if (GUI.Button(exitRect, GUIContent.none, restartButtonStyle))
        {
            exitDialogOpen = true;
        }
        DrawTexture(exitRect, exitIcon);

        x = exitRect.xMax + buttonGap;
        var restartRect = new Rect(x, buttonY, buttonSize, buttonSize);
        if (GUI.Button(restartRect, GUIContent.none, restartButtonStyle))
        {
            RequestRestart();
        }
        DrawTexture(restartRect, restartIcon);

        x = restartRect.xMax + buttonGap;
        var settingsRect = new Rect(x, buttonY, buttonSize, buttonSize);
        if (GUI.Button(settingsRect, GUIContent.none, restartButtonStyle))
        {
            // Placeholder: settings panel is not implemented yet.
        }
        DrawTexture(settingsRect, settingsIcon);

        x = settingsRect.xMax + buttonGap;
        var resumeRect = new Rect(x, buttonY, buttonSize, buttonSize);
        if (GUI.Button(resumeRect, GUIContent.none, restartButtonStyle))
        {
            pauseMenuOpen = false;
        }
        DrawTexture(resumeRect, resumeIcon);
    }

    private void DrawDialog(float scale)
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
            "你赢了！",
            dialogTitleStyle);

        dialogTimeStyle.fontSize = Mathf.RoundToInt(28f * scale);
        GUI.Label(
            new Rect(panel.x + 20f * scale, panel.y + 130f * scale, panel.width - 40f * scale, 48f * scale),
            "时间  " + FormatTime(finalTime),
            dialogTimeStyle);

        dialogButtonStyle.fontSize = Mathf.RoundToInt(22f * scale);
        var confirmRect = new Rect(
            panel.x + (panel.width - 180f * scale) * 0.5f,
            panel.yMax - 78f * scale,
            180f * scale,
            48f * scale);

        if (GUI.Button(confirmRect, "确定", dialogButtonStyle))
        {
            RequestRestart();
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

        dialogTimeStyle.fontSize = Mathf.RoundToInt(28f * scale);
        GUI.Label(
            new Rect(panel.x + 20f * scale, panel.y + 130f * scale, panel.width - 40f * scale, 48f * scale),
            "确定要退出游戏吗？",
            dialogTimeStyle);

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

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ShowWinDialog()
    {
        if (solved)
        {
            dialogOpen = true;
        }
    }

    private void RequestRestart()
    {
        if (restartPending)
        {
            return;
        }

        restartPending = true;
        pauseMenuOpen = false;
        exitDialogOpen = false;
        waitingForStart = true;
        timerRunning = false;
        solved = false;
        dialogOpen = false;
        elapsed = 0f;
        finalTime = 0f;
    }

    private float CurrentTime => solved ? finalTime : elapsed;

    private static string FormatTime(float seconds)
    {
        if (seconds < 0f)
        {
            seconds = 0f;
        }

        int totalHundredths = Mathf.FloorToInt(seconds * 100f);
        int minutes = totalHundredths / 6000;
        int wholeSeconds = totalHundredths / 100 % 60;
        int hundredths = totalHundredths % 100;
        return $"{minutes:00}:{wholeSeconds:00}.{hundredths:00}";
    }

    private GUIStyle CreateLabelStyle(TextAnchor alignment, Color color)
    {
        var style = new GUIStyle
        {
            font = uiFont,
            fontStyle = FontStyle.Bold,
            alignment = alignment,
            wordWrap = false,
            richText = false
        };
        style.normal.textColor = color;
        return style;
    }

    private GUIStyle CreateButtonStyle(TextAnchor alignment, Color color)
    {
        var style = new GUIStyle
        {
            font = uiFont,
            fontStyle = FontStyle.Bold,
            alignment = alignment,
            wordWrap = false,
            richText = false,
            padding = new RectOffset(8, 8, 4, 4)
        };
        style.normal.background = buttonNormal;
        style.hover.background = buttonHover;
        style.active.background = buttonActive;
        style.focused.background = buttonNormal;
        style.normal.textColor = color;
        style.hover.textColor = Color.Lerp(color, Color.white, 0.35f);
        style.active.textColor = Color.white;
        style.focused.textColor = color;
        return style;
    }

    private static void DrawTexture(Rect rect, Texture2D texture)
    {
        if (texture != null)
        {
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
        }
    }

    private static Texture2D LoadIcon(string path)
    {
        var texture = Resources.Load<Texture2D>(path);

        if (texture == null)
        {
            Debug.LogWarning($"[GameFlowUI] Icon not found: Resources/{path}");
        }

        return texture;
    }

    private static Texture2D CreateSolidTexture(Color color)
    {
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
}
