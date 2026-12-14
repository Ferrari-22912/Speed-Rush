using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum RaceState { Countdown, Racing, Finished }

/// <summary>
/// Race controller: spawns cars/gates from prefabs, countdown, timer, checkpoints/laps,
/// positions, win/lose conditions, pause and restart.
/// Rules come from a RaceConfiguration asset, AI opponents from an AIConfiguration asset
/// (both can be taken from the TrackConfiguration, or overridden directly on this component).
/// </summary>
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance;
    public static event Action OnRaceReset;
    public event Action<string> OnCountdownTick;

    [Header("Configuration Assets")]
    [Tooltip("This track's configuration asset. Supplies the race rules and AI list unless overridden below.")]
    public TrackConfiguration trackConfiguration;
    [Tooltip("Optional override: race rules (laps, time limit, countdown). Leave empty to use the Track Configuration's.")]
    public RaceConfiguration raceConfiguration;
    [Tooltip("Optional override: AI opponents. Leave empty to use the Track Configuration's.")]
    public AIConfiguration aiConfiguration;

    [Header("Prefabs")]
    public GameObject playerPrefab;
    [Tooltip("Default AI car, used by AI opponents that have no prefab of their own.")] public GameObject aiPrefab;
    public GameObject checkpointPrefab;
    public GameObject finishPrefab;

    [Header("Scene References")]
    [Tooltip("Gates in lap order. Element 0 is the FINISH line, then the checkpoints in driving order.")] public Transform[] checkpointPoints;
    [Tooltip("Starting grid. Element 0 is the player, 1, 2, 3... are used by the AI opponents.")] public Transform[] gridPoints;
    [Tooltip("Main waypoint loop used by the AI.")] public WaypointPath waypointPath;
    [Tooltip("Optional extra loops. AI opponents choose them with 'Waypoint Path Index' 1, 2, ...")] public WaypointPath[] extraWaypointPaths;
    public CameraFollow cameraFollow;

    [Header("Editor Gizmos")]
    public bool drawGizmos = true;

    [NonSerialized] public RacerProgress[] racers;
    [NonSerialized] public Transform[] checkpoints;

    public RaceState State { get; private set; }
    public float RaceTime { get; private set; }
    public bool IsPaused { get; private set; }
    public int PlayerPosition { get; private set; }
    public string CountdownText { get; private set; }

    RaceConfiguration activeRace;
    AIConfiguration activeAI;
    CarController[] cars;
    CarDamage[] damages;
    AICarController[] ais;
    int[] spawnGrid;
    readonly List<AIOpponentSettings> aiPlan = new List<AIOpponentSettings>();
    readonly List<int> aiPlanGrid = new List<int>();

    /// <summary>The race rules in use (never null).</summary>
    public RaceConfiguration Rules { get { if (activeRace == null) ResolveConfigurations(false); return activeRace; } }
    public int TotalLaps { get { return Rules.totalLaps; } }
    public float TimeLimitSeconds { get { return Rules.timeLimitSeconds; } }
    /// <summary>The AI list in use (never null).</summary>
    public AIConfiguration ActiveAIConfiguration { get { if (activeAI == null) ResolveConfigurations(false); return activeAI; } }

    void Awake()
    {
        Instance = this;
        PlayerPosition = 4;
        CountdownText = "";
        ResolveConfigurations(true);
        if (!ValidateSetup()) return;
        SpawnGates();
        SpawnRacers();
        if (GetComponent<EnvironmentEnhancer>() == null) gameObject.AddComponent<EnvironmentEnhancer>();
    }

    bool ready { get { return racers != null && cars != null && racers.Length > 0 && racers[0] != null && cars[0] != null; } }

    /// <summary>Chooses which race rules / AI list to use: override on this component, else the track's, else defaults.</summary>
    void ResolveConfigurations(bool warn)
    {
        activeRace = raceConfiguration;
        if (activeRace == null && trackConfiguration != null) activeRace = trackConfiguration.raceConfiguration;
        if (activeRace == null)
        {
            activeRace = ScriptableObject.CreateInstance<RaceConfiguration>();
            if (warn) Debug.LogWarning("RaceManager: no Race Configuration assigned - using default rules (3 laps, 600 s).", this);
        }

        activeAI = aiConfiguration;
        if (activeAI == null && trackConfiguration != null) activeAI = trackConfiguration.aiConfiguration;
        if (activeAI == null)
        {
            activeAI = ScriptableObject.CreateInstance<AIConfiguration>();
            if (warn) Debug.LogWarning("RaceManager: no AI Configuration assigned - the race will have no AI opponents.", this);
        }
    }

    /// <summary>Checks the Inspector references and logs a clear message for anything missing.</summary>
    bool ValidateSetup()
    {
        bool ok = true;
        if (playerPrefab == null) { Debug.LogError("RaceManager: Player Prefab is not assigned.", this); ok = false; }
        if (checkpointPrefab == null || finishPrefab == null) { Debug.LogError("RaceManager: Checkpoint Prefab / Finish Prefab are not assigned.", this); ok = false; }
        if (checkpointPoints == null || checkpointPoints.Length < 2) { Debug.LogError("RaceManager: at least 2 Checkpoint Points are needed.", this); ok = false; }
        else
        {
            for (int i = 0; i < checkpointPoints.Length; i++)
                if (checkpointPoints[i] == null) { Debug.LogError("RaceManager: Checkpoint Points element " + i + " is empty.", this); ok = false; }
        }
        if (gridPoints == null || gridPoints.Length < 1) { Debug.LogError("RaceManager: Grid Points are not assigned.", this); ok = false; }
        else
        {
            for (int i = 0; i < gridPoints.Length; i++)
                if (gridPoints[i] == null) { Debug.LogError("RaceManager: Grid Points element " + i + " is empty.", this); ok = false; }
        }
        if (cameraFollow == null) { Debug.LogError("RaceManager: Camera Follow is not assigned.", this); ok = false; }
        return ok;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    WaypointPath PathFor(int index)
    {
        if (index <= 0) return waypointPath;
        if (extraWaypointPaths != null && index - 1 < extraWaypointPaths.Length && extraWaypointPaths[index - 1] != null)
            return extraWaypointPaths[index - 1];
        Debug.LogWarning("RaceManager: Waypoint Path Index " + index + " does not exist - using the main Waypoint Path.", this);
        return waypointPath;
    }

    /// <summary>Works out which enabled AI opponents can be spawned and which grid slot each gets.</summary>
    void BuildAIPlan()
    {
        aiPlan.Clear();
        aiPlanGrid.Clear();
        List<AIOpponentSettings> list = activeAI.opponents;
        if (list == null) return;
        bool[] used = new bool[gridPoints.Length];
        used[0] = true;

        for (int i = 0; i < list.Count; i++)
        {
            AIOpponentSettings s = list[i];
            if (s == null || !s.enabled) continue;

            GameObject prefab = s.carPrefab != null ? s.carPrefab : aiPrefab;
            if (prefab == null) { Debug.LogWarning("RaceManager: AI '" + s.aiName + "' has no car prefab - skipped.", this); continue; }
            if (prefab.GetComponent<CarController>() == null || prefab.GetComponent<AICarController>() == null ||
                prefab.GetComponent<RacerProgress>() == null || prefab.GetComponent<CarDamage>() == null)
            {
                Debug.LogWarning("RaceManager: prefab of AI '" + s.aiName + "' needs CarController, AICarController, RacerProgress and CarDamage - skipped.", this);
                continue;
            }

            int g = s.gridPosition;
            if (g < 1 || g >= gridPoints.Length || used[g])
            {
                int free = -1;
                for (int k = 1; k < used.Length; k++) if (!used[k]) { free = k; break; }
                if (free < 0) { Debug.LogWarning("RaceManager: not enough Grid Points - AI '" + s.aiName + "' skipped. Add more Grid Points.", this); continue; }
                g = free;
            }
            used[g] = true;
            aiPlan.Add(s);
            aiPlanGrid.Add(g);
        }
    }

    void SpawnGates()
    {
        checkpoints = new Transform[checkpointPoints.Length];
        for (int i = 0; i < checkpointPoints.Length; i++)
        {
            GameObject prefab = (i == 0) ? finishPrefab : checkpointPrefab;
            GameObject g = Instantiate(prefab, checkpointPoints[i].position, checkpointPoints[i].rotation) as GameObject;
            g.name = (i == 0) ? "FinishGate" : "Checkpoint_" + i;
            CheckpointTrigger trig = g.GetComponent<CheckpointTrigger>();
            if (trig == null) trig = g.AddComponent<CheckpointTrigger>();
            trig.index = i;
            checkpoints[i] = g.transform;
        }
    }

    void SpawnRacers()
    {
        BuildAIPlan();
        int n = 1 + aiPlan.Count;
        racers = new RacerProgress[n];
        cars = new CarController[n];
        damages = new CarDamage[n];
        ais = new AICarController[n];
        spawnGrid = new int[n];
        spawnGrid[0] = 0;

        GameObject p = Instantiate(playerPrefab, gridPoints[0].position, gridPoints[0].rotation) as GameObject;
        p.name = "Player Car";
        Register(0, p);
        cameraFollow.target = p.transform;
        cameraFollow.car = cars[0];

        for (int i = 0; i < aiPlan.Count; i++)
        {
            AIOpponentSettings s = aiPlan[i];
            int grid = aiPlanGrid[i];
            GameObject prefab = s.carPrefab != null ? s.carPrefab : aiPrefab;
            GameObject a = Instantiate(prefab, gridPoints[grid].position, gridPoints[grid].rotation) as GameObject;
            a.name = s.aiName;
            spawnGrid[i + 1] = grid;
            Register(i + 1, a);

            AICarController ai = ais[i + 1];
            ai.path = PathFor(s.waypointPathIndex);
            ai.racerName = s.aiName;
            ai.topSpeedKmh = s.maxSpeedKmh;
            ai.acceleration = s.acceleration;
            ai.braking = s.braking;
            ai.steeringSensitivity = s.steeringSensitivity;
            ai.laneOffset = s.laneOffset;
            ai.cornerSpeedFactor = s.cornerSpeedFactor;
            racers[i + 1].racerName = s.aiName;
            if (ai.bodyRenderer != null) ai.bodyRenderer.material.color = s.carColor;
        }
    }

    void Register(int i, GameObject go)
    {
        racers[i] = go.GetComponent<RacerProgress>();
        cars[i] = go.GetComponent<CarController>();
        damages[i] = go.GetComponent<CarDamage>();
        ais[i] = go.GetComponent<AICarController>();
    }

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (!ready) { Debug.LogError("RaceManager: the race could not start - see the errors above.", this); return; }
        ResetRace();
        StartCoroutine(CountdownRoutine());
    }

    void Update()
    {
        if (!ready) return;
        if (State == RaceState.Racing && !IsPaused)
        {
            RaceTime += Time.deltaTime;
            float limit = TimeLimitSeconds;
            if (limit > 0f && RaceTime >= limit) EndRace(false, Rules.timeExpiredMessage);
            else if (damages[0].IsDestroyed) EndRace(false, Rules.vehicleDestroyedMessage);
        }
        if (State != RaceState.Finished) PlayerPosition = ComputePosition(racers[0]);
    }

    IEnumerator CountdownRoutine()
    {
        RaceConfiguration r = Rules;
        State = RaceState.Countdown;
        Tick("");
        yield return new WaitForSeconds(r.countdownStartDelay);
        for (int i = r.countdownFrom; i > 0; i--)
        {
            Tick(i.ToString());
            AudioManager.Beep();
            yield return new WaitForSeconds(r.countdownStepSeconds);
        }
        Tick("GO!");
        AudioManager.Go();
        for (int i = 0; i < cars.Length; i++) cars[i].canDrive = true;
        State = RaceState.Racing;
        yield return new WaitForSeconds(r.goDisplaySeconds);
        Tick("");
    }

    void Tick(string text)
    {
        CountdownText = text;
        if (OnCountdownTick != null) OnCountdownTick(text);
    }

    public void OnCheckpointCrossed(RacerProgress racer, int index)
    {
        if (State != RaceState.Racing) return;
        bool valid = racer.HitCheckpoint(index, checkpoints.Length, TotalLaps, RaceTime);
        if (!valid) return;
        if (racer.isPlayer && !racer.Finished) AudioManager.Checkpoint();
        if (racer.Finished)
        {
            if (racer.isPlayer) EndRace(true, Rules.winMessage);
            else EndRace(false, string.Format(Rules.aiWonMessage, racer.racerName));
        }
    }

    void EndRace(bool won, string status)
    {
        if (State == RaceState.Finished) return;
        State = RaceState.Finished;
        for (int i = 0; i < cars.Length; i++) cars[i].canDrive = false;
        int pos = won ? 1 : ComputePosition(racers[0]);
        PlayerPosition = pos;
        float time = won ? racers[0].FinishTime : RaceTime;
        GameManager.SetResult(won, pos, racers.Length, time, racers[0].LapsCompleted(TotalLaps), TotalLaps, status);
        if (won) AudioManager.Win(); else AudioManager.Lose();
        StartCoroutine(ShowResults());
    }

    IEnumerator ShowResults()
    {
        yield return new WaitForSecondsRealtime(Rules.resultsDelay);
        GameManager.LoadScene(GameManager.ResultsScene);
    }

    float Score(RacerProgress r)
    {
        Transform cp = checkpoints[r.NextCheckpoint % checkpoints.Length];
        return r.CheckpointsPassed * 100000f - Vector3.Distance(r.transform.position, cp.position);
    }

    bool IsAhead(RacerProgress a, RacerProgress b)
    {
        if (a.Finished && b.Finished) return a.FinishTime < b.FinishTime;
        if (a.Finished) return true;
        if (b.Finished) return false;
        return Score(a) > Score(b);
    }

    int ComputePosition(RacerProgress me)
    {
        int pos = 1;
        for (int i = 0; i < racers.Length; i++) if (racers[i] != me && IsAhead(racers[i], me)) pos++;
        return pos;
    }

    public void SetPaused(bool paused)
    {
        if (State == RaceState.Finished) return;
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
    }

    public void RestartRace()
    {
        if (!ready) return;
        StopAllCoroutines();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;
        ResetRace();
        StartCoroutine(CountdownRoutine());
    }

    void ResetRace()
    {
        RaceTime = 0f;
        State = RaceState.Countdown;
        PlayerPosition = racers.Length;
        for (int i = 0; i < racers.Length; i++)
        {
            Transform grid = gridPoints[spawnGrid[i]];
            cars[i].ResetCar(grid.position, grid.rotation);
            cars[i].canDrive = false;
            damages[i].ResetHealth();
            racers[i].ResetProgress();
            if (ais[i] != null) ais[i].ResetAI();
        }
        if (OnRaceReset != null) OnRaceReset();
    }

    // ------------------------------------------------------------------ editor gizmos

    void OnDrawGizmos()
    {
        if (!drawGizmos) return;

        if (checkpointPoints != null)
        {
            Matrix4x4 old = Gizmos.matrix;
            for (int i = 0; i < checkpointPoints.Length; i++)
            {
                Transform t = checkpointPoints[i];
                if (t == null) continue;
                Gizmos.color = (i == 0) ? Color.white : Color.cyan;
                Gizmos.matrix = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
                Gizmos.DrawWireCube(new Vector3(0f, 2f, 0f), new Vector3(14f, 4f, 0.5f));
                Gizmos.matrix = old;
                Transform next = checkpointPoints[(i + 1) % checkpointPoints.Length];
                if (next != null) Gizmos.DrawLine(t.position + Vector3.up * 2f, next.position + Vector3.up * 2f);
#if UNITY_EDITOR
                UnityEditor.Handles.Label(t.position + Vector3.up * 4.5f, i == 0 ? "FINISH (0)" : "Checkpoint " + i);
#endif
            }
            Gizmos.matrix = old;
        }

        if (gridPoints != null)
        {
            for (int i = 0; i < gridPoints.Length; i++)
            {
                if (gridPoints[i] == null) continue;
                Gizmos.color = (i == 0) ? Color.green : Color.yellow;
                Gizmos.DrawWireSphere(gridPoints[i].position + Vector3.up * 0.5f, 1f);
                Gizmos.DrawRay(gridPoints[i].position + Vector3.up * 0.5f, gridPoints[i].forward * 3f);
#if UNITY_EDITOR
                UnityEditor.Handles.Label(gridPoints[i].position + Vector3.up * 2f, i == 0 ? "Player Start" : "Grid " + i);
#endif
            }
        }
    }
}
