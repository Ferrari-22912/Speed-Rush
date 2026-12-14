using UnityEngine;

/// <summary>Rotates an object continuously (showroom car, pickups).</summary>
public class Rotator : MonoBehaviour
{
    public Vector3 degreesPerSecond = new Vector3(0f, 25f, 0f);
    void Update() { transform.Rotate(degreesPerSecond * Time.deltaTime, Space.World); }
}
