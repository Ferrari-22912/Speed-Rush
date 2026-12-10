using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the menu / HUD screens (Canvas, texts, buttons) from code.
///
/// * In the Unity Editor, use  SpeedRush > Setup > Run Full Setup  once: it calls BuildForScene() for every scene and
///   SAVES the result, so every UI object is a normal editable object in the Hierarchy / Scene View.
/// * At runtime this class is only a safety net: if a scene has no UI saved in it, the UI is created when the scene loads.
///   A scene that already contains its UI is left untouched.
/// </summary>
public static class RuntimeUI
{
    /// <summary>Editor setup replaces this so that button clicks are stored in the scene (persistent listeners).</summary>
    public static System.Action<Button, UnityAction> ButtonWirer;

    static Font font;
    static readonly Color Accent = new Color(0.10f, 0.50f, 0.95f, 1f);
    static readonly Color Cyan = new Color(0.3f, 0.95f, 1f, 1f);
    static readonly Color PanelDark = new Color(0.03f, 0.05f, 0.10f, 0.92f);
    static readonly Color Backdrop = new Color(0.03f, 0.05f, 0.10f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
    }

    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        BuildForScene(scene.name);
    }

    /// <summary>Creates the UI for the given scene name if the scene does not contain it yet. Returns true if something was built.</summary>
    public static bool BuildForScene(string sceneName)
    {
        if (sceneName == "MainMenu") return BuildMainMenu();
        if (sceneName == "TrackSelection") return BuildTrackSelection();
        if (sceneName == "Results") return BuildResults();
        if (sceneName.StartsWith("Gameplay")) return BuildHud();
        return false;
    }

    // ------------------------------------------------------------------ helpers

    static Font GetFont()
    {
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return font;
    }

    static Canvas NewCanvas(string name)
    {
        GameObject go = new GameObject(name);
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
        return c;
    }

    static RectTransform Rect(string name, Transform parent, float x0, float y0, float x1, float y1)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(x0, y0);
        r.anchorMax = new Vector2(x1, y1);
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        return r;
    }

    static RectTransform Group(string name, Transform parent)
    {
        return Rect(name, parent, 0f, 0f, 1f, 1f);
    }

    static Image Panel(string name, Transform parent, float x0, float y0, float x1, float y1, Color color)
    {
        RectTransform r = Rect(name, parent, x0, y0, x1, y1);
        Image img = r.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static Text Label(string name, Transform parent, string text, int size, float x0, float y0, float x1, float y1, TextAnchor align, Color color)
    {
        RectTransform r = Rect(name, parent, x0, y0, x1, y1);
        Text t = r.gameObject.AddComponent<Text>();
        t.font = GetFont();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Button Btn(string name, Transform parent, string label, float x0, float y0, float x1, float y1, UnityAction action, int size)
    {
        RectTransform r = Rect(name, parent, x0, y0, x1, y1);
        Image img = r.gameObject.AddComponent<Image>();
        img.color = Accent;
        Button b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.75f, 0.9f, 1f, 1f);
        cb.pressedColor = new Color(0.55f, 0.6f, 0.75f, 1f);
        b.colors = cb;
        if (ButtonWirer != null) ButtonWirer(b, action); else b.onClick.AddListener(action);
        Label("Label", r, label, size, 0f, 0f, 1f, 1f, TextAnchor.MiddleCenter, Color.white);
        return b;
    }

    static void AddOutline(Text t)
    {
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.9f);
        o.effectDistance = new Vector2(2f, -2f);
    }

    // ------------------------------------------------------------------ MainMenu

    static bool BuildMainMenu()
    {
        if (Object.FindObjectOfType<MainMenuManager>() != null) return false;

        Canvas c = NewCanvas("Menu Canvas");
        Transform t = c.transform;
        MainMenuManager m = c.gameObject.AddComponent<MainMenuManager>();

        Panel("Background", t, 0f, 0f, 0.42f, 1f, new Color(0f, 0f, 0f, 0.35f));

        RectTransform main = Group("Main Panel", t);
        Label("Game Title", main, "SPEED RUSH", 110, 0.04f, 0.76f, 0.55f, 0.95f, TextAnchor.MiddleLeft, Color.white);
        Label("Subtitle", main, "3D ARCADE CAR RACING", 40, 0.04f, 0.69f, 0.55f, 0.77f, TextAnchor.MiddleLeft, Cyan);
        Btn("Play Button", main, "PLAY", 0.05f, 0.50f, 0.32f, 0.62f, m.Play, 52);
        Btn("Instructions Button", main, "INSTRUCTIONS", 0.05f, 0.36f, 0.32f, 0.48f, m.ShowInstructions, 44);
        Btn("Settings Button", main, "SETTINGS", 0.05f, 0.22f, 0.32f, 0.34f, m.ShowSettings, 44);
        Btn("Exit Button", main, "EXIT", 0.05f, 0.08f, 0.32f, 0.20f, m.ExitGame, 44);

        Image ip = Panel("Instructions Panel", t, 0.18f, 0.08f, 0.82f, 0.92f, PanelDark);
        Label("Instructions Title", ip.transform, "INSTRUCTIONS", 70, 0.05f, 0.84f, 0.95f, 0.97f, TextAnchor.MiddleCenter, Cyan);
        Label("Instructions Text", ip.transform,
            "W / Up Arrow - Accelerate\nS / Down Arrow - Brake / Reverse\nA, D / Left, Right - Steer\nSpace - Handbrake / Drift\nEsc - Pause\n\n" +
            "Complete 3 laps and pass every checkpoint in order.\nBarriers and cars damage your vehicle - zero health ends the race.\n" +
            "Collect green repair pickups to restore health.\nFinish in 1st place to win!",
            38, 0.06f, 0.20f, 0.94f, 0.84f, TextAnchor.UpperLeft, Color.white);
        Btn("Back Button", ip.transform, "BACK", 0.35f, 0.04f, 0.65f, 0.15f, m.Back, 44);

        Image sp = Panel("Settings Panel", t, 0.25f, 0.15f, 0.75f, 0.85f, PanelDark);
        Label("Settings Title", sp.transform, "SETTINGS", 70, 0.05f, 0.80f, 0.95f, 0.97f, TextAnchor.MiddleCenter, Cyan);
        Text music = Label("Music Label", sp.transform, "Music: 50%", 46, 0.05f, 0.58f, 0.55f, 0.72f, TextAnchor.MiddleLeft, Color.white);
        Btn("Music Down Button", sp.transform, "-", 0.60f, 0.58f, 0.74f, 0.72f, m.MusicDown, 60);
        Btn("Music Up Button", sp.transform, "+", 0.78f, 0.58f, 0.92f, 0.72f, m.MusicUp, 60);
        Text sfx = Label("Sound FX Label", sp.transform, "Sound FX: 80%", 46, 0.05f, 0.38f, 0.55f, 0.52f, TextAnchor.MiddleLeft, Color.white);
        Btn("Sound FX Down Button", sp.transform, "-", 0.60f, 0.38f, 0.74f, 0.52f, m.SfxDown, 60);
        Btn("Sound FX Up Button", sp.transform, "+", 0.78f, 0.38f, 0.92f, 0.52f, m.SfxUp, 60);
        Btn("Back Button", sp.transform, "BACK", 0.30f, 0.06f, 0.70f, 0.20f, m.Back, 44);

        m.mainPanel = main.gameObject;
        m.instructionsPanel = ip.gameObject;
        m.settingsPanel = sp.gameObject;
        m.musicLabel = music;
        m.sfxLabel = sfx;
        return true;
    }

    // ------------------------------------------------------------------ TrackSelection

    static Sprite LoadPreview(string file)
    {
        Texture2D tex = Resources.Load<Texture2D>("Previews/" + file);
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
    }

    static bool BuildTrackSelection()
    {
        if (Object.FindObjectOfType<TrackSelectionManager>() != null) return false;

        Canvas c = NewCanvas("TrackSelection Canvas");
        Transform t = c.transform;
        TrackSelectionManager m = c.gameObject.AddComponent<TrackSelectionManager>();

        Panel("Background", t, 0f, 0f, 1f, 1f, Backdrop);
        Label("Track Selection Title", t, "SELECT TRACK", 90, 0.2f, 0.84f, 0.8f, 0.98f, TextAnchor.MiddleCenter, Color.white);

        Image frame = Panel("Preview Frame", t, 0.30f, 0.36f, 0.70f, 0.82f, Cyan);
        Image preview = Panel("Track Preview", frame.transform, 0.01f, 0.015f, 0.99f, 0.985f, Color.white);
        preview.preserveAspect = true;

        Text nameText = Label("Track Name", t, "City Circuit", 64, 0.25f, 0.27f, 0.75f, 0.35f, TextAnchor.MiddleCenter, Color.white);
        Text diffText = Label("Track Difficulty", t, "Difficulty: Easy", 42, 0.25f, 0.20f, 0.75f, 0.27f, TextAnchor.MiddleCenter, Color.white);

        Btn("Previous Button", t, "<", 0.15f, 0.52f, 0.25f, 0.66f, m.Previous, 80);
        Btn("Next Button", t, ">", 0.75f, 0.52f, 0.85f, 0.66f, m.Next, 80);
        Btn("Select Track Button", t, "SELECT TRACK", 0.28f, 0.05f, 0.52f, 0.16f, m.SelectTrack, 44);
        Btn("Back Button", t, "BACK", 0.56f, 0.05f, 0.72f, 0.16f, m.BackToMainMenu, 44);

        m.previewImage = preview;
        m.nameText = nameText;
        m.difficultyText = diffText;
        m.previews = new Sprite[] { LoadPreview("Preview_City"), LoadPreview("Preview_Mountain"), LoadPreview("Preview_Desert") };
        return true;
    }

    // ------------------------------------------------------------------ Results

    static bool BuildResults()
    {
        if (Object.FindObjectOfType<ResultsManager>() != null) return false;

        Canvas c = NewCanvas("Results Canvas");
        Transform t = c.transform;
        ResultsManager m = c.gameObject.AddComponent<ResultsManager>();

        Panel("Background", t, 0f, 0f, 1f, 1f, Backdrop);
        m.titleText = Label("Results Title", t, "RACE COMPLETED", 100, 0.05f, 0.76f, 0.95f, 0.95f, TextAnchor.MiddleCenter, Color.white);
        m.statusText = Label("Race Status", t, "Race Status", 44, 0.05f, 0.64f, 0.95f, 0.75f, TextAnchor.MiddleCenter, Color.white);
        m.positionText = Label("Player Position", t, "Finishing Position: 1st / 4", 52, 0.05f, 0.54f, 0.95f, 0.63f, TextAnchor.MiddleCenter, Cyan);
        m.timeText = Label("Race Time", t, "Total Race Time: 00:00.00", 52, 0.05f, 0.45f, 0.95f, 0.54f, TextAnchor.MiddleCenter, Cyan);
        m.lapsText = Label("Completed Laps", t, "Completed Laps: 3 / 3", 52, 0.05f, 0.36f, 0.95f, 0.45f, TextAnchor.MiddleCenter, Cyan);
        Btn("Restart Button", t, "RESTART", 0.25f, 0.12f, 0.48f, 0.24f, m.Restart, 48);
        Btn("Main Menu Button", t, "MAIN MENU", 0.52f, 0.12f, 0.75f, 0.24f, m.MainMenu, 48);
        return true;
    }

    // ------------------------------------------------------------------ Gameplay HUD

    static bool BuildHud()
    {
        if (Object.FindObjectOfType<RaceUIManager>() != null) return false;

        Canvas c = NewCanvas("HUD Canvas");
        Transform t = c.transform;
        RaceUIManager ui = c.gameObject.AddComponent<RaceUIManager>();

        RectTransform hud = Group("HUD", t);
        Text lap = Label("LapCounter", hud, "LAP 1/3", 52, 0.02f, 0.89f, 0.30f, 0.99f, TextAnchor.MiddleLeft, Color.white);
        Text time = Label("Timer", hud, "00:00.00", 56, 0.35f, 0.89f, 0.65f, 0.99f, TextAnchor.MiddleCenter, Color.white);
        Text pos = Label("PositionDisplay", hud, "POS 4/4", 52, 0.68f, 0.89f, 0.90f, 0.99f, TextAnchor.MiddleRight, Color.white);
        Text speed = Label("Speedometer", hud, "0 km/h", 64, 0.66f, 0.03f, 0.98f, 0.15f, TextAnchor.MiddleRight, Color.white);
        Text health = Label("HealthText", hud, "HEALTH 100%", 36, 0.02f, 0.09f, 0.30f, 0.14f, TextAnchor.MiddleLeft, Color.white);
        AddOutline(lap); AddOutline(time); AddOutline(pos); AddOutline(speed); AddOutline(health);

        Image barBg = Panel("HealthBar", hud, 0.02f, 0.04f, 0.30f, 0.08f, new Color(0f, 0f, 0f, 0.6f));
        Image fill = Panel("HealthFill", barBg.transform, 0.005f, 0.1f, 0.995f, 0.9f, new Color(0.2f, 0.9f, 0.3f, 1f));
        RectTransform fillRt = fill.rectTransform;
        fillRt.pivot = new Vector2(0f, 0.5f);

        Btn("PauseButton", hud, "II", 0.92f, 0.89f, 0.98f, 0.99f, ui.PauseButton, 40);

        RectTransform cd = Group("Countdown", t);
        Text countdown = Label("CountdownText", cd, "", 240, 0.25f, 0.35f, 0.75f, 0.80f, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.2f, 1f));
        AddOutline(countdown);

        Image pause = Panel("PausePanel", t, 0f, 0f, 1f, 1f, new Color(0f, 0f, 0f, 0.75f));
        Label("Paused Title", pause.transform, "PAUSED", 100, 0.2f, 0.68f, 0.8f, 0.88f, TextAnchor.MiddleCenter, Color.white);
        Btn("Resume Button", pause.transform, "RESUME", 0.35f, 0.50f, 0.65f, 0.62f, ui.Resume, 48);
        Btn("Restart Button", pause.transform, "RESTART", 0.35f, 0.35f, 0.65f, 0.47f, ui.Restart, 48);
        Btn("Main Menu Button", pause.transform, "MAIN MENU", 0.35f, 0.20f, 0.65f, 0.32f, ui.MainMenu, 48);

        ui.speedText = speed;
        ui.lapText = lap;
        ui.timeText = time;
        ui.positionText = pos;
        ui.healthText = health;
        ui.countdownText = countdown;
        ui.healthFill = fillRt;
        ui.healthFillImage = fill;
        ui.countdownAnimator = null;
        ui.pausePanel = pause.gameObject;
        return true;
    }
}
