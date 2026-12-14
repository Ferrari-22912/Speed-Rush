using UnityEngine;

/// <summary>Waypoint-based AI driver: steers to the next waypoint, slows in corners, recovers when stuck. Offline.
/// The values are normally set by the RaceManager from the AIConfiguration list.</summary>
[RequireComponent(typeof(CarController))]
public class AICarController : MonoBehaviour
{
    [Header("Identity")]
    public WaypointPath path;
    public string racerName = "AI Racer";
    public Renderer bodyRenderer;

    [Header("Driving")]
    public float topSpeedKmh = 110f;
    [Range(0f, 1f)] public float acceleration = 1f;
    [Range(0f, 1f)] public float braking = 1f;
    [Range(0.1f, 2f)] public float steeringSensitivity = 1f;
    public float cornerSpeedFactor = 0.5f;
    public float laneOffset = 0f;

    [Header("Navigation")]
    public float reachDistance = 14f;
    public int lookAheadWaypoints = 3;
    [Tooltip("Speed (km/h) below which the car counts as stuck.")] public float stuckSpeed = 3f;
    [Tooltip("Seconds stuck before the car is put back on the path.")] public float stuckSeconds = 3f;

    CarController car;
    int index;
    float stuckTimer;

    void Awake() { car = GetComponent<CarController>(); }
    void Start() { ResetAI(); }

    public void ResetAI()
    {
        stuckTimer = 0f;
        if (path != null && path.Count > 0) index = path.FindStartIndex(transform.position, transform.forward);
    }

    void FixedUpdate()
    {
        if (path == null || path.Count == 0 || !car.canDrive) { car.SetInputs(0f, 0f, false); return; }

        Vector3 target = path.GetPoint(index, laneOffset);
        Vector3 to = target - transform.position; to.y = 0f;
        if (to.magnitude < reachDistance)
        {
            index = path.Next(index);
            target = path.GetPoint(index, laneOffset);
            to = target - transform.position; to.y = 0f;
        }

        float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
        float steer = Mathf.Clamp(angle / car.maxSteerAngle * steeringSensitivity, -1f, 1f);

        Vector3 ahead = path.GetPoint(index + lookAheadWaypoints, laneOffset);
        Vector3 d2 = ahead - target; d2.y = 0f;
        float sharpness = Mathf.Clamp01(Vector3.Angle(to, d2) / 45f);
        float targetSpeed = Mathf.Lerp(topSpeedKmh, topSpeedKmh * cornerSpeedFactor, sharpness);
        targetSpeed *= Mathf.Lerp(1f, 0.75f, Mathf.Abs(steer));
        targetSpeed = Mathf.Min(targetSpeed, car.maxSpeedKmh);

        float speed = car.SpeedKmh;
        float throttle = speed < targetSpeed ? acceleration : (speed > targetSpeed + 10f ? -braking : 0f);
        car.SetInputs(throttle, steer, false);

        if (speed < stuckSpeed) stuckTimer += Time.fixedDeltaTime; else stuckTimer = 0f;
        if (stuckTimer > stuckSeconds)
        {
            stuckTimer = 0f;
            int prev = (index + path.Count - 1) % path.Count;
            Vector3 pos = path.GetPoint(prev, 0f) + Vector3.up;
            Vector3 dir = path.GetPoint(index, 0f) - pos; dir.y = 0f;
            car.ResetCar(pos, Quaternion.LookRotation(dir));
            car.canDrive = true;
        }
    }
}
