using UnityEngine;

public enum TrackDifficulty { Easy, Medium, Hard }

/// <summary>
/// One racing track as shown in Track Selection. To add a track: create the scene, then create one of these
/// (Assets > Create > Speed Rush > Track Configuration) and add it to the GameConfiguration list.
/// </summary>
[CreateAssetMenu(fileName = "NewTrack", menuName = "Speed Rush/Track Configuration")]
public class TrackConfiguration : ScriptableObject
{
    [Header("Track Selection Screen")]
    public string displayName = "New Track";
    [Tooltip("Exact name of the gameplay scene (it must be in Build Settings - use SpeedRush > Setup > Sync Build Settings).")] public string sceneName = "Gameplay";
    public TrackDifficulty difficulty = TrackDifficulty.Easy;
    [Tooltip("Preview picture shown in Track Selection.")] public Texture2D previewImage;
    [TextArea] public string description;

    [Header("Race Setup For This Track")]
    [Tooltip("Race rules for this track (laps, time limit...). The scene's RaceManager uses this unless it has its own override.")] public RaceConfiguration raceConfiguration;
    [Tooltip("AI opponents for this track. The scene's RaceManager uses this unless it has its own override.")] public AIConfiguration aiConfiguration;

    Sprite cachedSprite;
    Texture2D cachedFrom;

    public string DifficultyLabel { get { return difficulty.ToString(); } }

    public Color DifficultyColor
    {
        get
        {
            if (difficulty == TrackDifficulty.Easy) return new Color(0.3f, 0.9f, 0.4f);
            if (difficulty == TrackDifficulty.Medium) return new Color(1f, 0.7f, 0.2f);
            return new Color(1f, 0.3f, 0.3f);
        }
    }

    public Sprite GetPreviewSprite()
    {
        if (previewImage == null) return null;
        if (cachedSprite == null || cachedFrom != previewImage)
        {
            cachedFrom = previewImage;
            cachedSprite = Sprite.Create(previewImage, new Rect(0f, 0f, previewImage.width, previewImage.height), new Vector2(0.5f, 0.5f));
        }
        return cachedSprite;
    }
}
