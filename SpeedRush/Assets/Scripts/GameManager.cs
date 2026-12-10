using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Static game state shared between scenes. Track list and scene names come from the GameConfiguration asset
/// (set by the Track Selection screen); built-in defaults are used if no asset is available.
/// </summary>
public static class GameManager
{
    public static GameConfiguration Config;
    public static int SelectedTrack = 0;

    // Built-in defaults (only used when no GameConfiguration asset is assigned).
    static readonly string[] DefaultTrackNames = { "City Circuit", "Mountain Road", "Desert Track" };
    static readonly string[] DefaultTrackDifficulty = { "Easy", "Medium", "Hard" };
    static readonly string[] DefaultTrackScenes = { "Gameplay", "Gameplay_Mountain", "Gameplay_Desert" };

    public static bool LastRaceWon;
    public static int LastPosition = 4;
    public static int LastRacerCount = 4;
    public static float LastRaceTime;
    public static int LastLapsCompleted;
    public static int LastTotalLaps = 3;
    public static string LastStatus = "";
    public static string LastScene = "Gameplay";

    // ---- scene names
    public static string MainMenuScene { get { return (Config != null && !string.IsNullOrEmpty(Config.mainMenuScene)) ? Config.mainMenuScene : "MainMenu"; } }
    public static string TrackSelectionScene { get { return (Config != null && !string.IsNullOrEmpty(Config.trackSelectionScene)) ? Config.trackSelectionScene : "TrackSelection"; } }
    public static string ResultsScene { get { return (Config != null && !string.IsNullOrEmpty(Config.resultsScene)) ? Config.resultsScene : "Results"; } }

    // ---- track list
    static bool HasConfigTracks { get { return Config != null && Config.tracks != null && Config.tracks.Count > 0; } }

    public static int TrackCount { get { return HasConfigTracks ? Config.tracks.Count : DefaultTrackNames.Length; } }

    /// <summary>The TrackConfiguration at this index, or null when the built-in defaults are used.</summary>
    public static TrackConfiguration GetTrack(int i)
    {
        if (!HasConfigTracks || i < 0 || i >= Config.tracks.Count) return null;
        return Config.tracks[i];
    }

    public static string TrackName(int i)
    {
        TrackConfiguration t = GetTrack(i);
        if (t != null) return t.displayName;
        return (!HasConfigTracks && i >= 0 && i < DefaultTrackNames.Length) ? DefaultTrackNames[i] : "Track " + (i + 1);
    }

    public static string TrackSceneName(int i)
    {
        TrackConfiguration t = GetTrack(i);
        if (t != null) return t.sceneName;
        return (!HasConfigTracks && i >= 0 && i < DefaultTrackScenes.Length) ? DefaultTrackScenes[i] : "Gameplay";
    }

    public static string TrackDifficultyLabel(int i)
    {
        TrackConfiguration t = GetTrack(i);
        if (t != null) return t.DifficultyLabel;
        return (!HasConfigTracks && i >= 0 && i < DefaultTrackDifficulty.Length) ? DefaultTrackDifficulty[i] : "Easy";
    }

    public static Color TrackDifficultyColor(int i)
    {
        TrackConfiguration t = GetTrack(i);
        if (t != null) return t.DifficultyColor;
        if (i == 0) return new Color(0.3f, 0.9f, 0.4f);
        if (i == 1) return new Color(1f, 0.7f, 0.2f);
        return new Color(1f, 0.3f, 0.3f);
    }

    public static void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(sceneName);
    }

    public static void StartSelectedTrack()
    {
        LastScene = TrackSceneName(Mathf.Clamp(SelectedTrack, 0, TrackCount - 1));
        LoadScene(LastScene);
    }

    public static void SetResult(bool won, int position, int racers, float time, int laps, int totalLaps, string status)
    {
        LastRaceWon = won; LastPosition = position; LastRacerCount = racers;
        LastRaceTime = time; LastLapsCompleted = laps; LastTotalLaps = totalLaps; LastStatus = status;
    }

    public static string FormatTime(float t)
    {
        int m = (int)(t / 60f);
        float s = t - m * 60f;
        return m.ToString("00") + ":" + s.ToString("00.00");
    }

    public static string Ordinal(int n)
    {
        if (n == 1) return "1st";
        if (n == 2) return "2nd";
        if (n == 3) return "3rd";
        return n + "th";
    }
}
