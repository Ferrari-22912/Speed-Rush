using UnityEngine;

/// <summary>Checkpoint gate trigger. Index 0 is the finish line.</summary>
public class CheckpointTrigger : MonoBehaviour
{
    public int index;

    void OnTriggerEnter(Collider other)
    {
        RacerProgress racer = other.GetComponentInParent<RacerProgress>();
        if (racer != null && RaceManager.Instance != null) RaceManager.Instance.OnCheckpointCrossed(racer, index);
    }
}
