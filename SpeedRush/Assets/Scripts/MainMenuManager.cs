using UnityEngine;
using UnityEngine.UI;

/// <summary>Main menu: Play, Instructions, Settings, Exit.</summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject instructionsPanel;
    public GameObject settingsPanel;

    [Header("Settings Labels")]
    public Text musicLabel;
    public Text sfxLabel;

    [Header("Settings")]
    [Range(0.01f, 0.5f)] [Tooltip("How much one click on + / - changes the volume.")] public float volumeStep = 0.1f;

    [Header("Garage / Showroom")]
    public GameObject showroomCar;
    public Text carNameLabel;
    public Text carSpecLabel;
    public Text timeOfDayLabel;

    CarVisualBuilder showroomBuilder;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        ShowMain();
        RefreshLabels();

        if (showroomCar == null) showroomCar = GameObject.Find("ShowroomCar");
        if (showroomCar != null)
        {
            showroomBuilder = showroomCar.GetComponent<CarVisualBuilder>();
            if (showroomBuilder == null) showroomBuilder = showroomCar.AddComponent<CarVisualBuilder>();
        }
        RefreshCarLabels();
        RefreshTimeLabel();
        ApplyMenuTimeOfDay();
        SetupShowroomLighting();
    }

    /// <summary>Adds a spotlight over the showroom car so dark paint colours stay readable.</summary>
    void SetupShowroomLighting()
    {
        if (showroomCar == null) return;
        Transform parent = showroomCar.transform.parent;
        if (parent == null) parent = showroomCar.transform;
        if (parent.Find("ShowroomFillLight") != null) return;

        GameObject go = new GameObject("ShowroomFillLight");
        go.transform.SetParent(parent, false);
        go.transform.position = showroomCar.transform.position + new Vector3(0f, 4.5f, -2f);
        go.transform.LookAt(showroomCar.transform.position + Vector3.up * 0.5f);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.range = 30f;
        l.spotAngle = 85f;
        l.intensity = 1.6f;
        l.color = new Color(1f, 0.96f, 0.88f);
        l.shadows = LightShadows.None;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C)) NextCar();
        else if (Input.GetKeyDown(KeyCode.V)) PreviousCar();

        // Smooth showroom turntable - speed comes from the Visual Upgrade configuration.
        if (showroomCar != null && Input.GetMouseButton(0) == false)
        {
            showroomCar.transform.Rotate(0f, VisualUpgradeSettings.Get().previewRotationSpeed * Time.deltaTime, 0f, Space.World);
        }
    }

    public void NextCar() { CarCatalog.Next(); ApplyCarSelection(); }
    public void PreviousCar() { CarCatalog.Previous(); ApplyCarSelection(); }

    void ApplyCarSelection()
    {
        RefreshCarLabels();
        if (showroomBuilder != null) showroomBuilder.Rebuild(CarCatalog.Selected);
    }

    void RefreshCarLabels()
    {
        CarProfile p = CarCatalog.Selected;
        if (carNameLabel != null) carNameLabel.text = p.model;
        if (carSpecLabel != null)
        {
            carSpecLabel.text = string.Format("{0}  ·  {1}\nSPD {2:0}  ACC {3:0}  HDL {4:0}  BRK {5:0}",
                p.category.ToUpperInvariant(), p.specLine, p.topSpeed, p.acceleration, p.handling, p.braking);
        }
    }

    public void ToggleDayNight()
    {
        bool night = PlayerPrefs.GetInt(EnvironmentEnhancer.NightKey, 0) == 1;
        PlayerPrefs.SetInt(EnvironmentEnhancer.NightKey, night ? 0 : 1);
        PlayerPrefs.Save();
        RefreshTimeLabel();
        ApplyMenuTimeOfDay();
    }

    void ApplyMenuTimeOfDay()
    {
        bool night = PlayerPrefs.GetInt(EnvironmentEnhancer.NightKey, 0) == 1;

        Light sun = RenderSettings.sun;
        if (sun == null)
        {
            Light[] lights = Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
                if (lights[i].type == LightType.Directional) { sun = lights[i]; break; }
        }
        if (sun != null)
        {
            sun.color = night ? new Color(0.62f, 0.72f, 1f) : new Color(1f, 0.95f, 0.88f);
            sun.intensity = night ? 0.85f : 1.1f;
        }
        RenderSettings.ambientLight = night ? new Color(0.42f, 0.45f, 0.58f) : new Color(0.58f, 0.64f, 0.72f);

        Camera cam = Camera.main;
        if (cam != null) cam.backgroundColor = night ? new Color(0.02f, 0.03f, 0.08f) : new Color(0.10f, 0.14f, 0.22f);
    }

    void RefreshTimeLabel()
    {
        bool night = PlayerPrefs.GetInt(EnvironmentEnhancer.NightKey, 0) == 1;
        if (timeOfDayLabel != null) timeOfDayLabel.text = night ? "Time: Night" : "Time: Day";
    }

    public void Play() { AudioManager.Click(); GameManager.LoadScene(GameManager.TrackSelectionScene); }
    public void OpenTrackSelection() { Play(); }
    public void ShowInstructions() { AudioManager.Click(); Show(false, true, false); }
    public void ShowSettings() { AudioManager.Click(); Show(false, false, true); }
    public void Back() { AudioManager.Click(); ShowMain(); }
    public void ShowMain() { Show(true, false, false); }

    public void MusicUp() { Change(true, volumeStep); }
    public void MusicDown() { Change(true, -volumeStep); }
    public void SfxUp() { Change(false, volumeStep); }
    public void SfxDown() { Change(false, -volumeStep); }

    void Change(bool music, float delta)
    {
        AudioManager am = AudioManager.Instance;
        if (am == null) return;
        if (music) am.SetMusicVolume(am.MusicVolume + delta); else am.SetSfxVolume(am.SfxVolume + delta);
        AudioManager.Click();
        RefreshLabels();
    }

    void RefreshLabels()
    {
        AudioManager am = AudioManager.Instance;
        if (am == null || musicLabel == null || sfxLabel == null) return;
        musicLabel.text = "Music: " + Mathf.RoundToInt(am.MusicVolume * 100f) + "%";
        sfxLabel.text = "Sound FX: " + Mathf.RoundToInt(am.SfxVolume * 100f) + "%";
    }

    public void ExitGame()
    {
        AudioManager.Click();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Show(bool main, bool instr, bool settings)
    {
        if (mainPanel != null) mainPanel.SetActive(main);
        if (instructionsPanel != null) instructionsPanel.SetActive(instr);
        if (settingsPanel != null) settingsPanel.SetActive(settings);

        if (main) PanelFadeIn.Play(mainPanel);
        if (instr) PanelFadeIn.Play(instructionsPanel);
        if (settings) PanelFadeIn.Play(settingsPanel);
    }
}
