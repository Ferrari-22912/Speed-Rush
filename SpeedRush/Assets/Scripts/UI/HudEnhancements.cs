using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Human-computer-interaction layer for the race HUD. It adds feedback and accessibility on top of
/// the existing RaceUIManager without changing the race logic:
///  - live gear indicator and car identity,
///  - a red damage vignette that reacts to collisions and low health,
///  - lap-complete / repair toasts (visible feedback),
///  - a permanent controls reminder (recognition instead of recall),
///  - a high-contrast HUD toggle (H) for colour-blind friendly health colours.
/// All colours are paired with text, so information never depends on colour alone.
/// </summary>
public class HudEnhancements : MonoBehaviour
{
    public static HudEnhancements Instance;

    const string ContrastKey = "speedrush.hudHighContrast";

    RaceUIManager owner;
    Canvas canvas;
    Font font;
    RectTransform root;

    Image vignette;
    Text toast;
    Text gearText;
    Text controlsText;
    Text carText;

    int shownLap;
    int lastHealth = 100;
    float lapStartTime;
    float toastTimer;
    float toastPulse;
    float hitFlash;
    bool highContrast;

    Color normalHealthy, normalDamaged, normalSpeed, normalLap;

    public void Init(RaceUIManager ui)
    {
        owner = ui;
        Instance = this;
        highContrast = PlayerPrefs.GetInt(ContrastKey, 0) == 1;
        normalHealthy = ui.healthyColor;
        normalDamaged = ui.damagedColor;
        normalSpeed = ui.speedText != null ? ui.speedText.color : Color.white;
        normalLap = ui.lapText != null ? ui.lapText.color : Color.white;
        ResolveCanvas();
        BuildUI();
        ApplyContrast();
    }

    void ResolveCanvas()
    {
        canvas = owner.GetComponentInParent<Canvas>();
        if (canvas == null) canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) return;
        root = canvas.transform as RectTransform;
        font = owner.lapText != null ? owner.lapText.font
            : (owner.speedText != null ? owner.speedText.font
            : Resources.GetBuiltinResource<Font>("Arial.ttf"));
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    void BuildUI()
    {
        if (root == null) return;

        vignette = MakeImage("DamageVignette");
        if (vignette != null) vignette.transform.SetAsFirstSibling();

        toast = MakeText(root, "ToastMessage", new Vector2(0.1f, 0.60f), new Vector2(0.9f, 0.70f), 38, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.4f));
        gearText = MakeText(root, "GearIndicator", new Vector2(0.55f, 0.02f), new Vector2(0.66f, 0.12f), 44, TextAnchor.MiddleRight, Color.white);
        controlsText = MakeText(root, "ControlsHint", new Vector2(0.02f, 0.005f), new Vector2(0.58f, 0.035f), 17, TextAnchor.MiddleLeft, new Color(0.7f, 0.75f, 0.8f));
        carText = MakeText(root, "CarIdentity", new Vector2(0.02f, 0.835f), new Vector2(0.5f, 0.875f), 20, TextAnchor.MiddleLeft, new Color(0.75f, 0.8f, 0.85f));

        if (controlsText != null)
            controlsText.text = "WASD DRIVE  ·  SPACE DRIFT  ·  H CONTRAST  ·  ESC PAUSE";

        // keep the HUD extras behind the pause overlay
        if (owner.pausePanel != null)
        {
            MoveBeforePause(toast != null ? toast.transform : null);
            MoveBeforePause(gearText != null ? gearText.transform : null);
            MoveBeforePause(controlsText != null ? controlsText.transform : null);
            MoveBeforePause(carText != null ? carText.transform : null);
        }

        if (owner.pausePanel != null)
        {
            Text hint = MakeText(owner.pausePanel.transform, "PauseControls", new Vector2(0.08f, 0.03f), new Vector2(0.92f, 0.12f), 24, TextAnchor.MiddleCenter, new Color(0.82f, 0.86f, 0.92f));
            if (hint != null) hint.text = "W/S THROTTLE · A/D STEER · SPACE DRIFT · H CONTRAST · ESC RESUME";
        }
    }

    void MoveBeforePause(Transform t)
    {
        if (t == null || owner.pausePanel == null) return;
        Transform pauseTop = owner.pausePanel.transform;
        while (pauseTop.parent != null && pauseTop.parent != canvas.transform) pauseTop = pauseTop.parent;
        if (pauseTop.parent == canvas.transform)
            t.SetSiblingIndex(pauseTop.GetSiblingIndex());
    }

    void Update()
    {
        if (owner == null || !owner.Bound || root == null) return;

        RaceManager race = owner.Race;
        RacerProgress progress = owner.PlayerProgress;
        CarDamage damage = owner.PlayerDamage;
        CarController player = owner.PlayerCar;
        if (race == null || progress == null || damage == null || player == null) return;

        if (Input.GetKeyDown(KeyCode.H)) ToggleContrast();

        // gear indicator
        float kmh = player.SpeedKmh;
        int gear = 1 + (int)(kmh / 35f);
        if (gear > 6) gear = 6;
        if (gearText != null) gearText.text = player.ForwardSpeedKmh < -1f ? "R" : gear.ToString();

        // lap feedback
        if (progress.Lap != shownLap)
        {
            if (shownLap >= 1 && progress.Lap > shownLap)
            {
                float lapTime = race.RaceTime - lapStartTime;
                lapStartTime = race.RaceTime;
                int completed = progress.Lap - 1;
                if (completed >= race.TotalLaps) Toast("RACE COMPLETE");
                else if (completed == race.TotalLaps - 1) Toast("FINAL LAP   " + GameManager.FormatTime(lapTime));
                else Toast("LAP " + completed + "/" + race.TotalLaps + "   " + GameManager.FormatTime(lapTime));
            }
            shownLap = progress.Lap;
            if (shownLap <= 1) lapStartTime = race.RaceTime;
        }

        // damage feedback
        int hp = Mathf.RoundToInt(damage.Health01 * 100f);
        if (hp < lastHealth) hitFlash = 1f;
        lastHealth = hp;
        hitFlash = Mathf.MoveTowards(hitFlash, 0f, Time.unscaledDeltaTime * 1.6f);
        if (vignette != null)
        {
            float danger = 1f - damage.Health01;
            vignette.color = new Color(0.85f, 0.05f, 0.02f, Mathf.Clamp01(hitFlash * 0.45f + danger * 0.20f));
        }

        // toast fade + pop
        if (toastTimer > 0f && toast != null)
        {
            toastTimer -= Time.unscaledDeltaTime;
            toastPulse = Mathf.MoveTowards(toastPulse, 0f, Time.unscaledDeltaTime * 3f);
            toast.rectTransform.localScale = Vector3.one * (1f + toastPulse * 0.12f);
            toast.color = new Color(1f, 0.9f, 0.4f, Mathf.Clamp01(toastTimer * 1.8f));
            if (toastTimer <= 0f) toast.text = "";
        }

        if (carText != null)
            carText.text = CarCatalog.Selected.model + "   ·   " + CarCatalog.Selected.specLine;
    }

    public void Toast(string message)
    {
        if (toast == null) return;
        toast.text = message;
        toast.color = new Color(1f, 0.9f, 0.4f, 1f);
        toastTimer = 2.4f;
        toastPulse = 1f;
    }

    void ToggleContrast()
    {
        highContrast = !highContrast;
        PlayerPrefs.SetInt(ContrastKey, highContrast ? 1 : 0);
        PlayerPrefs.Save();
        ApplyContrast();
        Toast(highContrast ? "HIGH CONTRAST HUD: ON" : "HIGH CONTRAST HUD: OFF");
    }

    void ApplyContrast()
    {
        if (owner == null) return;
        owner.healthyColor = highContrast ? new Color(0.05f, 0.85f, 1f) : normalHealthy;
        owner.damagedColor = highContrast ? new Color(1f, 0.55f, 0f) : normalDamaged;
        if (owner.speedText != null) owner.speedText.color = highContrast ? new Color(1f, 0.9f, 0.25f) : normalSpeed;
        if (owner.lapText != null) owner.lapText.color = highContrast ? new Color(1f, 0.9f, 0.25f) : normalLap;
    }

    // ------------------------------------------------------------------ UI helpers

    Text MakeText(Transform parent, string name, Vector2 aMin, Vector2 aMax, int size, TextAnchor anchor, Color color)
    {
        if (parent == null) return null;
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = color;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }

    Image MakeImage(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(root, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.sprite = BuildVignetteSprite();
        img.color = new Color(0.85f, 0.05f, 0.02f, 0f);
        img.raycastTarget = false;
        return img;
    }

    Sprite BuildVignetteSprite()
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
        tex.name = "DamageVignette";
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x / (float)(size - 1) - 0.5f) * 2f;
                float dy = (y / (float)(size - 1) - 0.5f) * 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((d - 0.35f) / 0.65f);
                a = a * a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
