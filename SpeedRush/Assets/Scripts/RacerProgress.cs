using UnityEngine;

/// <summary>Per-car checkpoint and lap progress. Checkpoints must be crossed in order.</summary>
public class RacerProgress : MonoBehaviour
{
    public string racerName = "Racer";
    public bool isPlayer;

    public int Lap { get; private set; }
    public int NextCheckpoint { get; private set; }
    public int CheckpointsPassed { get; private set; }
    public bool Finished { get; private set; }
    public float FinishTime { get; private set; }

    void Awake() { ResetProgress(); }

    public int LapsCompleted(int totalLaps) { return Mathf.Clamp(Lap - 1, 0, totalLaps); }

    public void ResetProgress()
    {
        Lap = 1; NextCheckpoint = 1; CheckpointsPassed = 0; Finished = false; FinishTime = 0f;
    }

    /// <summary>Returns true when the expected checkpoint was crossed. Index 0 is the finish line.</summary>
    public bool HitCheckpoint(int index, int totalCheckpoints, int totalLaps, float raceTime)
    {
        if (Finished) return false;
        if (index != NextCheckpoint % totalCheckpoints) return false;
        CheckpointsPassed++;
        if (index == 0)
        {
            Lap++;
            NextCheckpoint = 1;
            if (Lap > totalLaps) { Finished = true; FinishTime = raceTime; }
        }
        else NextCheckpoint++;
        return true;
    }
}
