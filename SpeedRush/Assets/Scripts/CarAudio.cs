using UnityEngine;

/// <summary>Engine sound (pitch follows speed) and tyre squeal while drifting. Volumes come from the AudioConfiguration.</summary>
[RequireComponent(typeof(CarController))]
public class CarAudio : MonoBehaviour
{
    public bool isPlayer;
    public AudioSource engineSource, driftSource;
    CarController car;

    void Start()
    {
        car = GetComponent<CarController>();
        AudioConfiguration cfg = AudioManager.Config;
        UseClip(engineSource, cfg.engineClip);
        UseClip(driftSource, cfg.driftClip);
        float blend = isPlayer ? 0.1f : 1f;
        engineSource.spatialBlend = blend; driftSource.spatialBlend = blend;
        engineSource.volume = 0f; driftSource.volume = 0f;
    }

    /// <summary>Swaps the clip only when the AudioConfiguration provides a different one.</summary>
    static void UseClip(AudioSource source, AudioClip clip)
    {
        if (source == null || clip == null || source.clip == clip) return;
        source.clip = clip;
        source.Play();
    }

    void Update()
    {
        AudioConfiguration cfg = AudioManager.Config;
        float sfx = AudioManager.SfxVol();
        float s01 = Mathf.Clamp01(car.SpeedKmh / car.maxSpeedKmh);
        engineSource.pitch = Mathf.Lerp(cfg.enginePitchMin, cfg.enginePitchMax, s01);
        engineSource.volume = (isPlayer ? cfg.playerEngineVolume : cfg.aiEngineVolume) * sfx * (car.canDrive ? 1f : cfg.idleEngineFactor);
        float dv = car.IsDrifting ? (isPlayer ? cfg.playerDriftVolume : cfg.aiDriftVolume) * sfx : 0f;
        driftSource.volume = Mathf.MoveTowards(driftSource.volume, dv, cfg.driftFadeSpeed * Time.deltaTime);
    }
}
