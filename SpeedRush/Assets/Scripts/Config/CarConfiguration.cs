using UnityEngine;

/// <summary>
/// Shared car tuning. Assign this asset to the "Configuration" slot of a CarController
/// (PlayerCar and AICar prefabs use the same asset). Default values = the original game values.
/// </summary>
[CreateAssetMenu(fileName = "CarConfiguration", menuName = "Speed Rush/Car Configuration")]
public class CarConfiguration : ScriptableObject
{
    [Header("Speed")]
    [Tooltip("Top speed in km/h.")] public float maxSpeedKmh = 150f;
    [Tooltip("Top reverse speed in km/h.")] public float maxReverseSpeedKmh = 40f;

    [Header("Engine")]
    [Tooltip("Motor / acceleration torque applied to each wheel at full throttle.")] public float maxMotorTorque = 650f;
    [Tooltip("How fast the throttle ramps up (higher = snappier acceleration).")] public float throttleResponse = 2.5f;
    [Tooltip("Reverse torque as a fraction of the forward motor torque.")] public float reverseTorqueFactor = 0.5f;
    [Tooltip("Throttle fades out this many times faster than it ramps up when you release the pedal.")] public float throttleReleaseMultiplier = 2f;

    [Header("Brakes")]
    [Tooltip("Brake torque when braking.")] public float brakeTorque = 2200f;
    [Tooltip("Rear wheel brake torque while the handbrake is held.")] public float handbrakeTorque = 6000f;
    [Tooltip("Light braking when no pedal is pressed (engine braking).")] public float coastBrakeTorque = 120f;

    [Header("Steering")]
    [Tooltip("Maximum front wheel steering angle in degrees.")] public float maxSteerAngle = 32f;
    [Tooltip("Steering smoothing: degrees per second the wheels turn towards the target angle.")] public float steerSpeed = 140f;
    [Range(0.05f, 1f)] [Tooltip("Steering strength at top speed (1 = same as standing still).")] public float highSpeedSteerFactor = 0.35f;

    [Header("Wheel Friction (optional override)")]
    [Tooltip("Tick to replace the WheelCollider sideways stiffness values stored on the prefab.")] public bool overrideWheelFriction = false;
    [Tooltip("Front wheel sideways friction stiffness (only used if override is ticked).")] public float frontSidewaysStiffness = 1f;
    [Tooltip("Rear wheel sideways friction stiffness (only used if override is ticked).")] public float rearSidewaysStiffness = 1f;

    [Header("Drift")]
    [Tooltip("Rear sideways stiffness while the handbrake is held (lower = more slide).")] public float driftSidewaysStiffness = 0.45f;
    [Tooltip("How fast rear stiffness blends between normal and drift.")] public float driftStiffnessChangeRate = 6f;
    [Tooltip("Extra yaw torque applied while drifting.")] public float driftYawAssist = 2500f;
    [Tooltip("Minimum speed (km/h) for the yaw assist to work.")] public float driftYawMinSpeed = 25f;
    [Tooltip("Minimum speed (km/h) before the car counts as drifting (tyre squeal).")] public float driftDetectSpeed = 20f;
    [Tooltip("Sideways speed (m/s) at which the car counts as drifting.")] public float driftSlideThreshold = 3.5f;

    [Header("Traction & Downforce")]
    [Tooltip("Wheel forward slip above this value triggers traction control.")] public float tractionSlipLimit = 0.6f;
    [Tooltip("Motor torque multiplier while traction control is active.")] public float tractionTorqueFactor = 0.4f;
    [Tooltip("Downward force proportional to speed.")] public float downforce = 40f;
    [Tooltip("Centre of mass offset (lower = more stable).")] public Vector3 centerOfMassOffset = new Vector3(0f, 0.1f, 0f);

    [Header("Flip Recovery")]
    [Range(-1f, 1f)] [Tooltip("Car counts as flipped when its up-vector dot product is below this.")] public float flipUpThreshold = 0.35f;
    [Tooltip("Only recover when slower than this speed (km/h).")] public float flipMaxSpeed = 12f;
    [Tooltip("Seconds flipped before the car is put back on its wheels.")] public float flipDelay = 2.5f;
    [Tooltip("Height added when the car is put back on its wheels.")] public float flipLift = 1.2f;

    /// <summary>Copies every value of this asset into the given car.</summary>
    public void ApplyTo(CarController c)
    {
        if (c == null) return;
        c.maxSpeedKmh = maxSpeedKmh;
        c.maxReverseSpeedKmh = maxReverseSpeedKmh;
        c.maxMotorTorque = maxMotorTorque;
        c.throttleResponse = throttleResponse;
        c.reverseTorqueFactor = reverseTorqueFactor;
        c.throttleReleaseMultiplier = throttleReleaseMultiplier;
        c.brakeTorque = brakeTorque;
        c.handbrakeTorque = handbrakeTorque;
        c.coastBrakeTorque = coastBrakeTorque;
        c.maxSteerAngle = maxSteerAngle;
        c.steerSpeed = steerSpeed;
        c.highSpeedSteerFactor = highSpeedSteerFactor;
        c.overrideWheelFriction = overrideWheelFriction;
        c.frontSidewaysStiffness = frontSidewaysStiffness;
        c.rearSidewaysStiffness = rearSidewaysStiffness;
        c.driftSidewaysStiffness = driftSidewaysStiffness;
        c.driftStiffnessChangeRate = driftStiffnessChangeRate;
        c.driftYawAssist = driftYawAssist;
        c.driftYawMinSpeed = driftYawMinSpeed;
        c.driftDetectSpeed = driftDetectSpeed;
        c.driftSlideThreshold = driftSlideThreshold;
        c.tractionSlipLimit = tractionSlipLimit;
        c.tractionTorqueFactor = tractionTorqueFactor;
        c.downforce = downforce;
        c.centerOfMassOffset = centerOfMassOffset;
        c.flipUpThreshold = flipUpThreshold;
        c.flipMaxSpeed = flipMaxSpeed;
        c.flipDelay = flipDelay;
        c.flipLift = flipLift;
    }
}
