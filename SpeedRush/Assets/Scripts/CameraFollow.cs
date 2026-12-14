using UnityEngine;

/// <summary>Third-person follow camera with speed-based field of view. All values are Inspector fields.</summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Shared Settings Asset (optional)")]
    [Tooltip("If assigned, the values below are replaced by this asset when the game starts.")]
    public CameraConfiguration configuration;

    [Header("Target")]
    [Tooltip("Set automatically by the RaceManager when the player car is spawned.")] public Transform target;
    public CarController car;

    [Header("Follow")]
    public float distance = 7.5f;
    public float height = 3.2f;
    public float lookHeight = 1.2f;

    [Header("Smoothing")]
    public float positionSmooth = 6f;
    public float rotationSmooth = 5f;
    public float lookSmooth = 10f;

    [Header("Field Of View")]
    public bool speedBasedFov = true;
    public float baseFov = 60f;
    public float maxFov = 78f;
    public float fovSmooth = 3f;

    Camera cam;
    float yaw;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (configuration != null) configuration.ApplyTo(this);
    }

    void Start() { Snap(); }
    void OnEnable() { RaceManager.OnRaceReset += Snap; }
    void OnDisable() { RaceManager.OnRaceReset -= Snap; }

    Vector3 Desired() { return target.position - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * distance + Vector3.up * height; }

    public void Snap()
    {
        if (target == null) return;
        yaw = target.eulerAngles.y;
        transform.position = Desired();
        transform.rotation = Quaternion.LookRotation(target.position + Vector3.up * lookHeight - transform.position);
    }

    void LateUpdate()
    {
        if (target == null) return;
        yaw = Mathf.LerpAngle(yaw, target.eulerAngles.y, rotationSmooth * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, Desired(), positionSmooth * Time.deltaTime);
        Quaternion look = Quaternion.LookRotation(target.position + Vector3.up * lookHeight - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, lookSmooth * Time.deltaTime);
        if (speedBasedFov && car != null)
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(baseFov, maxFov, car.SpeedKmh / car.maxSpeedKmh), fovSmooth * Time.deltaTime);
    }
}
