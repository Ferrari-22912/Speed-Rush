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

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        ShowMain();
        RefreshLabels();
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
    }
}
