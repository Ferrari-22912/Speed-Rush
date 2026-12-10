using UnityEngine;

/// <summary>Reads the keyboard and drives the CarController.</summary>
[RequireComponent(typeof(CarController))]
public class PlayerCarController : MonoBehaviour
{
    CarController car;
    void Awake() { car = GetComponent<CarController>(); }
    void Update() { car.SetInputs(GameInput.Throttle(), GameInput.Steer(), GameInput.Handbrake()); }
}
