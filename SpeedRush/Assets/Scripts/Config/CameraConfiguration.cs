using UnityEngine;

/// <summary>Follow-camera settings. Assign to the CameraFollow component.</summary>
[CreateAssetMenu(fileName = "CameraConfiguration", menuName = "Speed Rush/Camera Configuration")]
public class CameraConfiguration : ScriptableObject
{
    [Header("Follow")]
    [Tooltip("Distance behind the car.")] public float distance = 7.5f;
    [Tooltip("Height above the car.")] public float height = 3.2f;
    [Tooltip("Height above the car that the camera looks at.")] public float lookHeight = 1.2f;

    [Header("Smoothing")]
    [Tooltip("How quickly the camera position follows the car.")] public float positionSmooth = 6f;
    [Tooltip("How quickly the camera swings behind the car when it turns.")] public float rotationSmooth = 5f;
    [Tooltip("How quickly the camera aims at the car.")] public float lookSmooth = 10f;

    [Header("Field Of View")]
    [Tooltip("Widen the field of view as the car speeds up.")] public bool speedBasedFov = true;
    public float baseFov = 60f;
    public float maxFov = 78f;
    [Tooltip("How quickly the field of view changes.")] public float fovSmooth = 3f;

    public void ApplyTo(CameraFollow c)
    {
        if (c == null) return;
        c.distance = distance; c.height = height; c.lookHeight = lookHeight;
        c.positionSmooth = positionSmooth; c.rotationSmooth = rotationSmooth; c.lookSmooth = lookSmooth;
        c.speedBasedFov = speedBasedFov; c.baseFov = baseFov; c.maxFov = maxFov; c.fovSmooth = fovSmooth;
    }
}
