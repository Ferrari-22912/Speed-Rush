using UnityEngine;
using UnityEngine.UI;

/// <summary>Racing HUD: speedometer, lap, timer, position, health bar, countdown, pause menu.
/// Null-safe: waits until RaceManager has spawned the cars, and never throws if a HUD reference is missing.</summary>
public class RaceUIManager : MonoBehaviour
{
    [Header("HUD Texts")]
    public Text speedText;
    public Text lapText;
    public Text timeText;
    public Text positionText;
    public Text healthText;
    public Text countdownText;

    [Header("Health Bar")]
    public RectTransform healthFill;
    public Image healthFillImage;
    public Color healthyColor = new Color(0.2f, 0.9f, 0.3f);
    public Color damagedColor = new Color(0.9f, 0.15f, 0.1f);

    [Header("Other")]
    public Animator countdownAnimator;
    public GameObject pausePanel;

    RaceManager race;
    CarController playerCar;
    CarDamage playerDamage;
    RacerProgress playerProgress;
    bool bound;
    bool warned;

    void Start()
    {
        TryBind();
        if (pausePanel != null) pausePanel.SetActive(false);
        if (countdownText != null) countdownText.text = "";
        // The track map lives in the HUD; adding it here also covers scenes baked by older builds.
        if (GetComponentInChildren<RaceMinimap>() == null) RuntimeUI.BuildMinimap(transform);
        HudEnhancements enhancements = gameObject.AddComponent<HudEnhancements>();
        enhancements.Init(this);
    }

    /// <summary>Finds the race and the player car. Returns true once everything needed is available.</summary>
    bool TryBind()
    {
        if (bound) return true;
        if (race == null) race = RaceManager.Instance;
        if (race == null || race.racers == null || race.racers.Length == 0 || race.racers[0] == null) return false;

        playerProgress = race.racers[0];
        playerCar = playerProgress.GetComponent<CarController>();
        playerDamage = playerProgress.GetComponent<CarDamage>();
        if (playerCar == null || playerDamage == null)
        {
            if (!warned) { Debug.LogError("RaceUIManager: the player car prefab needs CarController and CarDamage components."); warned = true; }
            return false;
        }

        race.OnCountdownTick -= OnCountdownTick;
        race.OnCountdownTick += OnCountdownTick;
        bound = true;
        return true;
    }

    void OnDestroy() { if (race != null) race.OnCountdownTick -= OnCountdownTick; }

    void OnCountdownTick(string text)
    {
        if (countdownText != null) countdownText.text = text;
        if (text != "" && countdownAnimator != null) countdownAnimator.Play("Pop", 0, 0f);
    }

    void Update()
    {
        if (!TryBind()) return;

        if (GameInput.PausePressed() && race.State != RaceState.Finished) SetPause(!race.IsPaused);

        int laps = race.TotalLaps;
        if (speedText != null) speedText.text = Mathf.RoundToInt(playerCar.SpeedKmh) + " km/h";
        if (lapText != null) lapText.text = "LAP " + Mathf.Clamp(playerProgress.Lap - 1, 0, laps) + "/" + laps;
        if (timeText != null) timeText.text = GameManager.FormatTime(race.RaceTime);
        if (positionText != null) positionText.text = "POS " + race.PlayerPosition + "/" + race.racers.Length;

        float h = playerDamage.Health01;
        if (healthText != null) healthText.text = "HEALTH " + Mathf.CeilToInt(h * 100f) + "%";
        if (healthFill != null) healthFill.localScale = new Vector3(Mathf.Clamp01(h), 1f, 1f);
        if (healthFillImage != null) healthFillImage.color = Color.Lerp(damagedColor, healthyColor, h);
    }

    public void PauseButton() { SetPause(true); }
    public void Resume() { SetPause(false); }

    void SetPause(bool p)
    {
        if (race == null) return;
        AudioManager.Click();
        race.SetPaused(p);
        if (pausePanel != null) pausePanel.SetActive(p);
    }

    public void Restart()
    {
        if (race == null) return;
        AudioManager.Click();
        if (pausePanel != null) pausePanel.SetActive(false);
        race.RestartRace();
    }

    public void MainMenu() { AudioManager.Click(); GameManager.LoadScene(GameManager.MainMenuScene); }

    // Read-only access used by the HCI feedback layer (HudEnhancements).
    internal RaceManager Race { get { return race; } }
    internal CarController PlayerCar { get { return playerCar; } }
    internal CarDamage PlayerDamage { get { return playerDamage; } }
    internal RacerProgress PlayerProgress { get { return playerProgress; } }
    internal bool Bound { get { return bound; } }
}
