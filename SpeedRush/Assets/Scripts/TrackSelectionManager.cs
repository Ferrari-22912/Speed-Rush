using UnityEngine;
using UnityEngine.UI;

/// <summary>Track selection: browse the tracks listed in the GameConfiguration, select one and start racing.</summary>
public class TrackSelectionManager : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("List of tracks. To add a track, add a TrackConfiguration to this asset's list.")]
    public GameConfiguration gameConfiguration;

    [Header("UI References")]
    public Image previewImage;
    public Text nameText;
    public Text difficultyText;

    [Header("Fallback Previews (only used without a GameConfiguration)")]
    public Sprite[] previews;

    int index;

    void Awake()
    {
        if (gameConfiguration != null) GameManager.Config = gameConfiguration;
    }

    void Start()
    {
        index = Mathf.Clamp(GameManager.SelectedTrack, 0, GameManager.TrackCount - 1);
        Refresh();
    }

    public void Next() { AudioManager.Click(); index = (index + 1) % GameManager.TrackCount; Refresh(); }
    public void Previous() { AudioManager.Click(); index = (index + GameManager.TrackCount - 1) % GameManager.TrackCount; Refresh(); }
    public void SelectTrack() { AudioManager.Click(); GameManager.SelectedTrack = index; GameManager.StartSelectedTrack(); }
    public void BackToMainMenu() { AudioManager.Click(); GameManager.LoadScene(GameManager.MainMenuScene); }

    void Refresh()
    {
        if (nameText != null) nameText.text = GameManager.TrackName(index);
        if (difficultyText != null)
        {
            difficultyText.text = "Difficulty: " + GameManager.TrackDifficultyLabel(index);
            difficultyText.color = GameManager.TrackDifficultyColor(index);
        }
        if (previewImage != null)
        {
            TrackConfiguration t = GameManager.GetTrack(index);
            Sprite s = null;
            if (t != null) s = t.GetPreviewSprite();
            else if (previews != null && index < previews.Length) s = previews[index];
            previewImage.sprite = s;
        }
    }
}
