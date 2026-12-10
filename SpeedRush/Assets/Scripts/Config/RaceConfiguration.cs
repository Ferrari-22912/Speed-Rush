using UnityEngine;

/// <summary>Race rules: laps, time limit, countdown and result messages. Shared by all tracks (or make one per track).</summary>
[CreateAssetMenu(fileName = "RaceConfiguration", menuName = "Speed Rush/Race Configuration")]
public class RaceConfiguration : ScriptableObject
{
    [Header("Rules")]
    [Range(1, 20)] [Tooltip("Number of laps to finish the race.")] public int totalLaps = 3;
    [Tooltip("Race time limit in seconds. 0 = no time limit. (600 = 10 minutes, 300 = 5 minutes)")] public float timeLimitSeconds = 600f;
    [Tooltip("Seconds to wait after the race ends before the Results screen opens.")] public float resultsDelay = 2.5f;

    [Header("Countdown")]
    [Tooltip("Seconds of silence before the countdown numbers start.")] public float countdownStartDelay = 1f;
    [Range(0, 10)] [Tooltip("The countdown starts from this number (3 = 3, 2, 1, GO!).")] public int countdownFrom = 3;
    [Tooltip("Seconds each countdown number stays on screen.")] public float countdownStepSeconds = 1f;
    [Tooltip("Seconds the GO! message stays on screen.")] public float goDisplaySeconds = 1f;

    [Header("Result Messages")]
    public string winMessage = "Race Completed - You Win!";
    public string timeExpiredMessage = "Race Failed - Time Expired";
    public string vehicleDestroyedMessage = "Race Failed - Vehicle Destroyed";
    [Tooltip("{0} is replaced by the name of the AI that finished first.")] public string aiWonMessage = "Race Over - {0} finished first";
}
