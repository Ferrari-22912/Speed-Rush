using UnityEngine;

/// <summary>
/// Persistent audio manager. Clips and volumes come from the AudioConfiguration asset (Assets/GameSettings).
/// Music / SFX volumes chosen in Settings are saved in PlayerPrefs.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Configuration")]
    [Tooltip("Audio clips and volume values. If empty, the clips below and built-in default volumes are used.")]
    public AudioConfiguration configuration;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Fallback Clips (used when the configuration asset has no clip)")]
    public AudioClip collisionClip;
    public AudioClip beepClip;
    public AudioClip goClip;
    public AudioClip checkpointClip;
    public AudioClip pickupClip;
    public AudioClip winClip;
    public AudioClip loseClip;
    public AudioClip clickClip;

    public float MusicVolume { get; private set; }
    public float SfxVolume { get; private set; }

    static AudioConfiguration fallbackConfig;

    /// <summary>The active audio configuration (never null).</summary>
    public static AudioConfiguration Config
    {
        get
        {
            if (Instance != null && Instance.configuration != null) return Instance.configuration;
            if (fallbackConfig == null) fallbackConfig = ScriptableObject.CreateInstance<AudioConfiguration>();
            return fallbackConfig;
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        AudioConfiguration cfg = Config;
        if (configuration != null) TakeClipsFromConfiguration(cfg);

        MusicVolume = PlayerPrefs.GetFloat("MusicVol", cfg.defaultMusicVolume);
        SfxVolume = PlayerPrefs.GetFloat("SfxVol", cfg.defaultSfxVolume);
        musicSource.ignoreListenerPause = true;
        musicSource.volume = MusicVolume * cfg.musicVolumeScale;
        if (cfg.backgroundMusic != null && musicSource.clip != cfg.backgroundMusic) musicSource.clip = cfg.backgroundMusic;
        musicSource.Play();
    }

    void TakeClipsFromConfiguration(AudioConfiguration c)
    {
        if (c.collisionClip != null) collisionClip = c.collisionClip;
        if (c.countdownBeepClip != null) beepClip = c.countdownBeepClip;
        if (c.goClip != null) goClip = c.goClip;
        if (c.checkpointClip != null) checkpointClip = c.checkpointClip;
        if (c.pickupClip != null) pickupClip = c.pickupClip;
        if (c.winClip != null) winClip = c.winClip;
        if (c.loseClip != null) loseClip = c.loseClip;
        if (c.clickClip != null) clickClip = c.clickClip;
    }

    public void SetMusicVolume(float v)
    {
        MusicVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat("MusicVol", MusicVolume);
        musicSource.volume = MusicVolume * Config.musicVolumeScale;
    }

    public void SetSfxVolume(float v)
    {
        SfxVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat("SfxVol", SfxVolume);
    }

    static void Play(AudioClip clip, float volume)
    {
        if (Instance != null && clip != null) Instance.sfxSource.PlayOneShot(clip, volume * Instance.SfxVolume);
    }

    public static void Click() { if (Instance != null) Play(Instance.clickClip, 1f); }
    public static void Beep() { if (Instance != null) Play(Instance.beepClip, 1f); }
    public static void Go() { if (Instance != null) Play(Instance.goClip, 1f); }
    public static void Checkpoint() { if (Instance != null) Play(Instance.checkpointClip, Config.checkpointVolume); }
    public static void Pickup() { if (Instance != null) Play(Instance.pickupClip, 1f); }
    public static void Win() { if (Instance != null) Play(Instance.winClip, 1f); }
    public static void Lose() { if (Instance != null) Play(Instance.loseClip, 1f); }

    public static void Collision(Vector3 pos, float volume)
    {
        if (Instance != null && Instance.collisionClip != null)
            AudioSource.PlayClipAtPoint(Instance.collisionClip, pos, volume * Instance.SfxVolume);
    }

    public static float SfxVol() { return Instance != null ? Instance.SfxVolume : Config.defaultSfxVolume; }
}
