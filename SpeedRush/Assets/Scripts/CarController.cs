using UnityEngine;

/// <summary>
/// WheelCollider arcade car physics shared by the player and AI cars.
/// Acceleration, speed limit, brake, reverse, steering, drift (handbrake), traction control, flip recovery.
/// Every tuning value is editable in the Inspector (or in a shared CarConfiguration asset).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Shared Settings Asset (optional)")]
    [Tooltip("If assigned, the values below are replaced by this asset when the game starts. Leave empty to edit the values on this component.")]
    public CarConfiguration configuration;

    [Header("Wheel Colliders")]
    public WheelCollider frontLeft;
    public WheelCollider frontRight;
    public WheelCollider rearLeft;
    public WheelCollider rearRight;

    [Header("Wheel Meshes (visual)")]
    public Transform frontLeftMesh;
    public Transform frontRightMesh;
    public Transform rearLeftMesh;
    public Transform rearRightMesh;

    [Header("Speed")]
    public float maxSpeedKmh = 150f;
    public float maxReverseSpeedKmh = 40f;

    [Header("Engine")]
    public float maxMotorTorque = 650f;
    public float throttleResponse = 2.5f;
    public float reverseTorqueFactor = 0.5f;
    public float throttleReleaseMultiplier = 2f;

    [Header("Brakes")]
    public float brakeTorque = 2200f;
    public float handbrakeTorque = 6000f;
    public float coastBrakeTorque = 120f;

    [Header("Steering")]
    public float maxSteerAngle = 32f;
    public float steerSpeed = 140f;
    [Range(0.05f, 1f)] public float highSpeedSteerFactor = 0.35f;

    [Header("Wheel Friction (optional override)")]
    public bool overrideWheelFriction = false;
    public float frontSidewaysStiffness = 1f;
    public float rearSidewaysStiffness = 1f;

    [Header("Drift")]
    public float driftSidewaysStiffness = 0.45f;
    public float driftStiffnessChangeRate = 6f;
    public float driftYawAssist = 2500f;
    public float driftYawMinSpeed = 25f;
    public float driftDetectSpeed = 20f;
    public float driftSlideThreshold = 3.5f;

    [Header("Traction & Downforce")]
    public float tractionSlipLimit = 0.6f;
    public float tractionTorqueFactor = 0.4f;
    public float downforce = 40f;
    public Vector3 centerOfMassOffset = new Vector3(0f, 0.1f, 0f);

    [Header("Flip Recovery")]
    [Range(-1f, 1f)] public float flipUpThreshold = 0.35f;
    public float flipMaxSpeed = 12f;
    public float flipDelay = 2.5f;
    public float flipLift = 1.2f;

    [Header("State")]
    public bool canDrive = true;

    public float ThrottleAmount { get { return throttleInput; } }
    public bool HandbrakeActive { get { return handbrakeInput; } }

    public Rigidbody Rb { get; private set; }
    public bool IsDrifting { get; private set; }
    public float SpeedKmh { get { return Rb.velocity.magnitude * 3.6f; } }
    public float ForwardSpeedKmh { get { return Vector3.Dot(Rb.velocity, transform.forward) * 3.6f; } }

    float throttleInput, steerInput, smoothThrottle, steerAngle, flipTimer;
    float normalRearStiffness = 1f;
    bool handbrakeInput;

    void Awake()
    {
        Rb = GetComponent<Rigidbody>();
        if (configuration != null) configuration.ApplyTo(this);
        ApplyVehicleProfileStats();
        if (overrideWheelFriction) ApplyWheelFriction();
        Rb.centerOfMass = centerOfMassOffset;
        normalRearStiffness = rearLeft.sidewaysFriction.stiffness;

        // Detailed sports-car visuals (BMW / Mercedes styling) are built at runtime.
        if (GetComponent<CarVisualBuilder>() == null) gameObject.AddComponent<CarVisualBuilder>();
    }

    /// <summary>
    /// Optional: when VisualUpgradeConfiguration.applyVehicleStats is ticked, the selected car's
    /// display stats slightly scale the driving values. Disabled by default, so the original
    /// driving defaults are untouched unless the player explicitly enables it.
    /// </summary>
    void ApplyVehicleProfileStats()
    {
        VisualUpgradeConfiguration cfg = VisualUpgradeSettings.Get();
        if (!cfg.applyVehicleStats) return;
        if (GetComponent<PlayerCarController>() == null) return;

        CarProfile p = CarCatalog.Selected;
        float k = cfg.maxStatInfluence;
        maxSpeedKmh *= 1f + ((p.topSpeed - 75f) / 100f) * k;
        maxMotorTorque *= 1f + ((p.acceleration - 75f) / 100f) * k;
        maxSteerAngle *= 1f + ((p.handling - 75f) / 100f) * k;
        brakeTorque *= 1f + ((p.braking - 75f) / 100f) * k;
    }

    /// <summary>Sets front/rear sideways stiffness from the override values.</summary>
    void ApplyWheelFriction()
    {
        SetSideways(frontLeft, frontSidewaysStiffness);
        SetSideways(frontRight, frontSidewaysStiffness);
        SetSideways(rearLeft, rearSidewaysStiffness);
        SetSideways(rearRight, rearSidewaysStiffness);
    }

    static void SetSideways(WheelCollider w, float stiffness)
    {
        if (w == null) return;
        WheelFrictionCurve f = w.sidewaysFriction;
        f.stiffness = stiffness;
        w.sidewaysFriction = f;
    }

    /// <summary>Restores every tuning value to the original game defaults (used by the Reset button in the Inspector).</summary>
    public void ResetToDefaultValues()
    {
        CarConfiguration defaults = ScriptableObject.CreateInstance<CarConfiguration>();
        defaults.ApplyTo(this);
        DestroyImmediate(defaults);
    }

    public void SetInputs(float throttle, float steer, bool handbrake)
    {
        throttleInput = Mathf.Clamp(throttle, -1f, 1f);
        steerInput = Mathf.Clamp(steer, -1f, 1f);
        handbrakeInput = handbrake;
    }

    void FixedUpdate()
    {
        float speed = SpeedKmh;
        float fwd = ForwardSpeedKmh;
        float t = canDrive ? throttleInput : 0f;
        float st = canDrive ? steerInput : 0f;
        bool hb = canDrive && handbrakeInput;
        float dt = Time.fixedDeltaTime;
        float motor = 0f, brake = 0f;

        if (!canDrive) { brake = brakeTorque; smoothThrottle = 0f; }
        else if (t > 0.01f)
        {
            if (fwd < -2f) brake = brakeTorque;
            else
            {
                smoothThrottle = Mathf.MoveTowards(smoothThrottle, t, throttleResponse * dt);
                motor = smoothThrottle * maxMotorTorque;
                if (speed >= maxSpeedKmh) motor = 0f;
            }
        }
        else if (t < -0.01f)
        {
            smoothThrottle = 0f;
            if (fwd > 2f) brake = -t * brakeTorque;
            else if (-fwd < maxReverseSpeedKmh) motor = t * maxMotorTorque * reverseTorqueFactor;
        }
        else
        {
            smoothThrottle = Mathf.MoveTowards(smoothThrottle, 0f, throttleResponse * throttleReleaseMultiplier * dt);
            brake = coastBrakeTorque;
        }

        float speedFactor = Mathf.Lerp(1f, highSpeedSteerFactor, Mathf.Clamp01(speed / maxSpeedKmh));
        steerAngle = Mathf.MoveTowards(steerAngle, st * maxSteerAngle * speedFactor, steerSpeed * dt);
        frontLeft.steerAngle = steerAngle;
        frontRight.steerAngle = steerAngle;

        ApplyWheel(frontLeft, motor, brake);
        ApplyWheel(frontRight, motor, brake);
        ApplyWheel(rearLeft, hb ? 0f : motor, hb ? handbrakeTorque : brake);
        ApplyWheel(rearRight, hb ? 0f : motor, hb ? handbrakeTorque : brake);

        float target = hb ? driftSidewaysStiffness : normalRearStiffness;
        SetRearStiffness(Mathf.MoveTowards(rearLeft.sidewaysFriction.stiffness, target, driftStiffnessChangeRate * dt));
        if (hb && speed > driftYawMinSpeed) Rb.AddTorque(Vector3.up * st * driftYawAssist);

        Vector3 local = transform.InverseTransformDirection(Rb.velocity);
        IsDrifting = speed > driftDetectSpeed && (hb || Mathf.Abs(local.x) > driftSlideThreshold);
        Rb.AddForce(-transform.up * downforce * Rb.velocity.magnitude);
    }

    void ApplyWheel(WheelCollider w, float motor, float brake)
    {
        float m = motor;
        WheelHit hit;
        if (Mathf.Abs(m) > 0.01f && w.GetGroundHit(out hit) && Mathf.Abs(hit.forwardSlip) > tractionSlipLimit)
            m *= tractionTorqueFactor;
        w.motorTorque = m;
        w.brakeTorque = brake;
    }

    void SetRearStiffness(float value)
    {
        WheelFrictionCurve l = rearLeft.sidewaysFriction; l.stiffness = value; rearLeft.sidewaysFriction = l;
        WheelFrictionCurve r = rearRight.sidewaysFriction; r.stiffness = value; rearRight.sidewaysFriction = r;
    }

    void Update()
    {
        UpdatePose(frontLeft, frontLeftMesh);
        UpdatePose(frontRight, frontRightMesh);
        UpdatePose(rearLeft, rearLeftMesh);
        UpdatePose(rearRight, rearRightMesh);

        if (Vector3.Dot(transform.up, Vector3.up) < flipUpThreshold && SpeedKmh < flipMaxSpeed)
        {
            flipTimer += Time.deltaTime;
            if (flipTimer > flipDelay)
            {
                flipTimer = 0f;
                ResetCar(transform.position + Vector3.up * flipLift, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            }
        }
        else flipTimer = 0f;
    }

    void UpdatePose(WheelCollider c, Transform mesh)
    {
        if (c == null || mesh == null) return;
        Vector3 p; Quaternion q;
        c.GetWorldPose(out p, out q);
        mesh.position = p;
        mesh.rotation = q;
    }

    public void ResetCar(Vector3 position, Quaternion rotation)
    {
        Rb.velocity = Vector3.zero;
        Rb.angularVelocity = Vector3.zero;
        Rb.position = position; Rb.rotation = rotation;
        transform.position = position; transform.rotation = rotation;
        Physics.SyncTransforms();
        smoothThrottle = 0f; steerAngle = 0f; throttleInput = 0f; steerInput = 0f; handbrakeInput = false; flipTimer = 0f;
        WheelCollider[] ws = { frontLeft, frontRight, rearLeft, rearRight };
        foreach (WheelCollider w in ws) { w.motorTorque = 0f; w.brakeTorque = brakeTorque; w.steerAngle = 0f; }
    }
}
