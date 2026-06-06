using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class DroneHUD : MonoBehaviour
{
    public DroneController drone;
    public DroneCamera droneCamera;
    public DroneSettings settings;
    public DroneMagnet droneMagnet;

    private GUIStyle styleControls;
    private GUIStyle styleModeCenter;
    private GUIStyle styleSettingsBtn;
    private GUIStyle styleWindow;
    private GUIStyle styleSectionHeader;
    private GUIStyle styleModeBtn;
    private GUIStyle styleModeBtnSelected;

    private bool settingsOpen = false;
    private bool controlSectionOpen = true;

    private Rect windowRect = new Rect(0, 0, 320, 0);

    void Update()
    {
        var kb = Keyboard.current;
        var gamepad = Gamepad.current;

        bool restart = false;
        if (kb != null && kb.rKey.wasPressedThisFrame) restart = true;
        if (gamepad != null && gamepad.selectButton.wasPressedThisFrame) restart = true;

        if (restart)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnGUI()
    {
        if (drone == null) return;

        InitStyles();

        DrawTelemetryAndControls();
        DrawCameraModeLabel();
        DrawMagnetStatus();
        DrawSettingsButton();

        if (settingsOpen)
        {
            if (windowRect.x == 0 && windowRect.y == 0)
            {
                windowRect.x = (Screen.width - windowRect.width) * 0.5f;
                windowRect.y = (Screen.height - 300f) * 0.5f;
            }
            windowRect = GUI.Window(42, windowRect, DrawSettingsWindow, "");
        }
    }

    void InitStyles()
    {
        if (styleControls == null)
        {
            styleControls = new GUIStyle(GUI.skin.label);
            styleControls.fontSize = 18;
            styleControls.normal.textColor = Color.white;
        }

        if (styleModeCenter == null)
        {
            styleModeCenter = new GUIStyle(GUI.skin.label);
            styleModeCenter.fontSize = 20;
            styleModeCenter.fontStyle = FontStyle.Bold;
            styleModeCenter.alignment = TextAnchor.UpperCenter;
            styleModeCenter.normal.textColor = Color.white;
        }

        if (styleSettingsBtn == null)
        {
            styleSettingsBtn = new GUIStyle(GUI.skin.button);
            styleSettingsBtn.fontSize = 20;
            styleSettingsBtn.normal.textColor = Color.white;
        }

        if (styleWindow == null)
        {
            styleWindow = new GUIStyle(GUI.skin.window);
            styleWindow.fontSize = 16;
            styleWindow.normal.textColor = Color.white;
        }

        if (styleSectionHeader == null)
        {
            styleSectionHeader = new GUIStyle(GUI.skin.button);
            styleSectionHeader.fontSize = 16;
            styleSectionHeader.fontStyle = FontStyle.Bold;
            styleSectionHeader.alignment = TextAnchor.MiddleLeft;
            styleSectionHeader.normal.textColor = Color.white;
        }

        if (styleModeBtn == null)
        {
            styleModeBtn = new GUIStyle(GUI.skin.button);
            styleModeBtn.fontSize = 15;
            styleModeBtn.normal.textColor = Color.white;
        }

        if (styleModeBtnSelected == null)
        {
            styleModeBtnSelected = new GUIStyle(GUI.skin.button);
            styleModeBtnSelected.fontSize = 15;
            styleModeBtnSelected.normal.textColor = Color.white;

            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, new Color(1f, 0.55f, 0f, 0.3f));
            tex.Apply();
            styleModeBtnSelected.normal.background = tex;
        }
    }

    void DrawTelemetryAndControls()
    {
        float throttlePct = drone.GetThrottle() * 100f;
        float altitude = drone.GetAltitude() - 0.6f;
        float speed = drone.GetVelocity().magnitude;

        bool isFPV = droneCamera != null && droneCamera.isFirstPerson;
        bool useKb = settings == null || settings.inputMode == InputMode.Keyboard;
        bool useGp = settings == null || settings.inputMode == InputMode.Gamepad;

        string fpvControls = isFPV
            ? "[↑ / ↓]              Camera tilt\n" +
              "[M]                  Reset camera tilt\n"
            : "";

        string gpFpvControls = isFPV && useGp
            ? "[D-Pad ↑↓]         Camera tilt\n" +
              "[R.Bumper]          Reset camera tilt\n"
            : "";

        string kbSection = useKb
            ? $"[Space / Shift]      Thrust ▲▼\n" +
              $"[W / S]              Pitch\n" +
              $"[A / D]              Roll\n" +
              $"[Q / E]              Yaw\n" +
              $"[T]                  Magnet\n" +
              $"[V]                  Camera mode\n" +
              fpvControls +
              $"[R]                  Restart\n"
            : "";

        string gpSection = useGp
            ? $"[L.Stick ↑↓]       Thrust\n" +
              $"[L.Stick ←→]       Yaw\n" +
              $"[R.Stick ↑↓]       Pitch\n" +
              $"[R.Stick ←→]       Roll\n" +
              $"[L.Trigger]         Magnet\n" +
              $"[R.Trigger]         Camera mode\n" +
              gpFpvControls +
              $"[Back]               Restart\n"
            : "";

        string separator = (useKb && useGp) ? "\n" : "";

        string info =
            $"Thrust:      {throttlePct:F0}%\n" +
            $"Altitude:   {altitude:F1} m\n" +
            $"Speed: {speed:F1} m/s\n\n" +
            kbSection +
            separator +
            gpSection;

        GUI.color = Color.black;
        GUI.Label(new Rect(21, 21, 340, 560), info, styleControls);
        GUI.color = Color.white;
        GUI.Label(new Rect(20, 20, 340, 560), info, styleControls);
    }

    // ── Статус магнита (правый нижний угол) ───────────────────────
    void DrawMagnetStatus()
    {
        if (droneMagnet == null) return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 18;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.LowerRight;

        bool magnetOn = droneMagnet.IsMagnetOn;
        bool hasObject = droneMagnet.HasObject;

        string statusText;
        if (!magnetOn)
            statusText = "Magnet: OFF";
        else if (hasObject)
            statusText = $"Magnet: ON  |  Carrying object ({droneMagnet.AttachedMass:F1} kg)";
        else
            statusText = "Magnet: ON";

        Color statusColor = !magnetOn ? Color.gray :
                            hasObject ? Color.green :
                                        new Color(1f, 0.6f, 0f);

        float w = 500f;
        float h = 30f;
        float posX = Screen.width - w - 12f;
        float posY = Screen.height - h - 12f;

        style.normal.textColor = Color.black;
        GUI.Label(new Rect(posX + 1, posY + 1, w, h), statusText, style);
        style.normal.textColor = statusColor;
        GUI.Label(new Rect(posX, posY, w, h), statusText, style);
    }

    void DrawCameraModeLabel()
    {
        bool isFPV = droneCamera != null && droneCamera.isFirstPerson;
        string modeText = isFPV ? "FPV mode" : "Third person view mode";

        float labelWidth = 400f;
        float labelHeight = 30f;
        float posX = (Screen.width - labelWidth) * 0.5f;
        float posY = 20f;

        GUI.color = Color.black;
        GUI.Label(new Rect(posX + 1, posY + 1, labelWidth, labelHeight),
                  modeText, styleModeCenter);
        GUI.color = Color.white;
        GUI.Label(new Rect(posX, posY, labelWidth, labelHeight),
                  modeText, styleModeCenter);

        if (isFPV && droneCamera != null)
        {
            float tilt = -droneCamera.CameraTiltAngle;
            string angleText = $"Camera angle: {tilt:F0}°";
            float anglePosY = posY + labelHeight + 4f;

            GUI.color = Color.black;
            GUI.Label(new Rect(posX + 1, anglePosY + 1, labelWidth, labelHeight),
                      angleText, styleModeCenter);
            GUI.color = Color.white;
            GUI.Label(new Rect(posX, anglePosY, labelWidth, labelHeight),
                      angleText, styleModeCenter);
        }
    }

    void DrawSettingsButton()
    {
        float btnSize = 40f;
        float margin = 12f;
        Rect btnRect = new Rect(Screen.width - btnSize - margin, margin, btnSize, btnSize);

        GUI.color = Color.white;
        if (GUI.Button(btnRect, "⚙", styleSettingsBtn))
        {
            settingsOpen = !settingsOpen;
            if (settingsOpen) { windowRect.x = 0; windowRect.y = 0; }
        }
    }

    void DrawSettingsWindow(int id)
    {
        float padding = 12f;
        float y = 28f;
        float w = windowRect.width - padding * 2f;

        GUI.color = Color.white;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 17;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = Color.white;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(padding, 4f, w, 22f), "Settings", titleStyle);

        GUIStyle closeStyle = new GUIStyle(GUI.skin.button);
        closeStyle.fontSize = 16;
        closeStyle.normal.textColor = Color.white;
        if (GUI.Button(new Rect(windowRect.width - 28f, 4f, 22f, 22f), "✕", closeStyle))
            settingsOpen = false;

        string arrow = controlSectionOpen ? "▼" : "▶";
        if (GUI.Button(new Rect(padding, y, w, 30f),
                       $" {arrow}  Control configuration", styleSectionHeader))
            controlSectionOpen = !controlSectionOpen;

        y += 34f;

        if (controlSectionOpen && settings != null)
        {
            float btnW = (w - 8f) * 0.5f;

            bool kbSelected = settings.inputMode == InputMode.Keyboard;
            bool gpSelected = settings.inputMode == InputMode.Gamepad;

            if (kbSelected) DrawOrangeBorder(new Rect(padding, y, btnW, 44f));
            if (gpSelected) DrawOrangeBorder(new Rect(padding + btnW + 8f, y, btnW, 44f));

            if (GUI.Button(new Rect(padding, y, btnW, 44f), "⌨  Keyboard",
                           kbSelected ? styleModeBtnSelected : styleModeBtn))
                settings.inputMode = InputMode.Keyboard;

            if (GUI.Button(new Rect(padding + btnW + 8f, y, btnW, 44f), "🎮  Gamepad",
                           gpSelected ? styleModeBtnSelected : styleModeBtn))
                settings.inputMode = InputMode.Gamepad;

            y += 52f;
        }

        windowRect.height = y + padding;
        GUI.DragWindow(new Rect(0, 0, windowRect.width, 28f));
    }

    void DrawOrangeBorder(Rect rect)
    {
        float t = 2f;
        Color orange = new Color(1f, 0.55f, 0f, 1f);
        GUI.color = orange;

        Texture2D tex = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, t), tex);
        GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - t, rect.width, t), tex);
        GUI.DrawTexture(new Rect(rect.x, rect.y, t, rect.height), tex);
        GUI.DrawTexture(new Rect(rect.x + rect.width - t, rect.y, t, rect.height), tex);

        GUI.color = Color.white;
    }
}