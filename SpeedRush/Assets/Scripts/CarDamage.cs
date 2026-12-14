using UnityEngine;

/// <summary>Vehicle health and collision response (barriers, cones, other cars). All values are Inspector fields.</summary>
[RequireComponent(typeof(CarController))]
public class CarDamage : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;
    public bool takesDamage = true;

    [Header("Damage")]
    [Tooltip("Damage taken in a light collision.")] public float minorDamage = 5f;
    [Tooltip("Damage taken in a heavy collision.")] public float majorDamage = 15f;
    [Tooltip("Global multiplier applied to all damage (1 = normal, 0.5 = half damage).")] public float damageMultiplier = 1f;

    [Header("Impact Thresholds")]
    [Tooltip("Impacts slower than this (m/s) are ignored.")] public float minImpactSpeed = 2f;
    [Tooltip("Impacts faster than this (m/s) count as heavy collisions.")] public float majorImpactSpeed = 8f;
    [Tooltip("Seconds between two damaging collisions.")] public float collisionCooldown = 0.4f;

    [Header("Slowdown On Impact (1 = no slowdown)")]
    [Range(0f, 1f)] public float minorSlowdown = 0.8f;
    [Range(0f, 1f)] public float majorSlowdown = 0.6f;

    public float Health { get; private set; }
    public float Health01 { get { return Mathf.Clamp01(Health / maxHealth); } }
    public bool IsDestroyed { get { return Health <= 0f; } }

    CarController car;
    float lastHitTime = -10f;

    void Awake() { car = GetComponent<CarController>(); Health = maxHealth; }

    void OnCollisionEnter(Collision c)
    {
        if (Time.time - lastHitTime < collisionCooldown || c.contacts.Length == 0) return;
        bool hitCar = c.collider.GetComponentInParent<CarDamage>() != null;
        Obstacle obstacle = c.collider.GetComponentInParent<Obstacle>();
        if (!hitCar && obstacle == null) return;

        float impact = Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.contacts[0].normal));
        if (impact < minImpactSpeed) return;
        lastHitTime = Time.time;

        bool major = impact >= majorImpactSpeed;
        float damage = (major ? majorDamage : minorDamage) * damageMultiplier;
        float slow = major ? majorSlowdown : minorSlowdown;
        if (obstacle != null)
        {
            damage *= obstacle.damageMultiplier;
            slow = Mathf.Lerp(1f, slow, obstacle.slowdownStrength);
        }
        car.Rb.velocity *= slow;
        if (takesDamage) Health = Mathf.Max(0f, Health - damage);
        AudioConfiguration cfg = AudioManager.Config;
        AudioManager.Collision(transform.position, major ? cfg.majorCollisionVolume : cfg.minorCollisionVolume);
    }

    public void Repair(float amount) { Health = Mathf.Min(maxHealth, Health + amount); }
    public void ResetHealth() { Health = maxHealth; }
}
