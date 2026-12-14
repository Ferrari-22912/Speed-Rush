using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Editor-only checks (menu: SpeedRush > Validate, and buttons in the Inspectors). They only read data and write to the Console.</summary>
public static class SpeedRushValidator
{
    static int errors;
    static int warnings;

    static void Error(string msg, Object ctx) { errors++; Debug.LogError("[Speed Rush] " + msg, ctx); }
    static void Warn(string msg, Object ctx) { warnings++; Debug.LogWarning("[Speed Rush] " + msg, ctx); }
    static void Info(string msg) { Debug.Log("[Speed Rush] " + msg); }
    static void Begin() { errors = 0; warnings = 0; }
    static void Summary(string what)
    {
        string text = what + ": " + errors + " error(s), " + warnings + " warning(s).";
        if (errors > 0) Debug.LogError("[Speed Rush] " + text);
        else if (warnings > 0) Debug.LogWarning("[Speed Rush] " + text);
        else Debug.Log("[Speed Rush] " + text + " Everything looks good.");
    }

    // ------------------------------------------------------------------ menu

    [MenuItem("SpeedRush/Validate/Validate Current Scene", false, 20)]
    public static void ValidateCurrentSceneMenu()
    {
        Begin();
        ValidateActiveScene();
        Summary("Scene '" + SceneManager.GetActiveScene().name + "'");
    }

    [MenuItem("SpeedRush/Validate/Validate Prefabs And Configuration Assets", false, 21)]
    public static void ValidatePrefabsMenu()
    {
        Begin();
        ValidatePrefabs();
        ValidateAssets();
        Summary("Prefabs and assets");
    }

    [MenuItem("SpeedRush/Validate/Validate All Scenes (opens each scene)", false, 22)]
    public static void ValidateAllScenesMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string original = SceneManager.GetActiveScene().path;
        Begin();
        for (int i = 0; i < SpeedRushSetup.AllScenePaths.Length; i++)
        {
            string p = SpeedRushSetup.AllScenePaths[i];
            if (!File.Exists(p)) { Warn("Scene not found: " + p, null); continue; }
            EditorSceneManager.OpenScene(p, OpenSceneMode.Single);
            Info("Checking " + p);
            ValidateActiveScene();
        }
        ValidatePrefabs();
        ValidateAssets();
        if (!string.IsNullOrEmpty(original) && File.Exists(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        Summary("All scenes, prefabs and assets");
    }

    // ------------------------------------------------------------------ scene

    static void ValidateActiveScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        string n = scene.name;

        if (n == "MainMenu" && Object.FindObjectOfType<MainMenuManager>() == null)
            Warn("MainMenu has no saved UI. Run SpeedRush > Setup > Run Full Setup.", null);
        if (n == "TrackSelection" && Object.FindObjectOfType<TrackSelectionManager>() == null)
            Warn("TrackSelection has no saved UI. Run SpeedRush > Setup > Run Full Setup.", null);
        if (n == "Results" && Object.FindObjectOfType<ResultsManager>() == null)
            Warn("Results has no saved UI. Run SpeedRush > Setup > Run Full Setup.", null);

        if (n.StartsWith("Gameplay"))
        {
            if (Object.FindObjectOfType<RaceUIManager>() == null) Warn(n + " has no saved HUD. Run SpeedRush > Setup > Run Full Setup.", null);
            RaceManager rm = Object.FindObjectOfType<RaceManager>();
            if (rm == null) Error(n + " has no RaceManager.", null);
            else ValidateRaceManager(rm);
        }

        if (Object.FindObjectOfType<AudioManager>() == null) Warn("Scene '" + n + "' has no AudioManager.", null);
    }

    public static void ValidateRaceManagerButton(RaceManager rm)
    {
        Begin();
        ValidateRaceManager(rm);
        Summary("RaceManager");
    }

    public static void ValidateRaceManager(RaceManager rm)
    {
        if (rm.playerPrefab == null) Error("RaceManager: Player Prefab is empty.", rm);
        else ValidateCarPrefab(rm.playerPrefab, false, rm);
        if (rm.checkpointPrefab == null) Error("RaceManager: Checkpoint Prefab is empty.", rm);
        if (rm.finishPrefab == null) Error("RaceManager: Finish Prefab is empty.", rm);
        if (rm.cameraFollow == null) Error("RaceManager: Camera Follow is empty.", rm);
        if (rm.waypointPath == null) Error("RaceManager: Waypoint Path is empty.", rm);
        else if (rm.waypointPath.Count < 3) Error("RaceManager: the Waypoint Path needs at least 3 waypoints.", rm.waypointPath);
        else ValidateWaypoints(rm.waypointPath);

        if (rm.gridPoints == null || rm.gridPoints.Length == 0) Error("RaceManager: Grid Points list is empty.", rm);
        else for (int i = 0; i < rm.gridPoints.Length; i++) if (rm.gridPoints[i] == null) Error("RaceManager: Grid Points element " + i + " is empty.", rm);

        ValidateCheckpointOrder(rm);

        RaceConfiguration race = rm.raceConfiguration;
        if (race == null && rm.trackConfiguration != null) race = rm.trackConfiguration.raceConfiguration;
        if (race == null) Warn("RaceManager: no Race Configuration (own or from the Track Configuration) - default rules will be used.", rm);

        AIConfiguration ai = rm.aiConfiguration;
        if (ai == null && rm.trackConfiguration != null) ai = rm.trackConfiguration.aiConfiguration;
        if (ai == null) Warn("RaceManager: no AI Configuration - the race will have no AI opponents.", rm);
        else ValidateAI(ai, rm);

        if (rm.trackConfiguration == null) Warn("RaceManager: no Track Configuration assigned (optional, but needed to share race/AI settings per track).", rm);
        else if (rm.trackConfiguration.sceneName != SceneManager.GetActiveScene().name)
            Warn("RaceManager: Track Configuration scene name '" + rm.trackConfiguration.sceneName + "' does not match this scene '" + SceneManager.GetActiveScene().name + "'.", rm.trackConfiguration);
    }

    static void ValidateAI(AIConfiguration ai, RaceManager rm)
    {
        int slots = rm.gridPoints != null ? rm.gridPoints.Length - 1 : 0;
        if (ai.EnabledCount > slots) Warn("AI Configuration has " + ai.EnabledCount + " enabled opponents but only " + slots + " free Grid Points. Add Grid Points.", rm);
        for (int i = 0; i < ai.opponents.Count; i++)
        {
            AIOpponentSettings s = ai.opponents[i];
            if (s == null) { Warn("AI Configuration element " + i + " is empty.", ai); continue; }
            if (!s.enabled) continue;
            GameObject prefab = s.carPrefab != null ? s.carPrefab : rm.aiPrefab;
            if (prefab == null) Error("AI '" + s.aiName + "' has no car prefab (and the RaceManager has no default AI prefab).", ai);
            else ValidateCarPrefab(prefab, true, ai);
            if (s.waypointPathIndex > 0 && (rm.extraWaypointPaths == null || s.waypointPathIndex > rm.extraWaypointPaths.Length))
                Warn("AI '" + s.aiName + "' uses Waypoint Path Index " + s.waypointPathIndex + " which does not exist in 'Extra Waypoint Paths'.", ai);
        }
    }

    static void ValidateWaypoints(WaypointPath path)
    {
        for (int i = 0; i < path.waypoints.Length; i++)
            if (path.waypoints[i] == null) Error("Waypoint Path element " + i + " is empty.", path);
    }

    // ------------------------------------------------------------------ checkpoints

    public static void ValidateCheckpointOrderButton(RaceManager rm)
    {
        Begin();
        ValidateCheckpointOrder(rm);
        Summary("Checkpoint order");
    }

    public static void ValidateCheckpointOrder(RaceManager rm)
    {
        Transform[] cp = rm.checkpointPoints;
        if (cp == null || cp.Length < 2) { Error("Checkpoint Points: at least 2 are needed (element 0 = finish line).", rm); return; }

        bool allSet = true;
        for (int i = 0; i < cp.Length; i++)
        {
            if (cp[i] == null) { Error("Checkpoint Points element " + i + " is empty.", rm); allSet = false; }
        }
        if (!allSet) return;

        for (int i = 0; i < cp.Length; i++)
            for (int j = i + 1; j < cp.Length; j++)
            {
                if (cp[i] == cp[j]) Error("Checkpoint Points: elements " + i + " and " + j + " are the same object.", rm);
                else if (Vector3.Distance(cp[i].position, cp[j].position) < 1f) Warn("Checkpoint Points: elements " + i + " and " + j + " are at the same position.", rm);
            }

        // The gates are crossed in list order: 0 (finish) -> 1 -> 2 ... -> back to 0. Look for suspicious jumps.
        float total = 0f;
        float[] hop = new float[cp.Length];
        for (int i = 0; i < cp.Length; i++)
        {
            hop[i] = Vector3.Distance(cp[i].position, cp[(i + 1) % cp.Length].position);
            total += hop[i];
        }
        float average = total / cp.Length;
        for (int i = 0; i < cp.Length; i++)
            if (hop[i] > average * 2.5f)
                Warn("Checkpoint order: the jump from element " + i + " to " + ((i + 1) % cp.Length) + " is " + Mathf.RoundToInt(hop[i]) + " m (average " + Mathf.RoundToInt(average) + " m). Is the order correct?", rm);

        if (rm.waypointPath != null && rm.waypointPath.Count > 2)
            Info("Checkpoint order OK: " + cp.Length + " gates, loop length about " + Mathf.RoundToInt(total) + " m. Element 0 is the finish line.");
    }

    // ------------------------------------------------------------------ missing references

    public static void FindMissingReferences(Object target)
    {
        Begin();
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.GetIterator();
        int checkedRefs = 0;
        while (p.NextVisible(true))
        {
            if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
            checkedRefs++;
            if (p.objectReferenceValue == null && p.objectReferenceInstanceIDValue != 0)
                Error("Broken (missing) reference in field '" + p.propertyPath + "'.", target);
        }
        Summary("Missing-reference check of " + target.name + " (" + checkedRefs + " references)");
    }

    // ------------------------------------------------------------------ prefabs & assets

    static void ValidateCarPrefab(GameObject prefab, bool ai, Object ctx)
    {
        string n = prefab.name;
        CarController car = prefab.GetComponent<CarController>();
        if (car == null) Error("Prefab '" + n + "' has no CarController.", prefab);
        else
        {
            if (car.frontLeft == null || car.frontRight == null || car.rearLeft == null || car.rearRight == null)
                Error("Prefab '" + n + "': a WheelCollider reference is empty.", prefab);
            if (car.frontLeftMesh == null || car.frontRightMesh == null || car.rearLeftMesh == null || car.rearRightMesh == null)
                Warn("Prefab '" + n + "': a wheel mesh reference is empty (the wheel will not turn visually).", prefab);
        }
        if (prefab.GetComponent<Rigidbody>() == null) Error("Prefab '" + n + "' has no Rigidbody.", prefab);
        if (prefab.GetComponent<CarDamage>() == null) Error("Prefab '" + n + "' has no CarDamage.", prefab);
        if (prefab.GetComponent<RacerProgress>() == null) Error("Prefab '" + n + "' has no RacerProgress.", prefab);
        if (ai && prefab.GetComponent<AICarController>() == null) Error("AI prefab '" + n + "' has no AICarController.", prefab);
        if (!ai && prefab.GetComponent<PlayerCarController>() == null) Error("Player prefab '" + n + "' has no PlayerCarController.", prefab);
        CarAudio audio = prefab.GetComponent<CarAudio>();
        if (audio == null) Warn("Prefab '" + n + "' has no CarAudio (no engine sound).", prefab);
        else if (audio.engineSource == null || audio.driftSource == null) Error("Prefab '" + n + "': CarAudio sources are not assigned.", prefab);
    }

    static void ValidatePrefabs()
    {
        GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cars/PlayerCar.prefab");
        GameObject ai = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cars/AICar.prefab");
        if (player != null) ValidateCarPrefab(player, false, null); else Error("Assets/Prefabs/Cars/PlayerCar.prefab not found.", null);
        if (ai != null) ValidateCarPrefab(ai, true, null); else Error("Assets/Prefabs/Cars/AICar.prefab not found.", null);

        GameObject cp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Track/Checkpoint.prefab");
        GameObject fin = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Track/FinishGate.prefab");
        if (cp != null && cp.GetComponent<CheckpointTrigger>() == null) Warn("Checkpoint.prefab has no CheckpointTrigger (one is added at runtime).", cp);
        if (fin != null && fin.GetComponent<CheckpointTrigger>() == null) Warn("FinishGate.prefab has no CheckpointTrigger (one is added at runtime).", fin);

        GameObject pickup = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/RepairPickup.prefab");
        if (pickup != null)
        {
            if (pickup.GetComponent<RepairPickup>() == null) Error("RepairPickup.prefab has no RepairPickup component.", pickup);
            Collider col = pickup.GetComponent<Collider>();
            if (col == null) Error("RepairPickup.prefab has no Collider.", pickup);
            else if (!col.isTrigger) Error("RepairPickup.prefab collider must be a Trigger.", pickup);
        }
    }

    static void ValidateAssets()
    {
        GameConfiguration cfg = AssetDatabase.LoadAssetAtPath<GameConfiguration>(SpeedRushSetup.GameConfigPath);
        if (cfg == null) { Error("GameConfiguration asset not found at " + SpeedRushSetup.GameConfigPath, null); return; }
        ValidateGameConfiguration(cfg);
    }

    public static void ValidateGameConfigurationButton(GameConfiguration cfg)
    {
        Begin();
        ValidateGameConfiguration(cfg);
        Summary("GameConfiguration");
    }

    public static void ValidateGameConfiguration(GameConfiguration cfg)
    {
        if (cfg.tracks == null || cfg.tracks.Count == 0) { Error("GameConfiguration has no tracks.", cfg); return; }
        List<string> seen = new List<string>();
        for (int i = 0; i < cfg.tracks.Count; i++)
        {
            TrackConfiguration t = cfg.tracks[i];
            if (t == null) { Error("GameConfiguration: track element " + i + " is empty.", cfg); continue; }
            if (string.IsNullOrEmpty(t.sceneName)) Error("Track '" + t.name + "' has no scene name.", t);
            else
            {
                if (seen.Contains(t.sceneName)) Warn("Two tracks use the scene '" + t.sceneName + "'.", t);
                seen.Add(t.sceneName);
                if (SpeedRushSetup.FindScenePath(t.sceneName) == null) Error("Track '" + t.name + "': scene '" + t.sceneName + "' does not exist in the project.", t);
            }
            if (t.previewImage == null) Warn("Track '" + t.name + "' has no preview image.", t);
            if (t.raceConfiguration == null) Warn("Track '" + t.name + "' has no Race Configuration.", t);
            if (t.aiConfiguration == null) Warn("Track '" + t.name + "' has no AI Configuration.", t);
        }
    }

    // ------------------------------------------------------------------ AI preview

    public static void PreviewAI(AIConfiguration ai, RaceManager rm)
    {
        if (ai == null) { Debug.LogWarning("[Speed Rush] No AI Configuration to preview."); return; }
        string text = "[Speed Rush] AI Configuration '" + ai.name + "': " + ai.EnabledCount + " enabled of " + ai.opponents.Count + " opponent(s)\n";
        int slots = (rm != null && rm.gridPoints != null) ? rm.gridPoints.Length - 1 : -1;
        for (int i = 0; i < ai.opponents.Count; i++)
        {
            AIOpponentSettings s = ai.opponents[i];
            if (s == null) { text += "  [" + i + "] (empty)\n"; continue; }
            string prefab = s.carPrefab != null ? s.carPrefab.name : (rm != null && rm.aiPrefab != null ? rm.aiPrefab.name + " (default)" : "NONE");
            text += "  [" + i + "] " + (s.enabled ? "ON " : "OFF") + " " + s.aiName + " | " + s.difficulty + " | max " + s.maxSpeedKmh + " km/h | accel " + s.acceleration +
                    " | brake " + s.braking + " | steer x" + s.steeringSensitivity + " | lane " + s.laneOffset + " | corner " + s.cornerSpeedFactor +
                    " | grid " + s.gridPosition + " | path " + s.waypointPathIndex + " | prefab " + prefab + "\n";
        }
        if (slots >= 0) text += "  Free grid slots for AI: " + slots + "\n";
        Debug.Log(text);
    }
}
