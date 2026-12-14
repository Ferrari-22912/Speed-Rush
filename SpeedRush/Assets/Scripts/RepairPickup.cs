using UnityEngine;

/// <summary>Restores player health; respawns after a delay and on race restart.</summary>
public class RepairPickup : MonoBehaviour
{
    [Header("Repair")]
    [Tooltip("Health restored when the player drives through.")] public float healAmount = 30f;
    [Tooltip("Seconds until the pickup comes back.")] public float respawnTime = 15f;

    [Header("References (auto-detected when empty)")]
    [Tooltip("Visual parts hidden while the pickup is collected. Empty = all Renderers of this object.")] public Renderer[] visuals;
    [Tooltip("Trigger collider. Empty = the Collider on this object.")] public Collider triggerCollider;
    [Tooltip("Sound played on pickup. Empty = the AudioManager's pickup sound.")] public AudioClip pickupSound;

    Renderer[] rends;
    Collider col;
    bool active = true;

    void Awake()
    {
        rends = (visuals != null && visuals.Length > 0) ? visuals : GetComponentsInChildren<Renderer>();
        col = triggerCollider != null ? triggerCollider : GetComponent<Collider>();
    }

    void OnEnable() { RaceManager.OnRaceReset += Restore; }
    void OnDisable() { RaceManager.OnRaceReset -= Restore; }

    void OnTriggerEnter(Collider other)
    {
        if (!active) return;
        RacerProgress racer = other.GetComponentInParent<RacerProgress>();
        if (racer == null || !racer.isPlayer) return;
        CarDamage dmg = racer.GetComponent<CarDamage>();
        if (dmg == null) return;
        dmg.Repair(healAmount);
        if (HudEnhancements.Instance != null) HudEnhancements.Instance.Toast("+" + Mathf.RoundToInt(healAmount) + " HP");
        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position, AudioManager.SfxVol());
        else AudioManager.Pickup();
        SetActive(false);
        Invoke("Restore", respawnTime);
    }

    void SetActive(bool a)
    {
        active = a;
        if (col != null) col.enabled = a;
        for (int i = 0; i < rends.Length; i++) rends[i].enabled = a;
    }

    void Restore() { CancelInvoke(); SetActive(true); }
}
