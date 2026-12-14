using UnityEngine;

/// <summary>All audio clips and volume values. Assigned to the AudioManager. Saved PlayerPrefs volumes still win.</summary>
[CreateAssetMenu(fileName = "AudioConfiguration", menuName = "Speed Rush/Audio Configuration")]
public class AudioConfiguration : ScriptableObject
{
    [Header("Music")]
    public AudioClip backgroundMusic;
    [Range(0f, 1f)] [Tooltip("Music volume used the first time the game runs (later the saved value is used).")] public float defaultMusicVolume = 0.5f;
    [Range(0f, 1f)] [Tooltip("Master music level multiplier (music is played at Music Volume x this).")] public float musicVolumeScale = 0.5f;

    [Header("Car Sounds")]
    public AudioClip engineClip;
    public AudioClip driftClip;

    [Header("Effects")]
    public AudioClip collisionClip;
    public AudioClip countdownBeepClip;
    public AudioClip goClip;
    public AudioClip checkpointClip;
    public AudioClip pickupClip;
    public AudioClip winClip;
    public AudioClip loseClip;
    public AudioClip clickClip;
    [Range(0f, 1f)] [Tooltip("SFX volume used the first time the game runs (later the saved value is used).")] public float defaultSfxVolume = 0.8f;

    [Header("Effect Volumes")]
    [Range(0f, 1f)] public float checkpointVolume = 0.6f;
    [Range(0f, 1f)] public float minorCollisionVolume = 0.6f;
    [Range(0f, 1f)] public float majorCollisionVolume = 1f;

    [Header("Engine / Drift Mix")]
    [Range(0f, 1f)] public float playerEngineVolume = 0.35f;
    [Range(0f, 1f)] public float aiEngineVolume = 0.18f;
    [Range(0f, 1f)] public float playerDriftVolume = 0.35f;
    [Range(0f, 1f)] public float aiDriftVolume = 0.2f;
    [Range(0f, 1f)] [Tooltip("Engine volume factor before the race starts.")] public float idleEngineFactor = 0.5f;
    public float enginePitchMin = 0.7f;
    public float enginePitchMax = 2.4f;
    [Tooltip("How fast the drift sound fades in and out.")] public float driftFadeSpeed = 4f;
}
