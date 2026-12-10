using UnityEngine;
using UnityEngine.UI;

/// <summary>Results screen for the last race. Titles and colours are Inspector fields.</summary>
public class ResultsManager : MonoBehaviour
{
    [Header("UI References")]
    public Text titleText;
    public Text statusText;
    public Text positionText;
    public Text timeText;
    public Text lapsText;

    [Header("Titles & Colours")]
    public string winTitle = "RACE COMPLETED";
    public string loseTitle = "GAME OVER";
    public Color winColor = new Color(0.3f, 1f, 0.45f);
    public Color loseColor = new Color(1f, 0.3f, 0.3f);

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        bool won = GameManager.LastRaceWon;
        if (titleText != null) { titleText.text = won ? winTitle : loseTitle; titleText.color = won ? winColor : loseColor; }
        if (statusText != null) statusText.text = GameManager.LastStatus;
        if (positionText != null) positionText.text = "Finishing Position: " + GameManager.Ordinal(GameManager.LastPosition) + " / " + GameManager.LastRacerCount;
        if (timeText != null) timeText.text = "Total Race Time: " + GameManager.FormatTime(GameManager.LastRaceTime);
        if (lapsText != null) lapsText.text = "Completed Laps: " + GameManager.LastLapsCompleted + " / " + GameManager.LastTotalLaps;
    }

    public void Restart() { AudioManager.Click(); GameManager.LoadScene(GameManager.LastScene); }
    public void MainMenu() { AudioManager.Click(); GameManager.LoadScene(GameManager.MainMenuScene); }
}
